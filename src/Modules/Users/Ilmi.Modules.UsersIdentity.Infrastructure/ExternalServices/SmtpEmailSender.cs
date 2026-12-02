using System.Net;
using Ilmi.Modules.UsersIdentity.Application;
using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Ilmi.Modules.UsersIdentity.Infrastructure.ExternalServices;

public enum SmtpSecurity { StartTls, SslOnConnect, None }

/// <summary>
/// SMTP settings (<c>UsersIdentity:Email:Smtp</c>). Any provider that offers SMTP works (Amazon SES, SendGrid, Postmark, Mailgun,
/// Microsoft 365, or Mailpit / Papercut for development). The host and sender are plain settings; <see cref="UserName"/> and
/// <see cref="Password"/> are secrets and come from user-secrets or environment variables, never from a committed file.
/// An empty <see cref="Host"/> means "not configured": the module then keeps <c>UnconfiguredEmailSender</c> (HTTP 503).
/// </summary>
public sealed class SmtpEmailOptions
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public SmtpSecurity Security { get; set; } = SmtpSecurity.StartTls;
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string? FromAddress { get; set; }
    public string FromName { get; set; } = "Ilmi";
    public int TimeoutSeconds { get; set; } = 30;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host);

    /// <summary>Fails fast at startup, naming the setting. Credentials are never accepted over an unencrypted connection.</summary>
    internal void Validate()
    {
        var problems = new List<string>();
        if (Port is < 1 or > 65535) problems.Add("Port must be between 1 and 65535.");
        if (TimeoutSeconds is < 1 or > 300) problems.Add("TimeoutSeconds must be between 1 and 300.");
        if (!MailboxAddress.TryParse(FromAddress ?? "", out var from) || string.IsNullOrEmpty(from.Domain)) problems.Add("FromAddress must be a valid email address.");
        if (string.IsNullOrWhiteSpace(UserName) != string.IsNullOrWhiteSpace(Password)) problems.Add("UserName and Password must be set together.");
        if (!string.IsNullOrWhiteSpace(UserName) && Security == SmtpSecurity.None) problems.Add("Credentials require Security StartTls or SslOnConnect.");
        if (problems.Count > 0)
            throw new InvalidOperationException("Invalid email configuration (UsersIdentity:Email:Smtp). " + string.Join(" ", problems));
    }
}

/// <summary>Subject and bodies of one email. Wording lives here, apart from the OTP rules.</summary>
public sealed record EmailContent(string Subject, string Text, string Html);

/// <summary>Builds the emails the module sends. Codes and passwords appear only in the message body, never in a log or an exception.</summary>
public static class IdentityEmailContent
{
    public static EmailContent Otp(OtpPurpose purpose, string code, TimeSpan lifetime)
    {
        var (subject, intro) = purpose switch
        {
            OtpPurpose.Registration => ("Confirm your email for Ilmi", "Use this code to confirm your email address and finish creating your Ilmi account."),
            OtpPurpose.Login => ("Your Ilmi sign-in code", "Use this code to sign in to Ilmi."),
            OtpPurpose.PasswordReset => ("Reset your Ilmi password", "Use this code to reset your Ilmi password."),
            OtpPurpose.DependentCreation => ("Confirm adding a dependent on Ilmi", "Use this code to confirm adding a dependent to your Ilmi account."),
            OtpPurpose.EmailChange => ("Confirm your new email for Ilmi", "Use this code to confirm your new email address for Ilmi."),
            _ => ("Your Ilmi verification code", "Use this code to verify your request.")
        };
        var expires = Describe(lifetime);
        var text = $"{intro}\n\nVerification code: {code}\n\nThe code expires in {expires}. If you did not request it, ignore this email. Never share this code with anyone.";
        var html = $"<p>{Enc(intro)}</p><p style=\"font-size:24px;letter-spacing:4px\"><strong>{Enc(code)}</strong></p>" +
                   $"<p>The code expires in {Enc(expires)}. If you did not request it, ignore this email. Never share this code with anyone.</p>";
        return new EmailContent(subject, text, html);
    }

    public static EmailContent GeneratedPassword(string password)
    {
        const string intro = "Your Ilmi account has been created. Use this password to sign in.";
        const string outro = "Keep it private. You can change it after you sign in.";
        return new EmailContent("Your Ilmi account password",
            $"{intro}\n\nPassword: {password}\n\n{outro}",
            $"<p>{intro}</p><p><strong>{Enc(password)}</strong></p><p>{outro}</p>");
    }

    private static string Describe(TimeSpan lifetime) =>
        lifetime.TotalSeconds % 60 == 0
            ? (lifetime.TotalMinutes == 1 ? "1 minute" : $"{lifetime.TotalMinutes:0} minutes")
            : $"{lifetime.TotalSeconds:0} seconds";

    private static string Enc(string value) => WebUtility.HtmlEncode(value);
}

/// <summary>
/// Sends the module's emails through SMTP (MailKit) behind <see cref="IIdentityEmailSender"/>. A delivery failure is reported as an
/// <see cref="ExternalIntegrationException"/> (HTTP 503) so a code that was never sent is not reported as sent. The Notifications
/// module is expected to take over delivery (outbox) later by registering its own <see cref="IIdentityEmailSender"/>.
/// </summary>
public sealed class SmtpIdentityEmailSender(SmtpEmailOptions options) : IIdentityEmailSender
{
    public Task SendOtpAsync(string email, OtpPurpose purpose, string code, TimeSpan lifetime, CancellationToken ct) =>
        SendAsync(email, IdentityEmailContent.Otp(purpose, code, lifetime), ct);

    public Task SendGeneratedPasswordAsync(string email, string password, CancellationToken ct) =>
        SendAsync(email, IdentityEmailContent.GeneratedPassword(password), ct);

    private async Task SendAsync(string to, EmailContent content, CancellationToken ct)
    {
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(options.FromName, options.FromAddress));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = content.Subject;
            message.Body = new BodyBuilder { TextBody = content.Text, HtmlBody = content.Html }.ToMessageBody();

            using var client = new SmtpClient { Timeout = options.TimeoutSeconds * 1000 };
            await client.ConnectAsync(options.Host, options.Port, options.Security switch
            {
                SmtpSecurity.SslOnConnect => SecureSocketOptions.SslOnConnect,
                SmtpSecurity.None => SecureSocketOptions.None,
                _ => SecureSocketOptions.StartTls
            }, ct);
            if (!string.IsNullOrWhiteSpace(options.UserName)) await client.AuthenticateAsync(options.UserName, options.Password, ct);
            await client.SendAsync(new SendRequest(message), ct);
            await client.DisconnectAsync(true, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            // The message is generic on purpose; the cause stays on InnerException. Neither contains the code or the password.
            throw new ExternalIntegrationException("Email", "The email could not be sent. Try again later.", ex);
        }
    }
}
