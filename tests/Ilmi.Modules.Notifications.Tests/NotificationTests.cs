using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Ilmi.Modules.Notifications.Application.Abstractions;
using Ilmi.Modules.Notifications.Application.Services;
using Ilmi.Modules.Notifications.Contracts.Dtos;
using Ilmi.Modules.Notifications.Contracts.Services;
using Ilmi.Modules.Notifications.Domain;
using Ilmi.Modules.Notifications.Domain.Enums;
using Ilmi.Modules.Notifications.Presentation;
using Ilmi.Modules.UsersIdentity.Presentation;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ilmi.Modules.Notifications.Tests;

[Collection("sql")]
public class NotificationPublisherTests(SqlServerFixture db) : IAsyncLifetime
{
    private WebApplicationFactory<Program> host = null!;

    public Task InitializeAsync() { host = db.Host(); return Task.CompletedTask; }
    public async Task DisposeAsync() => await host.DisposeAsync();

    private async Task<NotificationPublishResultDto> Publish(NotificationRequestDto request)
    {
        await using var scope = host.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<INotificationPublisher>().PublishAsync(request);
    }

    private NotificationPublisher.EmailPayload Decrypt(byte[] payload)
    {
        var protector = host.Services.GetRequiredService<IPayloadProtector>();
        return JsonSerializer.Deserialize<NotificationPublisher.EmailPayload>(Encoding.UTF8.GetString(protector.Unprotect(payload)))!;
    }

    [Fact]
    public async Task The_five_SRS_templates_are_seeded_as_account_or_security_messages_shown_in_the_app()
    {
        await using var ctx = db.NewContext();
        var templates = await ctx.NotificationTemplates.AsNoTracking().OrderBy(t => t.Code).ToListAsync();
        Assert.Equal(["MSG001", "MSG002", "MSG003", "MSG004", "MSG005"], templates.Select(t => t.Code).ToArray());
        Assert.All(templates, t => Assert.True(t.ShowsInApp && t.IsActive));
        Assert.Equal(TemplateCategory.Security, templates.Single(t => t.Code == TemplateCodes.PasswordChanged).Category);
        Assert.All(templates.Where(t => t.Code != TemplateCodes.PasswordChanged), t => Assert.Equal(TemplateCategory.Account, t.Category));
    }

    [Fact]
    public async Task A_message_writes_the_in_app_item_and_an_encrypted_pending_email_and_keeps_secrets_out_of_the_app()
    {
        var userId = Guid.NewGuid();
        var result = await Publish(new NotificationRequestDto(TemplateCodes.DependentCreated, userId, "sara@example.com", "ar",
            new Dictionary<string, string> { ["User_Name"] = "Sara", ["User_Email"] = "sara@example.com" },
            new Dictionary<string, string> { ["Generated_Password"] = "S3cret-Pass!" }));
        Assert.Equal(NotificationPublishOutcome.Published, result.Outcome);

        await using var ctx = db.NewContext();
        var notification = await ctx.Notifications.AsNoTracking().SingleAsync(n => n.Id == result.NotificationId);
        Assert.Equal((userId, "MSG003", false), (notification.UserId, notification.TemplateCode, notification.IsRead));
        Assert.DoesNotContain("S3cret", notification.ParametersJson);                 // never in the in-app copy
        Assert.Contains("Sara", notification.ParametersJson);

        var delivery = await ctx.NotificationDeliveries.AsNoTracking().SingleAsync(d => d.Id == result.DeliveryId);
        Assert.Equal((notification.Id, userId, DeliveryChannel.Email, DeliveryStatus.Pending, "s***@example.com"),
            (delivery.NotificationId!.Value, delivery.UserId!.Value, delivery.Channel, delivery.Status, delivery.RecipientMasked));
        Assert.DoesNotContain("S3cret", Encoding.UTF8.GetString(delivery.PayloadEncrypted!));   // encrypted at rest
        var payload = Decrypt(delivery.PayloadEncrypted!);
        Assert.Equal(("sara@example.com", "MSG003", "ar"), (payload.To, payload.TemplateCode, payload.Language));
        Assert.Equal("S3cret-Pass!", payload.Parameters["Generated_Password"]);
        Assert.Equal("Sara", payload.Parameters["User_Name"]);
    }

    [Fact]
    public async Task Without_an_account_only_the_email_is_queued_and_without_an_email_only_the_in_app_item()
    {
        var emailOnly = await Publish(new NotificationRequestDto(TemplateCodes.RegistrationCompleted, null, "new@example.com", "en"));
        Assert.Equal((NotificationPublishOutcome.Published, (long?)null), (emailOnly.Outcome, emailOnly.NotificationId));
        Assert.NotNull(emailOnly.DeliveryId);

        var appOnly = await Publish(new NotificationRequestDto(TemplateCodes.AccountLinked, Guid.NewGuid(), null, null));
        Assert.Equal((NotificationPublishOutcome.Published, (long?)null), (appOnly.Outcome, appOnly.DeliveryId));
        Assert.NotNull(appOnly.NotificationId);
    }

