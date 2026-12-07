using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ilmi.Modules.Cms.Presentation;
using Ilmi.Modules.UsersIdentity.Presentation;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using static Ilmi.Modules.Cms.Tests.CmsFixture;

namespace Ilmi.Modules.Cms.Tests;

[Collection("cms")]
public class CmsApiTests(CmsFixture db) : IAsyncLifetime
{
    private WebApplicationFactory<Program> host = null!;
    private HttpClient client = null!;

    public Task InitializeAsync() { host = db.Host(); client = host.CreateClient(); return Task.CompletedTask; }
    public async Task DisposeAsync() => await host.DisposeAsync();

    private async Task<JsonElement> Get(string url, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var response = await client.GetAsync(url);
        Assert.Equal(expected, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static Guid[] Ids(JsonElement array) => array.EnumerateArray().Select(i => i.GetProperty("id").GetGuid()).ToArray();
    private static string? Text(JsonElement item, string field, string lang) =>
        item.GetProperty(field).GetProperty(lang) is { ValueKind: JsonValueKind.String } s ? s.GetString() : null;

    [Fact]
    public void Cms_uses_the_session_scheme_name_of_Users_and_Identity() =>
        Assert.Equal(SessionAuthentication.Scheme, CmsAuthentication.SessionScheme);

    // ------------------------------------------------------------------ pages
    [Fact]
    public async Task A_page_returns_both_languages_as_json_and_hides_an_unpublished_copy()
    {
        var terms = await Get("/api/pages/terms");
        Assert.Equal("terms", terms.GetProperty("pageKey").GetString());
        Assert.Equal("Terms", terms.GetProperty("en").GetProperty("blocks")[0].GetProperty("text").GetString());   // JSON, not a string
        Assert.Equal("الشروط", terms.GetProperty("ar").GetProperty("blocks")[0].GetProperty("text").GetString());

        var about = await Get("/api/pages/about");                                 // the ar copy is unpublished
        Assert.Equal("About ilmi", about.GetProperty("en").GetProperty("title").GetString());
        Assert.Equal(JsonValueKind.Null, about.GetProperty("ar").ValueKind);
    }

    [Fact]
    public async Task An_unpublished_or_unknown_page_is_404_and_a_bad_key_is_400()
    {
        Assert.Equal("cms.page_not_found", (await Get("/api/pages/draft", HttpStatusCode.NotFound)).GetProperty("code").GetString());
        await Get("/api/pages/nothing-here", HttpStatusCode.NotFound);
        await Get("/api/pages/bad%20key", HttpStatusCode.BadRequest);
    }

    // ------------------------------------------------------------------ Explore
    [Fact]
    public async Task The_tree_lists_published_nodes_in_order_with_both_names()
    {
        var nodes = await Get("/api/explore/nodes");
        Assert.Equal([WingW, GalleryG], Ids(nodes));
        var gallery = nodes[1];
        Assert.Equal((WingW, "Gallery"), (gallery.GetProperty("parentId").GetGuid(), gallery.GetProperty("nodeType").GetString()));
        Assert.Equal(("جناح العلوم", "Science Wing"), (Text(nodes[0], "name", "ar"), Text(nodes[0], "name", "en")));
        Assert.Equal((null, "Space Gallery"), (Text(gallery, "name", "ar"), Text(gallery, "name", "en")));
    }

    [Fact]
    public async Task Explore_lists_open_and_upcoming_exhibitions_in_order_without_ended_or_unpublished_ones()
    {
        Assert.Equal([Upcoming, Open, NoDates], Ids(await Get("/api/explore/exhibitions")));
        Assert.Equal([Upcoming, Open], Ids(await Get($"/api/explore/exhibitions?nodeId={GalleryG}")));
        Assert.Equal([NoDates], Ids(await Get($"/api/explore/exhibitions?nodeId={WingW}")));     // Ended is in W but has ended

        var open = (await Get("/api/explore/exhibitions")).EnumerateArray().Single(e => e.GetProperty("id").GetGuid() == Open);
        Assert.Equal(("الكواكب", "Planets"), (Text(open, "name", "ar"), Text(open, "name", "en")));
        Assert.Equal((6, 12, "Kids"), (open.GetProperty("targetAgeMin").GetInt32(), open.GetProperty("targetAgeMax").GetInt32(), open.GetProperty("category").GetString()));
    }

    [Fact]
    public async Task Trending_follows_the_trending_order_and_skips_ended_unpublished_and_non_trending_ones() =>
        Assert.Equal([Upcoming, Open], Ids(await Get("/api/explore/exhibitions/trending")));

    [Fact]
    public async Task An_exhibition_detail_has_every_text_in_both_languages_even_after_it_ended()
    {
        var open = await Get($"/api/explore/exhibitions/{Open}");
        Assert.Equal(("جولة في المجموعة الشمسية", "Walk through the solar system"), (Text(open, "description", "ar"), Text(open, "description", "en")));
        Assert.Equal(("مجاناً", "Free"), (Text(open, "price", "ar"), Text(open, "price", "en")));
        Assert.Equal((null, null), (Text(open, "disclaimer", "ar"), Text(open, "disclaimer", "en")));

        Assert.Equal("Old Show", Text(await Get($"/api/explore/exhibitions/{Ended}"), "name", "en"));
        Assert.Equal("cms.exhibition_not_found", (await Get($"/api/explore/exhibitions/{Hidden}", HttpStatusCode.NotFound)).GetProperty("code").GetString());
        await Get($"/api/explore/exhibitions/{Guid.NewGuid()}", HttpStatusCode.NotFound);
    }

    // ------------------------------------------------------------------ Updates
    [Fact]
    public async Task Update_categories_list_only_published_ones_with_both_names()
    {
        var categories = (await Get("/api/updates/categories")).EnumerateArray().ToList();
        Assert.Equal([1, 2], categories.Select(c => c.GetProperty("id").GetInt32()).ToArray());
        Assert.Equal(("علوم", "Science"), (Text(categories[0], "name", "ar"), Text(categories[0], "name", "en")));
    }

    [Fact]
    public async Task Updates_are_newest_first_paged_filtered_and_without_unpublished_ones()
    {
        var all = await Get("/api/updates");
        Assert.Equal(3, all.GetProperty("totalCount").GetInt32());
        Assert.Equal([U3, U2, U1], Ids(all.GetProperty("items")));
        Assert.Equal(("New planetarium", "Opening soon"), (Text(all.GetProperty("items")[0], "title", "en"), Text(all.GetProperty("items")[0], "brief", "en")));

        var page2 = await Get("/api/updates?page=2&pageSize=2");
        Assert.Equal([U1], Ids(page2.GetProperty("items")));
        Assert.Equal(3, page2.GetProperty("totalCount").GetInt32());

        Assert.Equal([U3, U1], Ids((await Get("/api/updates?categoryId=1")).GetProperty("items")));
        Assert.Equal([U2], Ids((await Get("/api/updates?type=announcement")).GetProperty("items")));     // any case
        Assert.Empty(Ids((await Get("/api/updates?categoryId=1&type=Announcement")).GetProperty("items")));
    }

    [Theory]
    [InlineData("?type=Blog")]
    [InlineData("?page=0")]
    [InlineData("?pageSize=101")]
    public async Task A_bad_updates_query_is_400(string query) =>
        Assert.Equal("validation.failed", (await Get($"/api/updates{query}", HttpStatusCode.BadRequest)).GetProperty("code").GetString());

    [Fact]
    public async Task An_update_detail_has_the_body_and_an_unpublished_one_is_404()
    {
        var detail = await Get($"/api/updates/{U3}");
        Assert.Equal(("Full story", "News"), (Text(detail, "body", "en"), detail.GetProperty("updateType").GetString()));
        Assert.Equal("قبة سماوية جديدة", Text(detail, "title", "ar"));
        Assert.Equal("cms.update_not_found", (await Get($"/api/updates/{UHidden}", HttpStatusCode.NotFound)).GetProperty("code").GetString());
    }

    // ------------------------------------------------------------------ events
    [Fact]
    public async Task Upcoming_events_include_ongoing_ones_soonest_first_and_skip_past_and_unpublished_ones()
    {
        var events = await Get("/api/events/upcoming");
        Assert.Equal([EOngoing, ENext, ELater], Ids(events));
        Assert.Equal(("ليلة النجوم", "Star night"), (Text(events[1], "title", "ar"), Text(events[1], "title", "en")));
        Assert.Equal([EOngoing], Ids(await Get("/api/events/upcoming?limit=1")));
        await Get("/api/events/upcoming?limit=0", HttpStatusCode.BadRequest);
    }

    // ------------------------------------------------------------------ onboarding
    [Fact]
    public async Task Onboarding_is_recorded_once_per_device_and_user_and_a_session_records_the_user()
    {
        var device = $"device-{Guid.NewGuid():N}";
        var before = await Get($"/api/onboarding/{device}");
        Assert.False(before.GetProperty("completed").GetBoolean());

        var guest = await client.PostAsJsonAsync("/api/onboarding", new { deviceId = device, platform = "Android" });
        Assert.Equal(HttpStatusCode.OK, guest.StatusCode);
        var first = (await guest.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("completedAt").GetDateTime();
        var repeat = await (await client.PostAsJsonAsync("/api/onboarding", new { deviceId = device })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(first, repeat.GetProperty("completedAt").GetDateTime());          // idempotent for the guest

        var userId = Guid.NewGuid();
        var signedIn = host.CreateClient();
        signedIn.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", $"user-{userId}");
        Assert.Equal(HttpStatusCode.OK, (await signedIn.PostAsJsonAsync("/api/onboarding", new { deviceId = device, platform = "ios" })).StatusCode);

        var status = await Get($"/api/onboarding/{device}");
        Assert.True(status.GetProperty("completed").GetBoolean());
        Assert.Equal(first, status.GetProperty("completedAt").GetDateTime());          // the first completion on the device

        await using var ctx = db.NewContext();
        var rows = await ctx.OnboardingCompletions.AsNoTracking().Where(o => o.DeviceId == device).OrderBy(o => o.Id).ToListAsync();
        Assert.Equal(2, rows.Count);                                                    // one per (device, user)
        Assert.Equal((null, userId), (rows[0].UserId, rows[1].UserId!.Value));
        Assert.Equal("Android", rows[0].Platform.ToString());
    }

    [Fact]
    public async Task A_bad_onboarding_request_is_400()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/onboarding", new { deviceId = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/onboarding", new { deviceId = new string('d', 101) })).StatusCode);
        var badPlatform = await client.PostAsJsonAsync("/api/onboarding", new { deviceId = "d1", platform = "Windows" });
        Assert.Equal(HttpStatusCode.BadRequest, badPlatform.StatusCode);
        Assert.Equal("validation.failed", (await badPlatform.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task The_OpenAPI_document_builds_and_lists_the_Cms_endpoints()
    {
        var response = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var paths = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("paths").EnumerateObject().Select(p => p.Name).ToList();
        foreach (var path in new[] { "/api/pages/{pageKey}", "/api/explore/nodes", "/api/explore/exhibitions", "/api/explore/exhibitions/trending",
                     "/api/explore/exhibitions/{id}", "/api/updates", "/api/updates/categories", "/api/updates/{id}", "/api/events/upcoming",
                     "/api/onboarding", "/api/onboarding/{deviceId}" })
            Assert.Contains(path, paths);
    }
}
