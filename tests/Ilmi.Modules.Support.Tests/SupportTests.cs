using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ilmi.Modules.Support.Application.Commands.Tickets;
using Ilmi.Modules.Support.Application.Queries.Tickets;
using Ilmi.Modules.Support.Domain.Entities;
using Ilmi.Modules.Support.Presentation;
using Ilmi.Modules.UsersIdentity.Presentation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Ilmi.Modules.Support.Tests;

internal static class Tickets
{
    /// <summary>A valid Contact Us form: Saudi Arabia (id 1) takes 9-digit numbers.</summary>
    public static SubmitSupportTicketCommand Valid() =>
        new(3, "Sara", "Alharbi", "sara@example.com", 1, "512345678", "The exhibition map does not load on my phone.");
}

public class SubmitTicketValidatorTests
{
    [Fact]
    public void A_complete_form_is_valid_and_Arabic_names_are_accepted()
    {
        var v = new SubmitSupportTicketValidator();
        Assert.True(v.Validate(Tickets.Valid()).IsValid);
        Assert.True(v.Validate(Tickets.Valid() with { FirstName = "سارة", LastName = "الحربي" }).IsValid);
    }

    [Fact]
    public void Each_bad_field_is_rejected()
    {
        var v = new SubmitSupportTicketValidator();
        var good = Tickets.Valid();
        var cases = new Dictionary<string, SubmitSupportTicketCommand>
        {
            ["no type"] = good with { TicketTypeId = 0 },
            ["empty first name"] = good with { FirstName = " " },
            ["digits in last name"] = good with { LastName = "Alharbi2" },
            ["251-character name"] = good with { FirstName = new string('a', 251) },
            ["bad email"] = good with { Email = "sara@" },
            ["no country"] = good with { MobileCountryId = 0 },
            ["letters in mobile"] = good with { MobileNationalNumber = "5123abc78" },
            ["3-digit mobile"] = good with { MobileNationalNumber = "512" },
            ["empty description"] = good with { Description = "   " },
            ["2501-character description"] = good with { Description = new string('d', 2501) }
        };
        foreach (var (name, cmd) in cases) Assert.False(v.Validate(cmd).IsValid, name);
    }
}

[Collection("sql")]
public class SupportFlowTests(SqlServerFixture db)
{
    [Fact]
    public async Task The_five_SRS_ticket_types_are_seeded_in_order()
    {
        await using var app = new SupportTestApp(db);
        var types = (await app.Query(new GetTicketTypesQuery())).Value;
        Assert.Equal(["Feedback", "BugReport", "Inquiry", "Complaint", "Other"], types.Select(t => t.Code).ToArray());
        Assert.Equal(["Feedback", "Bug Report", "Inquiry", "Complaints", "Other"], types.Select(t => t.NameEn).ToArray());
        Assert.Equal("استفسار", types[2].NameAr);
    }

    [Fact]
    public async Task Ticket_statuses_list_the_active_states_in_order_and_hide_inactive_ones()
    {
        await using var app = new SupportTestApp(db);
        var statuses = (await app.Query(new GetTicketStatusesQuery())).Value;
        var submitted = Assert.Single(statuses);                                     // Phase 1 seeds Submitted only
        Assert.Equal((TicketStatusCodes.Submitted, "Submitted", "تم الإرسال"), (submitted.Code, submitted.NameEn, submitted.NameAr));

        await using var ctx = db.NewContext();
        await ctx.Database.ExecuteSqlRawAsync(
            "INSERT support.ticket_statuses (code, name_en, name_ar, sort_order, is_active) VALUES ('ZTestHidden', N'Hidden', N'مخفي', 0, 0), ('ZTestFirst', N'First', N'أول', 0, 1)");
        try
        {
            var codes = (await app.Query(new GetTicketStatusesQuery())).Value.Select(s => s.Code).ToArray();
            Assert.Equal(["ZTestFirst", TicketStatusCodes.Submitted], codes);        // sort_order first; inactive left out
        }
        finally
        {
            await ctx.Database.ExecuteSqlRawAsync("DELETE FROM support.ticket_statuses WHERE code IN ('ZTestHidden', 'ZTestFirst')");
        }
    }

