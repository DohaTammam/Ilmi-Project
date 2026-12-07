using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Ilmi.Modules.Cms.Infrastructure.Persistence;
using Ilmi.Modules.UsersIdentity.Presentation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Ilmi.Modules.Cms.Tests;

/// <summary>
/// A fresh SQL Server database with the real Cms migrations and one fixed cache dataset (the sync that normally writes the cache does not
/// exist yet, so the rows are inserted directly). Dates are relative to today (UTC). ILMI_TEST_SQLSERVER overrides the server.
/// </summary>
public sealed class CmsFixture : IAsyncLifetime
{
    public string ConnectionString { get; } =
        (Environment.GetEnvironmentVariable("ILMI_TEST_SQLSERVER") ?? @"Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=true")
        + $";Database=IlmiCmsTest_{Guid.NewGuid():N}";

    // Exhibition tree: Wing W (published) > Gallery G (published); Wing X (unpublished).
    public static readonly Guid WingW = new("10000000-0000-0000-0000-000000000001");
    public static readonly Guid GalleryG = new("10000000-0000-0000-0000-000000000002");
    public static readonly Guid WingX = new("10000000-0000-0000-0000-000000000003");

    // Exhibitions: open (in G, trending 2), upcoming (in G, trending 1), ended (in W, trending 3), unpublished (in G), open-ended (in W).
    public static readonly Guid Open = new("20000000-0000-0000-0000-000000000001");
    public static readonly Guid Upcoming = new("20000000-0000-0000-0000-000000000002");
    public static readonly Guid Ended = new("20000000-0000-0000-0000-000000000003");
    public static readonly Guid Hidden = new("20000000-0000-0000-0000-000000000004");
    public static readonly Guid NoDates = new("20000000-0000-0000-0000-000000000005");

    // Updates: three published (newest: U3 news cat1, U2 announcement cat2, U1 news cat1) and one unpublished (newest of all).
    public static readonly Guid U1 = new("30000000-0000-0000-0000-000000000001");
    public static readonly Guid U2 = new("30000000-0000-0000-0000-000000000002");
    public static readonly Guid U3 = new("30000000-0000-0000-0000-000000000003");
    public static readonly Guid UHidden = new("30000000-0000-0000-0000-000000000004");

    // Events: past (ended), ongoing (started, ends later), next (soonest future), later, unpublished future, past without an end.
    public static readonly Guid EPast = new("40000000-0000-0000-0000-000000000001");
    public static readonly Guid EOngoing = new("40000000-0000-0000-0000-000000000002");
    public static readonly Guid ENext = new("40000000-0000-0000-0000-000000000003");
    public static readonly Guid ELater = new("40000000-0000-0000-0000-000000000004");
    public static readonly Guid EHidden = new("40000000-0000-0000-0000-000000000005");
    public static readonly Guid EPastNoEnd = new("40000000-0000-0000-0000-000000000006");

