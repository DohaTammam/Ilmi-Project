using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Ilmi.Modules.Family.Infrastructure.Persistence;
using Ilmi.Modules.Notifications.Infrastructure.Persistence;
using Ilmi.Modules.Platform.Infrastructure.Persistence;
using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.Modules.UsersIdentity.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ilmi.Modules.Family.Tests;

/// <summary>
/// One fresh database with the real Platform, Users &amp; Identity, Notifications and Family migrations: Add Dependent touches all four.
/// The host runs as in production; only email delivery is replaced by <see cref="RecordingEmailSender"/>.
/// </summary>
public sealed class FamilyFixture : IAsyncLifetime
{
    public string ConnectionString { get; } =
        (Environment.GetEnvironmentVariable("ILMI_TEST_SQLSERVER") ?? @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true")
        + $";Database=IlmiFamilyTest_{Guid.NewGuid():N}";

    public RecordingEmailSender Email { get; } = new();
    public WebApplicationFactory<Program> Host { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await using (var platform = Context<PlatformDbContext>(PlatformDbContext.Schema)) await platform.Database.MigrateAsync();
        await using (var users = Users()) await users.Database.MigrateAsync();
        await using (var notifications = Notifications()) await notifications.Database.MigrateAsync();
        await using (var family = Family()) await family.Database.MigrateAsync();

        Host = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:UsersIdentity", ConnectionString);
            b.UseSetting("UsersIdentity:Security:OtpResendCooldownSeconds", "0");   // flows send codes back to back
            b.UseSetting("UsersIdentity:Security:OtpMaxRequests", "100");
            b.ConfigureTestServices(s => s.AddSingleton<IIdentityEmailSender>(Email));
        });
    }

    public async Task DisposeAsync()
    {
        await Host.DisposeAsync();
        await using var db = Family();
        await db.Database.EnsureDeletedAsync();
    }

    private TContext Context<TContext>(string schema) where TContext : DbContext =>
        (TContext)Activator.CreateInstance(typeof(TContext), new DbContextOptionsBuilder<TContext>()
            .UseSqlServer(ConnectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", schema)).Options)!;

    public UsersIdentityDbContext Users() => Context<UsersIdentityDbContext>(UsersIdentityDbContext.Schema);
    public NotificationsDbContext Notifications() => Context<NotificationsDbContext>(NotificationsDbContext.Schema);
    public FamilyDbContext Family() => Context<FamilyDbContext>(FamilyDbContext.Schema);

    // ------------------------------------------------------------------ real accounts and sessions through the public API
    public static string NewEmail() => $"user-{Guid.NewGuid():N}@example.com";
    public static string NewMobile() => "5" + Random.Shared.Next(10_000_000, 99_999_999);   // Saudi Arabia (id 1): 9 digits

    public sealed record Account(Guid UserId, string Email, string Mobile, string Password, HttpClient Client);

    /// <summary>Self-registers (email code, generated password), then logs in (password + email code) and returns a signed-in client.</summary>
    public async Task<Account> RegisterAndSignInAsync(DateOnly dateOfBirth, string? mobile = null)
    {
        var email = NewEmail();
        mobile ??= NewMobile();
        var client = Host.CreateClient();
        var request = await client.PostAsJsonAsync("/api/auth/register/request", new
        {
            firstName = "Huda", lastName = "Alharbi", email, mobileCountryId = 1, mobileNationalNumber = mobile,
            dateOfBirth = dateOfBirth.ToString("yyyy-MM-dd"), language = "ar", acceptedTerms = true
        });
        Assert.Equal(HttpStatusCode.OK, request.StatusCode);
        var verify = await client.PostAsJsonAsync("/api/auth/register/verify", new { email, code = Email.LastCode(email) });
        Assert.Equal(HttpStatusCode.Created, verify.StatusCode);
        var userId = (await verify.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("userId").GetGuid();
        var password = Email.Passwords[email];
        return new Account(userId, email, mobile, password, await SignInAsync(email, password));
    }

    public async Task<HttpClient> SignInAsync(string email, string password)
    {
        var client = Host.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/auth/login", new { email, password })).StatusCode);
        var session = await client.PostAsJsonAsync("/api/auth/login/verify-otp", new { email, code = Email.LastCode(email) });
        Assert.Equal(HttpStatusCode.OK, session.StatusCode);
        var token = (await session.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}

[CollectionDefinition("family")]
public sealed class FamilyCollection : ICollectionFixture<FamilyFixture>;

/// <summary>Captures every code and generated password per address instead of sending email.</summary>
public sealed class RecordingEmailSender : IIdentityEmailSender
{
    public ConcurrentDictionary<string, List<(OtpPurpose Purpose, string Code)>> Codes { get; } = new(StringComparer.OrdinalIgnoreCase);
    public ConcurrentDictionary<string, string> Passwords { get; } = new(StringComparer.OrdinalIgnoreCase);

    public string LastCode(string email) => Codes[email][^1].Code;
    public OtpPurpose LastPurpose(string email) => Codes[email][^1].Purpose;

    public Task SendOtpAsync(string email, OtpPurpose purpose, string code, TimeSpan lifetime, CancellationToken ct)
    {
        Codes.AddOrUpdate(email, _ => [(purpose, code)], (_, list) => { lock (list) list.Add((purpose, code)); return list; });
        return Task.CompletedTask;
    }

    public Task SendGeneratedPasswordAsync(string email, string password, CancellationToken ct)
    {
        Passwords[email] = password;
        return Task.CompletedTask;
    }
}

/// <summary>Tests that start the real API host must not read a developer's SMTP user-secrets.</summary>
internal static class HermeticHost
{
    [ModuleInitializer]
    internal static void Pin() => Environment.SetEnvironmentVariable("UsersIdentity__Email__Smtp__Host", "");
}
