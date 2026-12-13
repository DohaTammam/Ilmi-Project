using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Ilmi.Modules.Family.Domain.Enums;
using Ilmi.Modules.Family.Presentation;
using Ilmi.Modules.UsersIdentity.Contracts.Services;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.Modules.UsersIdentity.Presentation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static Ilmi.Modules.Family.Tests.FamilyFixture;

namespace Ilmi.Modules.Family.Tests;

[Collection("family")]
public class AddDependentTests(FamilyFixture app)
{
    private static readonly DateOnly Today = DateOnly.FromDateTime(DateTime.UtcNow);
    private static DateOnly Aged(int years) => Today.AddYears(-years).AddDays(-1);

    private static object Form(string email, string mobile, DateOnly dob, string firstName = "Omar") => new
    {
        firstName, lastName = "Alharbi", email, mobileCountryId = 1, mobileNationalNumber = mobile,
        dateOfBirth = dob.ToString("yyyy-MM-dd"), gender = "Male", newsletterOptIn = false, disabilityTypeIds = new[] { 1 },
        language = "ar", acceptedTerms = true
    };

    private static async Task<JsonElement> Json(HttpResponseMessage r) => await r.Content.ReadFromJsonAsync<JsonElement>();
    private static async Task<string?> Code(HttpResponseMessage r) => (await Json(r)).GetProperty("code").GetString();

    /// <summary>The whole UC013 flow; returns the verify response.</summary>
    private async Task<HttpResponseMessage> AddAsync(Account parent, string email, string mobile, DateOnly dob, string firstName = "Omar")
    {
        var sent = await parent.Client.PostAsJsonAsync("/api/family/dependents", Form(email, mobile, dob, firstName));
        Assert.Equal(HttpStatusCode.OK, sent.StatusCode);
        Assert.Equal(OtpPurpose.DependentCreation, app.Email.LastPurpose(email));
        return await parent.Client.PostAsJsonAsync("/api/family/dependents/verify", new { email, code = app.Email.LastCode(email) });
    }

    private async Task<int> FailedAttempts(Guid parentId)
    {
        await using var scope = app.Host.Services.CreateAsyncScope();
        return (await scope.ServiceProvider.GetRequiredService<IAddDependentLockout>().GetStatusAsync(parentId)).FailedAttempts;
    }

    [Fact]
    public void Family_uses_the_session_scheme_name_of_Users_and_Identity() =>
        Assert.Equal(SessionAuthentication.Scheme, FamilyAuthentication.SessionScheme);

    [Fact]
    public async Task An_adult_adds_a_child_with_their_own_mobile_and_the_child_can_sign_in_with_the_emailed_password()
    {
        var parent = await app.RegisterAndSignInAsync(new DateOnly(1988, 3, 3));
        var childEmail = NewEmail();

        var response = await AddAsync(parent, childEmail, parent.Mobile, Aged(8));       // BR05: the Parent's own mobile number
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await Json(response);
        Assert.Equal("INF006", body.GetProperty("messageCode").GetString());
        Assert.True(body.GetProperty("passwordEmailed").GetBoolean());
        var childId = body.GetProperty("dependentUserId").GetGuid();

        var listed = Assert.Single(body.GetProperty("family").GetProperty("dependents").EnumerateArray());   // step 9: the updated family
        Assert.Equal((childId, "Omar", "Child", "Active", "Created"),
            (listed.GetProperty("userId").GetGuid(), listed.GetProperty("firstName").GetString(), listed.GetProperty("lifeStage").GetString(),
             listed.GetProperty("accountStatus").GetString(), listed.GetProperty("linkMethod").GetString()));
        Assert.False(listed.TryGetProperty("qrCode", out _));                                 // BR04: only the holder sees the QR code

        // BR01/BR02: the dependent never chose a password, received one by email (MSG003) and can sign in with it.
        var childClient = await app.SignInAsync(childEmail, app.Email.Passwords[childEmail]);
        var profile = await Json(await childClient.GetAsync("/api/me"));
        Assert.Equal(childId, profile.GetProperty("id").GetGuid());

        await using (var users = app.Users())
        {
            var profile2 = await users.ExternalUsers.AsNoTracking().SingleAsync(p => p.UserId == childId);
            Assert.Equal(parent.UserId, profile2.TermsAcceptedByUserId);                     // the Parent accepted the terms
            Assert.Equal("+966" + parent.Mobile, profile2.MobileE164);
            var createdBy = await users.Database.SqlQueryRaw<Guid?>("SELECT created_by_user_id AS [Value] FROM users.users WHERE id = {0}", childId).SingleAsync();
            Assert.Equal(parent.UserId, createdBy);                                          // and created the account
        }
        Assert.Contains("Parent", await Rules(parent));                                       // Adult -> Parent

        await using (var family = app.Family())
        {
            var link = await family.FamilyLinks.AsNoTracking().SingleAsync(l => l.DependentUserId == childId);
            Assert.Equal((parent.UserId, LinkStatus.Active, LinkMethod.Created, (Guid?)parent.UserId),
                (link.GuardianUserId, link.Status, link.LinkMethod, link.CreatedBy));
        }
        await using (var notifications = app.Notifications())
        {
            var inApp = await notifications.Notifications.AsNoTracking().SingleAsync(n => n.UserId == childId);
            Assert.Equal("MSG003", inApp.TemplateCode);
            Assert.DoesNotContain(app.Email.Passwords[childEmail], inApp.ParametersJson);    // never the password in the app
        }
    }