    [Fact]
    public async Task A_guest_ticket_is_stored_as_typed_with_a_five_digit_number_and_the_Submitted_status()
    {
        await using var app = new SupportTestApp(db);
        var result = await app.Send(Tickets.Valid() with { FirstName = "  Sara ", Email = " sara@example.com " });
        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.InRange(result.Value.TicketNumber, 10000, 99999);

        await using var ctx = db.NewContext();
        var stored = await ctx.SupportTickets.AsNoTracking().SingleAsync(t => t.Id == result.Value.TicketId);
        Assert.Equal(result.Value.TicketNumber, stored.TicketNumber);
        Assert.Null(stored.UserId);                                                  // guest
        Assert.Equal(TicketStatusCodes.Submitted, stored.StatusCode);
        Assert.Equal(("Sara", "Alharbi", "sara@example.com"), (stored.FirstName, stored.LastName, stored.Email));
        Assert.Equal(((short)3, (short)1, "512345678"), (stored.TicketTypeId, stored.MobileCountryId, stored.MobileNationalNumber));
        Assert.Null(stored.Title);                                                   // deferred (Q15)
        // submitted_at comes from the handler, created_at from the save a moment later (separate clock reads).
        Assert.InRange(stored.CreatedAt - stored.SubmittedAt, TimeSpan.Zero, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task A_signed_in_users_ticket_records_the_user_and_numbers_keep_increasing()
    {
        await using var app = new SupportTestApp(db);
        app.Current.UserId = Guid.NewGuid();
        var first = await app.Send(Tickets.Valid());
        var second = await app.Send(Tickets.Valid());
        Assert.True(second.Value.TicketNumber > first.Value.TicketNumber);

        await using var ctx = db.NewContext();
        Assert.Equal(app.Current.UserId, (await ctx.SupportTickets.AsNoTracking().SingleAsync(t => t.Id == first.Value.TicketId)).UserId);
    }

    [Fact]
    public async Task Unknown_type_unknown_country_and_a_wrong_mobile_length_are_refused_without_storing_a_ticket()
    {
        await using var app = new SupportTestApp(db);
        await using var ctx = db.NewContext();
        var before = await ctx.SupportTickets.CountAsync();

        Assert.Equal("support.unknown_ticket_type", (await app.Send(Tickets.Valid() with { TicketTypeId = 99 })).Error!.Code);
        Assert.Equal("support.unknown_country", (await app.Send(Tickets.Valid() with { MobileCountryId = 999 })).Error!.Code);
        Assert.Equal("support.mobile_length_invalid", (await app.Send(Tickets.Valid() with { MobileNationalNumber = "51234567" })).Error!.Code);
        Assert.Equal("validation.failed", (await app.Send(Tickets.Valid() with { Email = "nope" })).Error!.Code);
        Assert.Equal(before, await ctx.SupportTickets.CountAsync());
    }

    [Fact]
    public async Task An_inactive_ticket_type_is_hidden_and_refused()
    {
        await using var ctx = db.NewContext();
        await ctx.Database.ExecuteSqlRawAsync("UPDATE support.ticket_types SET is_active = 0 WHERE id = 5");
        try
        {
            await using var app = new SupportTestApp(db);
            Assert.DoesNotContain((await app.Query(new GetTicketTypesQuery())).Value, t => t.Id == 5);
            Assert.Equal("support.unknown_ticket_type", (await app.Send(Tickets.Valid() with { TicketTypeId = 5 })).Error!.Code);
        }
        finally
        {
            await ctx.Database.ExecuteSqlRawAsync("UPDATE support.ticket_types SET is_active = 1 WHERE id = 5");
        }
    }
}

[Collection("sql")]
public class SupportHttpTests(SqlServerFixture db)
{
    /// <summary>The real host. Only the Users &amp; Identity session handler is swapped for <see cref="FakeSessionHandler"/>.</summary>
    private WebApplicationFactory<Program> Factory() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseSetting("ConnectionStrings:UsersIdentity", db.ConnectionString);
            b.ConfigureTestServices(s => s.Configure<AuthenticationOptions>(o =>
                o.SchemeMap[SessionAuthentication.Scheme].HandlerType = typeof(FakeSessionHandler)));
        });

