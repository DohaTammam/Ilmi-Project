using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Ilmi.Modules.Platform.Application.Abstractions;
using Ilmi.Modules.Platform.Domain.Entities;
using Ilmi.Modules.Platform.Domain.Enums;
using Ilmi.Modules.Platform.Presentation;
using Ilmi.Modules.UsersIdentity.Presentation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ilmi.Modules.Platform.Tests;

/// <summary>Stands in for the Users &amp; Identity session handler: "Bearer user-&lt;guid&gt;" is that user, any other token is invalid.</summary>
public sealed class FakeSessionHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return Task.FromResult(AuthenticateResult.NoResult());
        var token = header["Bearer ".Length..].Trim();
        if (!token.StartsWith("user-") || !Guid.TryParse(token["user-".Length..], out var userId))
            return Task.FromResult(AuthenticateResult.Fail("The session is not valid."));
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId.ToString())], Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }
}

[Collection("sql")]
public class PlatformApiTests(SqlServerFixture db)
{
    /// <summary>The real host. Only the session handler is faked, and file storage when <paramref name="storage"/> is given.</summary>
    private WebApplicationFactory<Program> Factory(IFileStorage? storage = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:UsersIdentity", db.ConnectionString);
            b.ConfigureTestServices(s =>
            {
                s.Configure<AuthenticationOptions>(o => o.SchemeMap[SessionAuthentication.Scheme].HandlerType = typeof(FakeSessionHandler));
                if (storage is not null) s.AddSingleton(storage);
            });
        });

    private static HttpClient SignedIn(WebApplicationFactory<Program> factory, Guid userId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", $"user-{userId}");
        return client;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();
    private static string? Code(JsonElement problem) => problem.TryGetProperty("code", out var c) ? c.GetString() : null;

    private static MultipartFormDataContent File(string name, byte[] bytes, string contentType = "application/pdf")
    {
        var part = new ByteArrayContent(bytes);
        part.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return new MultipartFormDataContent { { part, "file", name } };
    }

    [Fact]
    public void Platform_uses_the_session_scheme_name_of_Users_and_Identity() =>
        Assert.Equal(SessionAuthentication.Scheme, PlatformAuthentication.SessionScheme);

    // ------------------------------------------------------------------ settings
    [Fact]
    public async Task Settings_are_public_and_ordered_by_key_without_the_changing_user()
    {
        await using var factory = Factory();
        var response = await factory.CreateClient().GetAsync("/api/settings");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = (await Json(response)).EnumerateArray().ToList();
        Assert.Equal(9, items.Count);
        var keys = items.Select(i => i.GetProperty("key").GetString()!).ToList();
        Assert.Equal(keys.Order(StringComparer.Ordinal).ToList(), keys);
        var otp = items.Single(i => i.GetProperty("key").GetString() == "otp.expiry_seconds");
        Assert.Equal(("180", "Duration"), (otp.GetProperty("value").GetString(), otp.GetProperty("valueType").GetString()));
        Assert.Equal("description,key,updatedAt,value,valueType", string.Join(",", otp.EnumerateObject().Select(p => p.Name).Order()));
    }

    [Fact]
    public async Task Changing_a_setting_needs_a_session()
    {
        await using var factory = Factory();
        var anonymous = await factory.CreateClient().PutAsJsonAsync("/api/settings/otp.max_resends", new { value = "4" });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var forged = factory.CreateClient();
        forged.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "forged");
        Assert.Equal(HttpStatusCode.Unauthorized, (await forged.PutAsJsonAsync("/api/settings/otp.max_resends", new { value = "4" })).StatusCode);
    }

    [Fact]
    public async Task A_signed_in_user_changes_a_value_that_fits_its_type_and_is_recorded_as_the_changer()
    {
        await using var factory = Factory();
        var userId = Guid.NewGuid();
        try
        {
            var response = await SignedIn(factory, userId).PutAsJsonAsync("/api/settings/otp.max_resends", new { value = " 4 " });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("4", (await Json(response)).GetProperty("value").GetString());

            await using var ctx = db.NewContext();
            var stored = await ctx.SystemSettings.AsNoTracking().SingleAsync(s => s.SettingKey == "otp.max_resends");
            Assert.Equal(("4", userId), (stored.SettingValue, stored.UpdatedBy!.Value));
            Assert.True(stored.UpdatedOn > stored.CreatedAt);
        }
        finally
        {
            await using var ctx = db.NewContext();
            await ctx.Database.ExecuteSqlRawAsync("UPDATE platform.system_settings SET setting_value = '3', updated_by_user_id = NULL WHERE setting_key = 'otp.max_resends'");
        }
    }

    [Theory]
    [InlineData("otp.max_resends", "-1")]          // Int: whole number >= 0
    [InlineData("otp.max_resends", "2.5")]
    [InlineData("otp.max_resends", "three")]
    [InlineData("otp.lock_minutes", "0")]          // Duration: whole number >= 1
    [InlineData("otp.lock_minutes", "")]
    public async Task A_value_that_does_not_fit_the_type_is_refused_and_nothing_changes(string key, string value)
    {
        await using var factory = Factory();
        await using var ctx = db.NewContext();
        var before = (await ctx.SystemSettings.AsNoTracking().SingleAsync(s => s.SettingKey == key)).SettingValue;

        var response = await SignedIn(factory, Guid.NewGuid()).PutAsJsonAsync($"/api/settings/{key}", new { value });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("setting.value_invalid", Code(await Json(response)));
        Assert.Equal(before, (await ctx.SystemSettings.AsNoTracking().SingleAsync(s => s.SettingKey == key)).SettingValue);
    }

    [Fact]
    public async Task An_unknown_key_is_404()
    {
        await using var factory = Factory();
        var response = await SignedIn(factory, Guid.NewGuid()).PutAsJsonAsync("/api/settings/no.such.key", new { value = "1" });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("setting.not_found", Code(await Json(response)));
    }

    [Theory]
    [InlineData(SettingValueType.Bool, "TRUE", "true")]
    [InlineData(SettingValueType.Bool, "false", "false")]
    [InlineData(SettingValueType.String, "  hello  ", "hello")]
    [InlineData(SettingValueType.Int, "0", "0")]
    [InlineData(SettingValueType.Duration, "60", "60")]
    public void The_entity_normalizes_valid_values(SettingValueType type, string input, string stored)
    {
        var setting = new SystemSetting("k", "x", type, null, DateTime.UtcNow);
        Assert.True(setting.ChangeValue(input, Guid.NewGuid()).IsSuccess);
        Assert.Equal(stored, setting.SettingValue);
    }

    [Theory]
    [InlineData(SettingValueType.Bool, "yes")]
    [InlineData(SettingValueType.String, "   ")]
    [InlineData(SettingValueType.Int, "99999999999")]
    public void The_entity_refuses_invalid_values(SettingValueType type, string input) =>
        Assert.Equal("setting.value_invalid", new SystemSetting("k", "x", type, null, DateTime.UtcNow).ChangeValue(input, null).Error!.Code);

    // ------------------------------------------------------------------ attachments
    [Fact]
    public async Task A_guest_uploads_an_allowed_file_and_gets_201_with_its_details()
    {
        var storage = new InMemoryFileStorage();
        await using var factory = Factory(storage);
        var response = await factory.CreateClient().PostAsync("/api/attachments", File("plan.pdf", Encoding.UTF8.GetBytes("%PDF-1.7")));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await Json(response);
        Assert.Equal(("plan.pdf", "pdf", 8L), (body.GetProperty("originalFileName").GetString(), body.GetProperty("fileExtension").GetString(), body.GetProperty("sizeBytes").GetInt64()));
        Assert.Equal(JsonValueKind.Null, body.GetProperty("uploadedByUserId").ValueKind);   // guest
        Assert.Single(storage.Files);
    }

    [Fact]
    public async Task A_signed_in_upload_records_the_uploader_who_alone_can_read_it()
    {
        await using var factory = Factory(new InMemoryFileStorage());
        var owner = Guid.NewGuid();
        var created = await Json(await SignedIn(factory, owner).PostAsync("/api/attachments", File("photo.PNG", [1, 2, 3], "image/png")));
        var id = created.GetProperty("id").GetGuid();
        Assert.Equal(owner, created.GetProperty("uploadedByUserId").GetGuid());

        var mine = await SignedIn(factory, owner).GetAsync($"/api/attachments/{id}");
        Assert.Equal(HttpStatusCode.OK, mine.StatusCode);
        Assert.Equal("png", (await Json(mine)).GetProperty("fileExtension").GetString());

        var someoneElse = await SignedIn(factory, Guid.NewGuid()).GetAsync($"/api/attachments/{id}");
        Assert.Equal(HttpStatusCode.NotFound, someoneElse.StatusCode);                      // never reveals another user's file
        Assert.Equal("attachment.not_found", Code(await Json(someoneElse)));
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync($"/api/attachments/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SignedIn(factory, owner).GetAsync($"/api/attachments/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task A_guest_upload_cannot_be_read_back_through_the_API()
    {
        await using var factory = Factory(new InMemoryFileStorage());
        var id = (await Json(await factory.CreateClient().PostAsync("/api/attachments", File("a.pdf", [1])))).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.NotFound, (await SignedIn(factory, Guid.NewGuid()).GetAsync($"/api/attachments/{id}")).StatusCode);
    }

    [Fact]
    public async Task Disallowed_types_oversized_and_missing_files_are_refused_before_storage()
    {
        var storage = new InMemoryFileStorage();
        await using var factory = Factory(storage);
        var client = factory.CreateClient();

        var exe = await client.PostAsync("/api/attachments", File("tool.exe", [1, 2], "application/octet-stream"));
        Assert.Equal(HttpStatusCode.BadRequest, exe.StatusCode);
        Assert.Equal("attachment.type_not_allowed", Code(await Json(exe)));

        var big = await client.PostAsync("/api/attachments", File("big.pdf", new byte[3 * 1024 * 1024 + 1]));
        Assert.Equal(HttpStatusCode.BadRequest, big.StatusCode);
        Assert.Equal("attachment.too_large", Code(await Json(big)));

        var empty = await client.PostAsync("/api/attachments", File("empty.pdf", []));
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/attachments", new MultipartFormDataContent())).StatusCode);
        Assert.Empty(storage.Files);
    }

    [Fact]
    public async Task Without_configured_storage_an_upload_answers_503()
    {
        await using var factory = Factory();                          // the host default: no file storage
        var response = await factory.CreateClient().PostAsync("/api/attachments", File("a.pdf", [1, 2, 3]));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("integration.not_configured", Code(await Json(response)));
    }
}
