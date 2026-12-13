using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Ilmi.Modules.Platform.Infrastructure;
using Ilmi.Modules.Platform.Infrastructure.Persistence;
using Ilmi.Modules.Support.Application;
using Ilmi.Modules.Support.Application.Abstractions;
using Ilmi.Modules.Support.Infrastructure;
using Ilmi.Modules.Support.Infrastructure.Persistence;
using Ilmi.SharedKernel.Application;
using Ilmi.SharedKernel.Domain;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ilmi.Modules.Support.Tests;

/// <summary>
/// A fresh SQL Server database per test run with the real Platform and Support migrations applied (Support checks the country
/// through Platform's contract). ILMI_TEST_SQLSERVER overrides the server.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    public string ConnectionString { get; } =
        (Environment.GetEnvironmentVariable("ILMI_TEST_SQLSERVER") ?? @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true")
        + $";Database=IlmiSupportTest_{Guid.NewGuid():N}";

    public async Task InitializeAsync()
    {
        await using (var platform = NewPlatformContext()) await platform.Database.MigrateAsync();
        await using var support = NewContext();
        await support.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = NewContext();
        await db.Database.EnsureDeletedAsync();
    }

    public SupportDbContext NewContext() =>
        new(new DbContextOptionsBuilder<SupportDbContext>()
            .UseSqlServer(ConnectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", SupportDbContext.Schema)).Options);

    private PlatformDbContext NewPlatformContext() =>
        new(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseSqlServer(ConnectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", PlatformDbContext.Schema)).Options);
}

[CollectionDefinition("sql")]
public sealed class SqlCollection : ICollectionFixture<SqlServerFixture>;

public sealed class TestCurrentUser : ICurrentUser
{
    public Guid? UserId { get; set; }
}

/// <summary>The module wired exactly like the host (Platform for the country check), with only the current user faked.</summary>
public sealed class SupportTestApp : IAsyncDisposable
{
    public TestCurrentUser Current { get; } = new();
    private readonly ServiceProvider root;

    public SupportTestApp(SqlServerFixture db)
    {
        var services = new ServiceCollection();
        services.AddPlatformInfrastructure(db.ConnectionString);
        services.AddSupportApplication();
        services.AddSupportInfrastructure(db.ConnectionString);
        services.AddSingleton<ICurrentUser>(Current);
        root = services.BuildServiceProvider();
    }

    public async Task<Result<TResponse>> Send<TResponse>(ICommand<TResponse> command)
    {
        await using var scope = root.CreateAsyncScope();
        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(command.GetType(), typeof(TResponse));
        dynamic handler = scope.ServiceProvider.GetRequiredService(handlerType);
        return await handler.HandleAsync((dynamic)command, CancellationToken.None);
    }

    public async Task<Result<TResponse>> Query<TResponse>(IQuery<TResponse> query)
    {
        await using var scope = root.CreateAsyncScope();
        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(query.GetType(), typeof(TResponse));
        dynamic handler = scope.ServiceProvider.GetRequiredService(handlerType);
        return await handler.HandleAsync((dynamic)query, CancellationToken.None);
    }

    public ValueTask DisposeAsync() => root.DisposeAsync();
}

/// <summary>
/// Stands in for the Users &amp; Identity session handler in HTTP tests: "Bearer user-&lt;guid&gt;" is a valid session of that user,
/// any other bearer token is an invalid one, and no header is a guest.
/// </summary>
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
/// Tests that start the real API host must not depend on the developer's machine: a developer's SMTP user-secrets would otherwise
/// be read by the host. Environment variables override user-secrets, so the SMTP host is pinned to "not configured".
/// </summary>
internal static class HermeticHost
{
    [ModuleInitializer]
    internal static void PinEmailToUnconfigured() => Environment.SetEnvironmentVariable("UsersIdentity__Email__Smtp__Host", "");
}
