using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Ilmi.Modules.Platform.Contracts.Services;
using Ilmi.Modules.Platform.Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ilmi.Modules.Platform.Tests;

[Collection("sql")]
public class PlatformTests(SqlServerFixture db)
{
    private WebApplicationFactory<Program> Factory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b => b.UseSetting("ConnectionStrings:UsersIdentity", db.ConnectionString));

    private ServiceProvider Services() => new ServiceCollection().AddPlatformInfrastructure(db.ConnectionString).BuildServiceProvider();

    [Fact]
    public async Task Country_lookup_is_public_and_lists_the_active_countries_in_display_order_with_Saudi_Arabia_first()
    {
        await using var factory = Factory();
        var response = await factory.CreateClient().GetAsync("/api/lookups/countries");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var items = (await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().ToList();
        Assert.Equal(245, items.Count);                                           // the seeded catalogue, all active
        var first = items[0];
        Assert.Equal(1, first.GetProperty("id").GetInt16());
        Assert.Equal("Saudi Arabia", first.GetProperty("nameEn").GetString());
        Assert.Equal("المملكة العربية السعودية", first.GetProperty("nameAr").GetString());
        Assert.Equal("+966", first.GetProperty("callingCode").GetString());
        Assert.Equal((9, 9), (first.GetProperty("minLength").GetByte(), first.GetProperty("maxLength").GetByte()));
        Assert.True(first.GetProperty("isDefault").GetBoolean());
        Assert.Single(items, i => i.GetProperty("isDefault").GetBoolean());
        var ids = items.Select(i => i.GetProperty("id").GetInt16()).ToList();
        Assert.Equal(ids.Order().ToList(), ids);                                  // sort_order = id in the seed
    }

    [Fact]
    public async Task An_inactive_country_is_left_out_of_the_lookup()
    {
        await using (var ctx = db.NewContext())
            await ctx.Database.ExecuteSqlRawAsync("UPDATE platform.country_calling_codes SET is_active = 0 WHERE id = 245");
        try
        {
            await using var factory = Factory();
            var items = (await (await factory.CreateClient().GetAsync("/api/lookups/countries")).Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray();
            Assert.DoesNotContain(items, i => i.GetProperty("id").GetInt16() == 245);
        }
        finally
        {
            await using var ctx = db.NewContext();
            await ctx.Database.ExecuteSqlRawAsync("UPDATE platform.country_calling_codes SET is_active = 1 WHERE id = 245");
        }
    }

    [Fact]
    public async Task The_settings_contract_reads_a_seeded_setting_and_returns_null_for_an_unknown_key()
    {
        await using var sp = Services();
        await using var scope = sp.CreateAsyncScope();
        var settings = scope.ServiceProvider.GetRequiredService<ISettingsDirectory>();

        var otp = await settings.FindAsync("otp.expiry_seconds");
        Assert.NotNull(otp);
        Assert.Equal(("otp.expiry_seconds", "180", "Duration"), (otp.Key, otp.Value, otp.ValueType));
        Assert.Equal("Int", (await settings.FindAsync("login.max_failures"))!.ValueType);
        Assert.Null(await settings.FindAsync("no.such.setting"));
    }
}
