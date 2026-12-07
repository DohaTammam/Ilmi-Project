using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Ilmi.Modules.Notifications.Infrastructure.Persistence;
using Ilmi.Modules.UsersIdentity.Presentation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ilmi.Modules.Notifications.Tests;

/// <summary>A fresh SQL Server database per test run with the real Notifications migrations applied (ILMI_TEST_SQLSERVER overrides the server).</summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    public string ConnectionString { get; } =
        (Environment.GetEnvironmentVariable("ILMI_TEST_SQLSERVER") ?? @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true")
        + $";Database=IlmiNotificationsTest_{Guid.NewGuid():N}";

    public async Task InitializeAsync()
    {
        await using var db = NewContext();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = NewContext();
        await db.Database.EnsureDeletedAsync();
    }

    public NotificationsDbContext NewContext() =>
        new(new DbContextOptionsBuilder<NotificationsDbContext>()
            .UseSqlServer(ConnectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", NotificationsDbContext.Schema)).Options);

    /// <summary>
    /// The real host (Development: a random outbox key per process). Only the Users &amp; Identity session handler is swapped for
    /// <see cref="FakeSessionHandler"/>.
    /// </summary>
    public WebApplicationFactory<Program> Host() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:UsersIdentity", ConnectionString);
            b.ConfigureTestServices(s => s.Configure<AuthenticationOptions>(o =>
                o.SchemeMap[SessionAuthentication.Scheme].HandlerType = typeof(FakeSessionHandler)));
        });
}

[CollectionDefinition("sql")]
public sealed class SqlCollection : ICollectionFixture<SqlServerFixture>;

/// <summary>"Bearer user-&lt;guid&gt;" is a valid session of that user, any other bearer token is invalid, no header is anonymous.</summary>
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

/// <summary>
/// Tests that start the real API host must not depend on the developer's machine: a developer's SMTP or Notifications user-secrets
/// would otherwise be read by the host. Environment variables override user-secrets.
/// </summary>
internal static class HermeticHost
{
    [ModuleInitializer]
    internal static void Pin()
    {
        Environment.SetEnvironmentVariable("UsersIdentity__Email__Smtp__Host", "");
        Environment.SetEnvironmentVariable("Notifications__Crypto__PayloadEncryptionKey", Convert.ToBase64String(new byte[32].Select((_, i) => (byte)(i + 1)).ToArray()));
    }
}