    [Theory]
    [InlineData("MSG999", "sara@example.com", "en", "notification.unknown_template")]
    [InlineData("MSG001", "not-an-email", "en", "notification.email_invalid")]
    [InlineData("MSG001", "sara@example.com", "fr", "notification.language_invalid")]
    [InlineData("MSG001", null, null, "notification.no_recipient")]
    public async Task An_invalid_request_is_rejected_and_nothing_is_stored(string template, string? email, string? language, string code)
    {
        await using var ctx = db.NewContext();
        var (notifications, deliveries) = (await ctx.Notifications.CountAsync(), await ctx.NotificationDeliveries.CountAsync());
        var result = await Publish(new NotificationRequestDto(template, null, email, language));
        Assert.Equal((NotificationPublishOutcome.Rejected, code), (result.Outcome, result.ErrorCode));
        Assert.Equal((notifications, deliveries), (await ctx.Notifications.CountAsync(), await ctx.NotificationDeliveries.CountAsync()));
    }

    [Fact]
    public async Task A_parameter_cannot_be_both_visible_and_secret_and_an_inactive_template_is_rejected()
    {
        var conflict = await Publish(new NotificationRequestDto(TemplateCodes.RegistrationCompleted, Guid.NewGuid(), null, null,
            new Dictionary<string, string> { ["X"] = "a" }, new Dictionary<string, string> { ["X"] = "b" }));
        Assert.Equal("notification.parameter_conflict", conflict.ErrorCode);

        await using var ctx = db.NewContext();
        await ctx.Database.ExecuteSqlRawAsync("UPDATE notifications.notification_templates SET is_active = 0 WHERE code = 'MSG004'");
        try
        {
            var inactive = await Publish(new NotificationRequestDto(TemplateCodes.AccountLinked, Guid.NewGuid(), null, null));
            Assert.Equal((NotificationPublishOutcome.Rejected, "notification.unknown_template"), (inactive.Outcome, inactive.ErrorCode));
        }
        finally { await ctx.Database.ExecuteSqlRawAsync("UPDATE notifications.notification_templates SET is_active = 1 WHERE code = 'MSG004'"); }
    }

    [Fact]
    public async Task A_marketing_template_is_refused_because_opt_ins_cannot_be_checked_yet()
    {
        await using var ctx = db.NewContext();
        await ctx.Database.ExecuteSqlRawAsync("INSERT notifications.notification_templates (code, category, shows_in_app, is_active) VALUES ('ZTEST_MKT', 'Marketing', 1, 1)");
        try
        {
            var result = await Publish(new NotificationRequestDto("ZTEST_MKT", Guid.NewGuid(), "a@example.com", "en"));
            Assert.Equal((NotificationPublishOutcome.OptInRequired, (long?)null, (long?)null), (result.Outcome, result.NotificationId, result.DeliveryId));
        }
        finally { await ctx.Database.ExecuteSqlRawAsync("DELETE FROM notifications.notification_templates WHERE code = 'ZTEST_MKT'"); }
    }
}

[Collection("sql")]
public class NotificationCentreApiTests(SqlServerFixture db) : IAsyncLifetime
{
    private WebApplicationFactory<Program> host = null!;

    public Task InitializeAsync() { host = db.Host(); return Task.CompletedTask; }
    public async Task DisposeAsync() => await host.DisposeAsync();

    private HttpClient As(Guid userId)
    {
        var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", $"user-{userId}");
        return client;
    }