    private static async Task<string[]> Rules(Account account) =>
        (await Json(await account.Client.GetAsync("/api/me/rules"))).EnumerateArray().Select(r => r.GetProperty("code").GetString()!).ToArray();

    [Fact]
    public async Task A_parent_adds_a_teen_too_sharing_the_same_mobile_and_the_family_lists_both_in_order()
    {
        var parent = await app.RegisterAndSignInAsync(new DateOnly(1985, 6, 6));
        Assert.Equal(HttpStatusCode.Created, (await AddAsync(parent, NewEmail(), parent.Mobile, Aged(7), "Sara")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await AddAsync(parent, NewEmail(), parent.Mobile, Aged(15), "Omar")).StatusCode);   // BR05 again

        var family = (await Json(await parent.Client.GetAsync("/api/family"))).GetProperty("dependents").EnumerateArray().ToList();
        Assert.Equal([("Sara", "Child"), ("Omar", "Teen")], family.Select(d => (d.GetProperty("firstName").GetString(), d.GetProperty("lifeStage").GetString())).ToArray());
        Assert.Contains("Parent", await Rules(parent));                                       // stays a Parent
    }

    [Theory]
    [InlineData(20)]    // an Adult
    [InlineData(17)]    // Adult from 17
    [InlineData(4)]     // under the minimum account age (6)
    public async Task Only_a_child_or_a_teen_can_be_added(int age)
    {
        var parent = await app.RegisterAndSignInAsync(new DateOnly(1980, 1, 1));
        var response = await parent.Client.PostAsJsonAsync("/api/family/dependents", Form(NewEmail(), NewMobile(), Aged(age)));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("dependent.age_invalid", await Code(response));
    }

    [Fact]
    public async Task A_used_email_or_a_bad_form_is_refused_before_any_code_is_sent()
    {
        var parent = await app.RegisterAndSignInAsync(new DateOnly(1980, 1, 1));
        var taken = await parent.Client.PostAsJsonAsync("/api/family/dependents", Form(parent.Email, NewMobile(), Aged(9)));
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        Assert.Equal("registration.email_taken", await Code(taken));

        var badName = await parent.Client.PostAsJsonAsync("/api/family/dependents", Form(NewEmail(), NewMobile(), Aged(9), firstName: "Omar1"));
        Assert.Equal("validation.failed", await Code(badName));
        var noTerms = await parent.Client.PostAsJsonAsync("/api/family/dependents", new
        {
            firstName = "Omar", lastName = "Alharbi", email = NewEmail(), mobileCountryId = 1, mobileNationalNumber = NewMobile(),
            dateOfBirth = Aged(9).ToString("yyyy-MM-dd"), language = "ar", acceptedTerms = false
        });
        Assert.Equal("validation.failed", await Code(noTerms));
    }

    [Fact]
    public async Task A_teen_cannot_add_a_dependent_and_a_session_is_required()
    {
        var teen = await app.RegisterAndSignInAsync(Aged(15));
        var response = await teen.Client.PostAsJsonAsync("/api/family/dependents", Form(NewEmail(), NewMobile(), Aged(8)));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("family.guardian_not_allowed", await Code(response));

        var anonymous = app.Host.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.PostAsJsonAsync("/api/family/dependents", Form(NewEmail(), NewMobile(), Aged(8)))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/family")).StatusCode);
    }

    [Fact]
    public async Task A_wrong_code_is_refused_and_counted_and_success_resets_the_count()
    {
        var parent = await app.RegisterAndSignInAsync(new DateOnly(1980, 1, 1));
        var email = NewEmail();
        Assert.Equal(HttpStatusCode.OK, (await parent.Client.PostAsJsonAsync("/api/family/dependents", Form(email, NewMobile(), Aged(10)))).StatusCode);
        var good = app.Email.LastCode(email);
        var wrong = good == "0000" ? "0001" : "0000";

        var refused = await parent.Client.PostAsJsonAsync("/api/family/dependents/verify", new { email, code = wrong });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal("otp.invalid_or_expired", await Code(refused));
        Assert.Equal(1, await FailedAttempts(parent.UserId));                                // a failed Add Dependent attempt (Q21: never locks yet)

        Assert.Equal(HttpStatusCode.Created, (await parent.Client.PostAsJsonAsync("/api/family/dependents/verify", new { email, code = good })).StatusCode);
        Assert.Equal(0, await FailedAttempts(parent.UserId));
    }

    [Fact]
    public async Task Another_parent_cannot_complete_a_dependent_started_by_someone_else()
    {
        var first = await app.RegisterAndSignInAsync(new DateOnly(1980, 1, 1));
        var other = await app.RegisterAndSignInAsync(new DateOnly(1981, 1, 1));
        var email = NewEmail();
        Assert.Equal(HttpStatusCode.OK, (await first.Client.PostAsJsonAsync("/api/family/dependents", Form(email, NewMobile(), Aged(10)))).StatusCode);

        var hijack = await other.Client.PostAsJsonAsync("/api/family/dependents/verify", new { email, code = app.Email.LastCode(email) });
        Assert.Equal(HttpStatusCode.BadRequest, hijack.StatusCode);
        Assert.Equal("otp.invalid_or_expired", await Code(hijack));
        await using var users = app.Users();
        Assert.False(await users.Users.AnyAsync(u => u.Email == email));                    // no account was created
        Assert.Empty((await Json(await other.Client.GetAsync("/api/family"))).GetProperty("dependents").EnumerateArray());
    }
}