    private static object Form() => new
    {
        ticketTypeId = 1, firstName = "Sara", lastName = "Alharbi", email = "sara@example.com", mobileCountryId = 1,
        mobileNationalNumber = "512345678", description = "Thank you for the new gallery."
    };

    private async Task<Guid?> StoredUserId(HttpResponseMessage created) =>
        await StoredUserId((await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("ticketId").GetGuid());

    private async Task<Guid?> StoredUserId(Guid id)
    {
        await using var ctx = db.NewContext();
        return (await ctx.SupportTickets.AsNoTracking().SingleAsync(t => t.Id == id)).UserId;
    }

    [Fact]
    public void Support_uses_the_session_scheme_name_of_Users_and_Identity() =>
        Assert.Equal(SessionAuthentication.Scheme, SupportAuthentication.SessionScheme);

    [Fact]
    public async Task Ticket_types_are_public()
    {
        await using var factory = Factory();
        var response = await factory.CreateClient().GetAsync("/api/support/ticket-types");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(5, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetArrayLength());
    }

    [Fact]
    public async Task Ticket_statuses_are_public()
    {
        await using var factory = Factory();
        var response = await factory.CreateClient().GetAsync("/api/support/ticket-statuses");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var item = Assert.Single((await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray());
        Assert.Equal("code,nameAr,nameEn", string.Join(",", item.EnumerateObject().Select(p => p.Name).Order()));
        Assert.Equal("Submitted", item.GetProperty("code").GetString());
    }

    [Fact]
    public async Task A_guest_submits_and_gets_201_with_the_ticket_number()
    {
        await using var factory = Factory();
        var response = await factory.CreateClient().PostAsJsonAsync("/api/support/tickets", Form());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("submittedAt,ticketId,ticketNumber", string.Join(",", body.EnumerateObject().Select(p => p.Name).Order()));
        Assert.InRange(body.GetProperty("ticketNumber").GetInt32(), 10000, 99999);
        Assert.Null(await StoredUserId(body.GetProperty("ticketId").GetGuid()));
    }

    [Fact]
    public async Task A_valid_session_links_the_ticket_to_the_user_and_an_invalid_one_is_treated_as_a_guest()
    {
        await using var factory = Factory();
        var userId = Guid.NewGuid();
        var signedIn = factory.CreateClient();
        signedIn.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", $"user-{userId}");
        var linked = await signedIn.PostAsJsonAsync("/api/support/tickets", Form());
        Assert.Equal(HttpStatusCode.Created, linked.StatusCode);
        Assert.Equal(userId, await StoredUserId(linked));

        var badToken = factory.CreateClient();
        badToken.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "expired-or-forged");
        var guest = await badToken.PostAsJsonAsync("/api/support/tickets", Form());
        Assert.Equal(HttpStatusCode.Created, guest.StatusCode);
        Assert.Null(await StoredUserId(guest));
    }

    [Fact]
    public async Task A_bad_form_gets_400_problem_details_with_a_code()
    {
        await using var factory = Factory();
        var response = await factory.CreateClient().PostAsJsonAsync("/api/support/tickets", new
        {
            ticketTypeId = 1, firstName = "Sara1", lastName = "Alharbi", email = "sara@example.com", mobileCountryId = 1,
            mobileNationalNumber = "512345678", description = "x"
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("validation.failed", (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }
}
