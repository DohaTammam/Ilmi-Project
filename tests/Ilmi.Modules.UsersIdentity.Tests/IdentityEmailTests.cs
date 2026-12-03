using System.Security.Cryptography;
using Ilmi.Modules.UsersIdentity.Application;
using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Ilmi.Modules.UsersIdentity.Application.Commands.Identity;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.Modules.UsersIdentity.Infrastructure;
using Ilmi.Modules.UsersIdentity.Infrastructure.ExternalServices;
using Microsoft.Extensions.DependencyInjection;

namespace Ilmi.Modules.UsersIdentity.Tests;

/// <summary>The wording of the module's emails, independent of how they are delivered.</summary>
public class IdentityEmailContentTests
{
    [Fact]
    public void An_otp_email_carries_the_code_and_lifetime_in_the_body_but_never_in_the_subject()
    {
        var content = IdentityEmailContent.Otp(OtpPurpose.Login, "4821", TimeSpan.FromSeconds(180));
        Assert.Contains("4821", content.Text);
        Assert.Contains("4821", content.Html);
        Assert.Contains("3 minutes", content.Text);
        Assert.DoesNotContain("4821", content.Subject);
    }

    [Fact]
    public void The_generated_password_is_html_encoded_in_the_html_part_only()
    {
        var content = IdentityEmailContent.GeneratedPassword("a<b>&c!");
        Assert.Contains("a<b>&c!", content.Text);
        Assert.Contains("a&lt;b&gt;&amp;c!", content.Html);
    }

    [Fact]
    public void Every_purpose_has_its_own_subject_and_never_leaks_the_code_into_it()
    {
        var subjects = Enum.GetValues<OtpPurpose>().Select(p => IdentityEmailContent.Otp(p, "9137", TimeSpan.FromSeconds(180)).Subject).ToList();
        Assert.Equal(subjects.Count, subjects.Distinct().Count());
        Assert.DoesNotContain(subjects, s => s.Contains("9137"));
    }

    [Theory]
    [InlineData(180, "3 minutes")]
    [InlineData(60, "1 minute")]
    [InlineData(90, "90 seconds")]
    public void The_lifetime_is_described_in_whole_minutes_when_possible(int seconds, string expected) =>
        Assert.Contains(expected, IdentityEmailContent.Otp(OtpPurpose.Login, "1234", TimeSpan.FromSeconds(seconds)).Text);
}

/// <summary>Until a real email sender is registered, the module keeps the placeholder that refuses to send.</summary>
public class EmailSenderRegistrationTests
{
    private static readonly IdentityCryptoOptions Crypto = new()
    {
        OtpHmacKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
        PayloadEncryptionKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
    };

    [Fact]
    public void Without_a_configured_sender_the_module_keeps_the_placeholder_that_refuses_to_send()
    {
        var services = new ServiceCollection();
        services.AddUsersIdentityInfrastructure("Server=x", Crypto, new IdentitySecurityOptions());
        Assert.IsType<UnconfiguredEmailSender>(services.BuildServiceProvider().GetRequiredService<IIdentityEmailSender>());
    }

    [Fact]
    public async Task The_placeholder_fails_loudly_as_an_email_integration_failure()
    {
        var sender = new UnconfiguredEmailSender();
        var ex = await Assert.ThrowsAsync<ExternalIntegrationException>(() =>
            sender.SendOtpAsync("a@example.com", OtpPurpose.Login, "1234", TimeSpan.FromSeconds(180), default));
        Assert.Equal("Email", ex.Integration);
        Assert.DoesNotContain("1234", ex.ToString());
        await Assert.ThrowsAsync<ExternalIntegrationException>(() => sender.SendGeneratedPasswordAsync("a@example.com", "Pw-123!", default));
    }
}

/// <summary>Proves, with the real flows, that each OTP email is addressed to the address the flow supplies.</summary>
[Collection("sql")]
public class OtpRecipientFlowTests(SqlServerFixture db)
{
    [Fact]
    public async Task Registration_sends_the_code_to_the_email_in_the_request()
    {
        await using var app = new TestApp(db);
        var form = app.RegistrationForm(email: "  Sara.Alharbi@Example.com ");
        Assert.True((await app.Send(form)).IsSuccess);
        Assert.Equal("Sara.Alharbi@Example.com", app.Email.LastOtpRecipient);          // trimmed, otherwise as typed
        Assert.Equal(OtpPurpose.Registration, app.Email.LastOtpPurpose);
    }

    [Fact]
    public async Task Registration_then_the_generated_password_go_to_the_registered_address()
    {
        await using var app = new TestApp(db);
        var (_, email, _) = await app.RegisterAsync();
        Assert.Equal(email, app.Email.LastPasswordRecipient);
    }

    [Fact]
    public async Task Login_and_password_reset_send_the_code_to_the_account_email_and_resend_to_the_same_address()
    {
        await using var app = new TestApp(db);
        var (_, email, password) = await app.RegisterAsync();

        Assert.True((await app.Send(new LoginWithPasswordCommand(email, password))).IsSuccess);
        Assert.Equal(OtpPurpose.Login, app.Email.LastOtpPurpose);
        Assert.Equal(email, app.Email.LastOtpRecipient, ignoreCase: true);

        app.Clock.Advance(TimeSpan.FromSeconds(61));
        Assert.True((await app.Send(new ResendOtpCommand(OtpPurpose.Login, email))).IsSuccess);
        Assert.Equal(email, app.Email.LastOtpRecipient, ignoreCase: true);

        app.Clock.Advance(TimeSpan.FromSeconds(61));
        Assert.True((await app.Send(new RequestPasswordResetCommand(email))).IsSuccess);
        Assert.Equal(OtpPurpose.PasswordReset, app.Email.LastOtpPurpose);
        Assert.Equal(email, app.Email.LastOtpRecipient, ignoreCase: true);
    }
}