    private async Task<long> Notify(Guid userId, string template = TemplateCodes.AccountLinked, Dictionary<string, string>? parameters = null)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<INotificationPublisher>()
            .PublishAsync(new NotificationRequestDto(template, userId, null, null, parameters));
        return result.NotificationId!.Value;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();
    private static async Task<int> Unread(HttpClient c) => (await Json(await c.GetAsync("/api/notifications/unread-count"))).GetProperty("count").GetInt32();
    private static async Task<long[]> Ids(HttpClient c, string query = "") =>
        (await Json(await c.GetAsync($"/api/notifications{query}"))).GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetInt64()).ToArray();

    [Fact]
    public void Notifications_uses_the_session_scheme_name_of_Users_and_Identity() =>
        Assert.Equal(SessionAuthentication.Scheme, NotificationsAuthentication.SessionScheme);

    [Fact]
    public async Task Every_endpoint_requires_a_session()
    {
        var anonymous = host.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/notifications")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/notifications/unread-count")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsync("/api/notifications/1/read", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.DeleteAsync("/api/notifications/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.DeleteAsync("/api/notifications")).StatusCode);
    }

    [Fact]
    public async Task The_list_shows_only_the_callers_notifications_newest_first_with_paging_category_and_parameters()
    {
        var me = Guid.NewGuid();
        var first = await Notify(me, TemplateCodes.DependentSelfUnlinked, new() { ["Parent_Name"] = "Huda", ["Dependent_Name"] = "Omar" });
        var second = await Notify(me, TemplateCodes.PasswordChanged);
        var third = await Notify(me);
        await Notify(Guid.NewGuid());                                                   // someone else's

        var page = await Json(await As(me).GetAsync("/api/notifications?page=1&pageSize=2"));
        Assert.Equal((3, 1, 2), (page.GetProperty("totalCount").GetInt32(), page.GetProperty("page").GetInt32(), page.GetProperty("pageSize").GetInt32()));
        Assert.Equal([third, second], page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetInt64()).ToArray());
        Assert.Equal([first], await Ids(As(me), "?page=2&pageSize=2"));

        var item = (await Json(await As(me).GetAsync("/api/notifications?page=2&pageSize=2"))).GetProperty("items")[0];
        Assert.Equal(("MSG005", "Account", false), (item.GetProperty("templateCode").GetString(), item.GetProperty("category").GetString(), item.GetProperty("isRead").GetBoolean()));
        Assert.Equal("Omar", item.GetProperty("parameters").GetProperty("Dependent_Name").GetString());
        Assert.Equal("Security", (await Json(await As(me).GetAsync("/api/notifications"))).GetProperty("items")[1].GetProperty("category").GetString());
    }

    [Theory]
    [InlineData("?page=0")]
    [InlineData("?pageSize=0")]
    [InlineData("?pageSize=101")]
    public async Task A_bad_page_is_400(string query)
    {
        var response = await As(Guid.NewGuid()).GetAsync($"/api/notifications{query}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("validation.failed", (await Json(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Opening_marks_read_once_and_lowers_the_badge_and_another_users_notification_is_404()
    {
        var me = Guid.NewGuid();
        var id = await Notify(me);
        await Notify(me);
        Assert.Equal(2, await Unread(As(me)));

        Assert.Equal(HttpStatusCode.NotFound, (await As(Guid.NewGuid()).PostAsync($"/api/notifications/{id}/read", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await As(me).PostAsync($"/api/notifications/{id}/read", null)).StatusCode);
        Assert.Equal(1, await Unread(As(me)));

        await using var ctx = db.NewContext();
        var readAt = (await ctx.Notifications.AsNoTracking().SingleAsync(n => n.Id == id)).ReadAt;
        Assert.Equal(HttpStatusCode.NoContent, (await As(me).PostAsync($"/api/notifications/{id}/read", null)).StatusCode);   // idempotent
        Assert.Equal(readAt, (await ctx.Notifications.AsNoTracking().SingleAsync(n => n.Id == id)).ReadAt);
        Assert.Equal(HttpStatusCode.NotFound, (await As(me).PostAsync("/api/notifications/999999999/read", null)).StatusCode);
    }

    [Fact]
    public async Task Delete_hides_one_notification_and_keeps_the_row_and_another_user_cannot_delete_it()
    {
        var me = Guid.NewGuid();
        var keep = await Notify(me);
        var gone = await Notify(me);

        Assert.Equal(HttpStatusCode.NotFound, (await As(Guid.NewGuid()).DeleteAsync($"/api/notifications/{gone}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await As(me).DeleteAsync($"/api/notifications/{gone}")).StatusCode);
        Assert.Equal([keep], await Ids(As(me)));
        Assert.Equal(1, await Unread(As(me)));
        Assert.Equal(HttpStatusCode.NotFound, (await As(me).DeleteAsync($"/api/notifications/{gone}")).StatusCode);       // already deleted
        Assert.Equal(HttpStatusCode.NotFound, (await As(me).PostAsync($"/api/notifications/{gone}/read", null)).StatusCode);

        await using var ctx = db.NewContext();
        Assert.NotNull((await ctx.Notifications.AsNoTracking().SingleAsync(n => n.Id == gone)).DeletedAt);                  // soft delete
    }

    [Fact]
    public async Task Clear_all_empties_only_the_callers_list()
    {
        var me = Guid.NewGuid();
        var other = Guid.NewGuid();
        await Notify(me);
        await Notify(me);
        var theirs = await Notify(other);

        Assert.Equal(HttpStatusCode.NoContent, (await As(me).DeleteAsync("/api/notifications")).StatusCode);
        Assert.Empty(await Ids(As(me)));
        Assert.Equal(0, await Unread(As(me)));
        Assert.Equal([theirs], await Ids(As(other)));
        Assert.Equal(HttpStatusCode.NoContent, (await As(me).DeleteAsync("/api/notifications")).StatusCode);              // nothing left: still fine
    }
}