    public async Task InitializeAsync()
    {
        await using var db = NewContext();
        await db.Database.MigrateAsync();

        var today = DateTime.UtcNow.Date;
        string D(int days) => today.AddDays(days).ToString("yyyy-MM-dd");
        string T(double hours) => DateTime.UtcNow.AddHours(hours).ToString("yyyy-MM-ddTHH:mm:ss.fff");
        const string Cache = "'h', 1, NULL, SYSUTCDATETIME()";
        const string Unpublished = "'h', 0, NULL, SYSUTCDATETIME()";
        const string CacheCols = "source_hash, is_published, source_updated_at, fetched_at";

        // A plain command: EF raw SQL would read the JSON braces as parameter placeholders.
        await db.Database.OpenConnectionAsync();
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = $$"""
            INSERT cms.content_pages (page_key, locale, payload, {{CacheCols}}) VALUES
              ('terms', 'en', N'{"blocks":[{"type":"p","text":"Terms"}]}', {{Cache}}),
              ('terms', 'ar', N'{"blocks":[{"type":"p","text":"الشروط"}]}', {{Cache}}),
              ('about', 'en', N'{"title":"About ilmi"}', {{Cache}}),
              ('about', 'ar', N'{"title":"draft"}', {{Unpublished}}),
              ('draft', 'en', N'{}', {{Unpublished}});

            INSERT cms.exhibition_nodes (id, parent_id, node_type, sort_order, source_id, {{CacheCols}}) VALUES
              ('{{WingW}}', NULL, 'Wing', 1, 'n-w', {{Cache}}),
              ('{{GalleryG}}', '{{WingW}}', 'Gallery', 2, 'n-g', {{Cache}}),
              ('{{WingX}}', NULL, 'Wing', 0, 'n-x', {{Unpublished}});
            INSERT cms.exhibition_node_translations (node_id, locale, name) VALUES
              ('{{WingW}}', 'en', N'Science Wing'), ('{{WingW}}', 'ar', N'جناح العلوم'), ('{{GalleryG}}', 'en', N'Space Gallery');

            INSERT cms.exhibitions (id, node_id, category, image_url, video_url, availability_from, availability_to, is_trending, trending_order,
                                    target_age_min, target_age_max, sort_order, source_id, {{CacheCols}}) VALUES
              ('{{Open}}', '{{GalleryG}}', 'Kids', N'https://img/open.png', NULL, '{{D(-10)}}', '{{D(10)}}', 1, 2, 6, 12, 2, 'e-open', {{Cache}}),
              ('{{Upcoming}}', '{{GalleryG}}', NULL, NULL, NULL, '{{D(5)}}', '{{D(30)}}', 1, 1, NULL, NULL, 1, 'e-up', {{Cache}}),
              ('{{Ended}}', '{{WingW}}', NULL, NULL, NULL, '{{D(-30)}}', '{{D(-1)}}', 1, 3, NULL, NULL, 3, 'e-ended', {{Cache}}),
              ('{{Hidden}}', '{{GalleryG}}', NULL, NULL, NULL, NULL, NULL, 1, 0, NULL, NULL, 0, 'e-hidden', {{Unpublished}}),
              ('{{NoDates}}', '{{WingW}}', NULL, NULL, NULL, NULL, NULL, 0, NULL, NULL, NULL, 4, 'e-nodates', {{Cache}});
            INSERT cms.exhibition_translations (exhibition_id, locale, name, description, price) VALUES
              ('{{Open}}', 'en', N'Planets', N'Walk through the solar system', N'Free'),
              ('{{Open}}', 'ar', N'الكواكب', N'جولة في المجموعة الشمسية', N'مجاناً'),
              ('{{Ended}}', 'en', N'Old Show', NULL, NULL);

            SET IDENTITY_INSERT cms.update_categories ON;
            INSERT cms.update_categories (id, name_en, name_ar, source_id, {{CacheCols}}) VALUES
              (1, N'Science', N'علوم', 'c-1', {{Cache}}), (2, N'Events', N'فعاليات', 'c-2', {{Cache}}), (3, N'Old', N'قديم', 'c-3', {{Unpublished}});
            SET IDENTITY_INSERT cms.update_categories OFF;
            INSERT cms.updates (id, update_type, category_id, image_url, published_at, source_id, {{CacheCols}}) VALUES
              ('{{U1}}', 'News', 1, NULL, '{{T(-72)}}', 'u-1', {{Cache}}),
              ('{{U2}}', 'Announcement', 2, NULL, '{{T(-48)}}', 'u-2', {{Cache}}),
              ('{{U3}}', 'News', 1, NULL, '{{T(-24)}}', 'u-3', {{Cache}}),
              ('{{UHidden}}', 'News', 1, NULL, '{{T(-1)}}', 'u-h', {{Unpublished}});
            INSERT cms.update_translations (update_id, locale, title, brief, body) VALUES
              ('{{U3}}', 'en', N'New planetarium', N'Opening soon', N'Full story'), ('{{U3}}', 'ar', N'قبة سماوية جديدة', NULL, NULL);

            INSERT cms.events (id, source_system, source_id, starts_at, ends_at, image_url, raw_payload, {{CacheCols}}) VALUES
              ('{{EPast}}', 'tickets', 'ev-1', '{{T(-48)}}', '{{T(-46)}}', NULL, NULL, {{Cache}}),
              ('{{EOngoing}}', 'tickets', 'ev-2', '{{T(-1)}}', '{{T(2)}}', NULL, NULL, {{Cache}}),
              ('{{ENext}}', 'tickets', 'ev-3', '{{T(24)}}', NULL, NULL, N'{"x":1}', {{Cache}}),
              ('{{ELater}}', 'tickets', 'ev-4', '{{T(72)}}', '{{T(74)}}', NULL, NULL, {{Cache}}),
              ('{{EHidden}}', 'tickets', 'ev-5', '{{T(30)}}', NULL, NULL, NULL, {{Unpublished}}),
              ('{{EPastNoEnd}}', 'tickets', 'ev-6', '{{T(-5)}}', NULL, NULL, NULL, {{Cache}});
            INSERT cms.event_translations (event_id, locale, title, description) VALUES
              ('{{ENext}}', 'en', N'Star night', NULL), ('{{ENext}}', 'ar', N'ليلة النجوم', N'رصد');
            """;
        await command.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = NewContext();
        await db.Database.EnsureDeletedAsync();
    }

    public CmsDbContext NewContext() =>
        new(new DbContextOptionsBuilder<CmsDbContext>()
            .UseSqlServer(ConnectionString, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", CmsDbContext.Schema)).Options);

    /// <summary>The real host; only the Users &amp; Identity session handler is swapped for <see cref="FakeSessionHandler"/>.</summary>
    public WebApplicationFactory<Program> Host() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:UsersIdentity", ConnectionString);
            b.ConfigureTestServices(s => s.Configure<AuthenticationOptions>(o =>
                o.SchemeMap[SessionAuthentication.Scheme].HandlerType = typeof(FakeSessionHandler)));
        });
}

[CollectionDefinition("cms")]
public sealed class CmsCollection : ICollectionFixture<CmsFixture>;

/// <summary>"Bearer user-&lt;guid&gt;" is a valid session of that user, any other bearer token is invalid, no header is a guest.</summary>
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

/// <summary>Tests that start the real API host must not read a developer's SMTP user-secrets.</summary>
internal static class HermeticHost
{
    [ModuleInitializer]
    internal static void Pin() => Environment.SetEnvironmentVariable("UsersIdentity__Email__Smtp__Host", "");
}
