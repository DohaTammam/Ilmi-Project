using System.Runtime.CompilerServices;
using Ilmi.Modules.Platform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ilmi.Modules.Platform.Tests;

/// <summary>A fresh SQL Server database per test run with the real Platform migrations applied (ILMI_TEST_SQLSERVER overrides the server).</summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    public string ConnectionString { get; } =
        (Environment.GetEnvironmentVariable("ILMI_TEST_SQLSERVER") ?? @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true")
        + $";Database=IlmiPlatformTest_{Guid.NewGuid():N}";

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

    public PlatformDbContext NewContext() =>
        new(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseSqlServer(ConnectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", PlatformDbContext.Schema)).Options);
}

[CollectionDefinition("sql")]
public sealed class SqlCollection : ICollectionFixture<SqlServerFixture>;

/// <summary>
/// Tests that start the real API host must not depend on the developer's machine: a developer's SMTP user-secrets would otherwise
/// be read by the host. Environment variables override user-secrets, so the SMTP host is pinned to "not configured".
/// </summary>
internal static class HermeticHost
{
    [ModuleInitializer]
    internal static void PinEmailToUnconfigured() => Environment.SetEnvironmentVariable("UsersIdentity__Email__Smtp__Host", "");
}
