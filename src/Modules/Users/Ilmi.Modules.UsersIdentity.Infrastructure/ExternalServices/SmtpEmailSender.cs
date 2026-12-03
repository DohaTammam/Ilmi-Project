using System.Net;
using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace Ilmi.Modules.UsersIdentity.Infrastructure.ExternalServices;

/// <summary>
/// SMTP email delivery (<c>UsersIdentity:Email:Smtp</c>). <see cref="Username"/> and <see cref="Password"/> are secrets (user-secrets or
/// the environment variables <c>UsersIdentity__Email__Smtp__Username</c> / <c>__Password</c>), never a committed file. An empty
/// <see cref="Host"/> means "not configured": the module then keeps <c>UnconfiguredEmailSender</c> (HTTP 503).
/// <see cref="FromAddress"/> must be a sender the SMTP server accepts for the account, otherwise the server rejects every message.
/// </summary>
public sealed class SmtpEmailOptions
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    /// <summary><c>StartTls</c> (default, usually port 587), <c>SslOnConnect</c> (usually port 465) or <c>None</c> (local test servers only).</summary>
    public string Security { get; set; } = "StartTls";
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string? FromAddress { get; set; }
    public string FromName { get; set; } = "Ilmi";
    public int TimeoutSeconds { get; set; } = 30;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host);
    internal bool HasCredentials => !string.IsNullOrEmpty(Username);

    internal SecureSocketOptions SocketOptions => Security.Trim().ToLowerInvariant() switch
    {
        "starttls" => SecureSocketOptions.StartTls,
        "sslonconnect" => SecureSocketOptions.SslOnConnect,
        "none" => SecureSocketOptions.None,
        _ => throw new InvalidOperationException("Invalid email configuration (UsersIdentity:Email:Smtp). Security must be StartTls, SslOnConnect or None.")
    };

    /// <summary>Fails fast at startup, naming the setting. The error never contains a configured value.</summary>
    internal void Validate()
    {
        var problems = new List<string>();
        static bool Placeholder(string? value) => value is not null && (value.Contains('<') || value.Contains('>'));

        if (Placeholder(Host)) problems.Add("Host still contains placeholder text in <angle brackets>; replace it with the SMTP server name.");
        else if (Host!.Trim().Any(char.IsWhiteSpace) || Host.Contains("://")) problems.Add("Host must be a server name only (no spaces, no scheme such as smtp://).");
        if (Port is < 1 or > 65535) problems.Add("Port must be between 1 and 65535.");

        var security = Security?.Trim().ToLowerInvariant();
        if (security is not ("starttls" or "sslonconnect" or "none")) problems.Add("Security must be StartTls, SslOnConnect or None.");

        if (Placeholder(FromAddress))
            problems.Add("FromAddress still contains placeholder text in <angle brackets>; replace it with the verified sender address.");
        else if (string.IsNullOrWhiteSpace(FromAddress) || !MailboxAddress.TryParse(FromAddress, out var from) || from.Address != FromAddress.Trim()
                 || !FromAddress.Contains('@') || FromAddress.Trim().EndsWith('@'))
            problems.Add("FromAddress is required and must be a single valid email address (the sender verified for this SMTP account).");

        var hasUser = !string.IsNullOrEmpty(Username);
        var hasPassword = !string.IsNullOrEmpty(Password);
        if (hasUser != hasPassword) problems.Add("Username and Password must be set together (both, or neither for a server without authentication).");
        if (Placeholder(Username)) problems.Add("Username still contains placeholder text in <angle brackets>.");
        if (Placeholder(Password)) problems.Add("Password still contains placeholder text in <angle brackets>.");
        if (hasUser && security == "none") problems.Add("Security None would send the Username and Password unencrypted; use StartTls or SslOnConnect.");
        if (TimeoutSeconds is < 1 or > 300) problems.Add("TimeoutSeconds must be between 1 and 300.");

        if (problems.Count > 0)
            throw new InvalidOperationException("Invalid email configuration (UsersIdentity:Email:Smtp). " + string.Join(" ", problems));
    }
}

/// <summary>
/// Sends the module's emails over SMTP (MailKit) behind <see cref="IIdentityEmailSender"/>. Each message goes to exactly the address
/// the calling flow passes in: nothing here chooses, rewrites or overrides a recipient. One connection per message (connect, optional
/// authentication, send, quit). A delivery failure is raised as <see cref="ExternalIntegrationException"/> (HTTP 503) so a code that
/// was never sent is not reported as sent. The code, the password, the email body, the recipient and the SMTP credentials are never
/// logged or put in an exception: the server's own reply text can echo the recipient, so the raw MailKit exception is not attached and
/// only its type and SMTP status code are logged.
/// </summary>
public sealed class SmtpIdentityEmailSender : IIdentityEmailSender
{
    private readonly SmtpEmailOptions _options;
    private readonly Func<ISmtpClient> _clientFactory;
    private readonly ILogger? _logger;

    /// <param name="clientFactory">Creates a new client per message. Production passes <c>() =&gt; new SmtpClient()</c>; tests pass a fake.</param>
    public SmtpIdentityEmailSender(SmtpEmailOptions options, Func<ISmtpClient> clientFactory, ILogger? logger = null)
    {
        _options = options;
        _clientFactory = clientFactory;
        _logger = logger;
    }

    public Task SendOtpAsync(string email, OtpPurpose purpose, string code, TimeSpan lifetime, CancellationToken ct) =>
        SendAsync(email, IdentityEmailContent.Otp(purpose, code, lifetime), ct);

    public Task SendGeneratedPasswordAsync(string email, string password, CancellationToken ct) =>
        SendAsync(email, IdentityEmailContent.GeneratedPassword(password), ct);

    private async Task SendAsync(string to, EmailContent content, CancellationToken ct)
    {
        try
        {
            using var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress!.Trim()));
            message.To.Add(new MailboxAddress(string.Empty, to));              // exactly the address the flow supplied, and only that one
            message.Subject = content.Subject;
            message.Body = new BodyBuilder { TextBody = content.Text, HtmlBody = content.Html }.ToMessageBody();

            using var client = _clientFactory();
            client.Timeout = _options.TimeoutSeconds * 1000;
            await client.ConnectAsync(_options.Host!.Trim(), _options.Port, _options.SocketOptions, ct);
            if (_options.HasCredentials)
                await client.AuthenticateAsync(new NetworkCredential(_options.Username, _options.Password), ct);
            await client.SendAsync(message, ct);
            await client.DisconnectAsync(true, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            var status = ex is SmtpCommandException command ? (int)command.StatusCode : (int?)null;
            var error = ex switch
            {
                SmtpCommandException rejected => rejected.ErrorCode.ToString(),
                SmtpProtocolException => "protocol",
                AuthenticationException => "authentication",
                _ => null
            };
            _logger?.LogWarning("SMTP email delivery failed: {Type}, SMTP status {Status}, {Error}", ex.GetType().Name, status, error);
            // Generic message on purpose, and no inner exception: MailKit and server messages can contain the recipient address.
            throw new ExternalIntegrationException("Email", "The email could not be sent. Try again later.");
        }
    }
}
