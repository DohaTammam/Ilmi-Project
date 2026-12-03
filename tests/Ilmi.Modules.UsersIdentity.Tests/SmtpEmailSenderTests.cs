using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using Ilmi.Modules.UsersIdentity.Application;
using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.Modules.UsersIdentity.Infrastructure;
using Ilmi.Modules.UsersIdentity.Infrastructure.ExternalServices;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace Ilmi.Modules.UsersIdentity.Tests;

/// <summary>
/// Stands in for an SMTP server: every network operation of MailKit's client is overridden, so nothing ever leaves the process.
/// It records what the sender asked for and can fail at any step.
/// </summary>
public sealed class FakeSmtpClient : SmtpClient
{
    public string? Host { get; private set; }
    public int Port { get; private set; }
    public SecureSocketOptions? Socket { get; private set; }
    public NetworkCredential? Credential { get; private set; }
    public List<MimeMessage> Sent { get; } = [];
    public bool Quit { get; private set; }
    public Exception? FailOnConnect { get; set; }
    public Exception? FailOnAuthenticate { get; set; }
    public Exception? FailOnSend { get; set; }

    public override Task ConnectAsync(string host, int port = 0, SecureSocketOptions options = SecureSocketOptions.Auto, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (FailOnConnect is not null) throw FailOnConnect;
        (Host, Port, Socket) = (host, port, options);
        return Task.CompletedTask;
    }

    public override Task AuthenticateAsync(Encoding encoding, ICredentials credentials, CancellationToken cancellationToken = default)
    {
        if (FailOnAuthenticate is not null) throw FailOnAuthenticate;
        Credential = credentials.GetCredential(new Uri("smtp://" + Host), "PLAIN");
        return Task.CompletedTask;
    }

    public override Task<string> SendAsync(MimeMessage message, CancellationToken cancellationToken = default, ITransferProgress? progress = null)
    {
        if (FailOnSend is not null) throw FailOnSend;
        // Keep what the server would receive (the wire form), since the sender disposes its message afterwards.
        using var wire = new MemoryStream();
        message.WriteTo(wire, cancellationToken);
        wire.Position = 0;
        Sent.Add(MimeMessage.Load(wire, cancellationToken));
        return Task.FromResult("250 OK");
    }

    public override Task DisconnectAsync(bool quit, CancellationToken cancellationToken = default)
    {
        Quit = quit;
        return Task.CompletedTask;
    }
}

/// <summary>Collects log lines written by the sender so a test can prove no secret reaches the log.</summary>
public sealed class ListLogger : ILogger
{
    public List<string> Lines { get; } = [];
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        Lines.Add($"[{logLevel}] {formatter(state, exception)} {exception}");
}

public class SmtpEmailSenderTests
{
    // Test-only values: no real server, account or password.
    private const string User = "smtp-user@ilmi.example";
    private const string Pass = "test-only-password-0123";

    private static SmtpEmailOptions Options() => new()
    {
        Host = "smtp.ilmi.example", Port = 587, Security = "StartTls", Username = User, Password = Pass, FromAddress = "no-reply@ilmi.example", FromName = "Ilmi"
    };

    private static SmtpIdentityEmailSender Sender(FakeSmtpClient client, SmtpEmailOptions? options = null, ILogger? logger = null) =>
        new(options ?? Options(), () => client, logger);

    private static string Body(MimeMessage message, string subtype) =>
        message.BodyParts.OfType<TextPart>().Single(p => p.ContentType.MediaSubtype.Equals(subtype, StringComparison.OrdinalIgnoreCase)).Text;

    [Fact]
    public async Task An_otp_email_is_sent_through_the_configured_server_to_exactly_the_recipient_it_was_given()
    {
        var client = new FakeSmtpClient();
        await Sender(client).SendOtpAsync("sara@example.com", OtpPurpose.Login, "4821", TimeSpan.FromSeconds(180), default);

        Assert.Equal(("smtp.ilmi.example", 587, SecureSocketOptions.StartTls), (client.Host, client.Port, client.Socket));
        Assert.Equal(User, client.Credential!.UserName);
        Assert.Equal(Pass, client.Credential.Password);
        Assert.True(client.Quit);

        var message = Assert.Single(client.Sent);
        var to = Assert.Single(message.To.Mailboxes);
        Assert.Equal("sara@example.com", to.Address);                               // the real recipient, untouched
        Assert.Empty(message.Cc);
        Assert.Empty(message.Bcc);
        Assert.Equal("no-reply@ilmi.example", Assert.Single(message.From.Mailboxes).Address);
        Assert.Equal("Ilmi", message.From.Mailboxes.Single().Name);
        Assert.Contains("4821", Body(message, "plain"));
        Assert.Contains("4821", Body(message, "html"));
        Assert.Contains("3 minutes", Body(message, "plain"));
        Assert.DoesNotContain("4821", message.Subject);
    }

    [Fact]
    public async Task Each_email_goes_to_its_own_recipient_and_nothing_overrides_it()
    {
        var clients = new List<FakeSmtpClient>();
        var sender = new SmtpIdentityEmailSender(Options(), () => { var c = new FakeSmtpClient(); clients.Add(c); return c; });

        await sender.SendOtpAsync("a@example.com", OtpPurpose.Registration, "1111", TimeSpan.FromSeconds(180), default);
        await sender.SendOtpAsync("b@example.com", OtpPurpose.PasswordReset, "2222", TimeSpan.FromSeconds(180), default);
        await sender.SendOtpAsync("c@example.com", OtpPurpose.EmailChange, "3333", TimeSpan.FromSeconds(180), default);
        await sender.SendGeneratedPasswordAsync("d@example.com", "Pw-123!", default);

        var recipients = clients.SelectMany(c => c.Sent).Select(m => Assert.Single(m.To.Mailboxes).Address);
        Assert.Equal(["a@example.com", "b@example.com", "c@example.com", "d@example.com"], recipients);
    }

    [Theory]
    [InlineData("SslOnConnect", 465, SecureSocketOptions.SslOnConnect)]
    [InlineData("starttls", 2525, SecureSocketOptions.StartTls)]
    public async Task The_security_mode_and_port_come_from_configuration(string security, int port, SecureSocketOptions expected)
    {
        var client = new FakeSmtpClient();
        var options = Options();
        options.Security = security;
        options.Port = port;
        await Sender(client, options).SendGeneratedPasswordAsync("a@example.com", "Pw-123!", default);
        Assert.Equal((port, expected), (client.Port, client.Socket));
    }

    [Fact]
    public async Task A_server_without_authentication_is_not_sent_credentials()
    {
        var client = new FakeSmtpClient();
        var options = Options();
        (options.Username, options.Password, options.Security, options.Port) = (null, null, "None", 25);
        await Sender(client, options).SendOtpAsync("a@example.com", OtpPurpose.Login, "1234", TimeSpan.FromSeconds(180), default);
        Assert.Null(client.Credential);
        Assert.Single(client.Sent);
    }

    public static TheoryData<string, Exception> Failures => new()
    {
        { "connect", new SocketException((int)SocketError.ConnectionRefused) },
        { "connect", new SslHandshakeException("handshake failed") },
        { "connect", new TimeoutException() },
        { "authenticate", new AuthenticationException($"535 5.7.8 Authentication failed for {User}") },
        { "send", new SmtpCommandException(SmtpErrorCode.RecipientNotAccepted, SmtpStatusCode.MailboxUnavailable, new MailboxAddress("", "private.person@example.com"), "550 <private.person@example.com>: Recipient address rejected") },
        { "send", new SmtpCommandException(SmtpErrorCode.SenderNotAccepted, SmtpStatusCode.MailboxNameNotAllowed, new MailboxAddress("", "no-reply@ilmi.example"), "553 sender not allowed") },
        { "send", new SmtpProtocolException("unexpected reply") },
        { "send", new IOException("connection reset") },
    };

    [Theory]
    [MemberData(nameof(Failures))]
    public async Task An_smtp_failure_is_an_integration_failure_that_never_exposes_the_code_the_credentials_or_the_recipient(string step, Exception failure)
    {
        var client = new FakeSmtpClient();
        if (step == "connect") client.FailOnConnect = failure;
        if (step == "authenticate") client.FailOnAuthenticate = failure;
        if (step == "send") client.FailOnSend = failure;
        var log = new ListLogger();

        var ex = await Assert.ThrowsAsync<ExternalIntegrationException>(() =>
            Sender(client, logger: log).SendOtpAsync("private.person@example.com", OtpPurpose.Registration, "7342", TimeSpan.FromSeconds(180), default));

        Assert.Equal("Email", ex.Integration);
        Assert.Equal("The email could not be sent. Try again later.", ex.Message);
        var warning = Assert.Single(log.Lines);
        Assert.Contains(failure.GetType().Name, warning);                               // the cause is still diagnosable from the log
        foreach (var secret in new[] { "7342", Pass, User, "private.person@example.com", "Verification code" })
        {
            Assert.DoesNotContain(secret, ex.ToString());
            Assert.DoesNotContain(secret, warning);
        }
    }

    [Fact]
    public async Task A_rejection_logs_the_smtp_status_code_for_diagnosis()
    {
        var client = new FakeSmtpClient
        {
            FailOnSend = new SmtpCommandException(SmtpErrorCode.MessageNotAccepted, SmtpStatusCode.TransactionFailed, "554 rejected")
        };
        var log = new ListLogger();
        await Assert.ThrowsAsync<ExternalIntegrationException>(() =>
            Sender(client, logger: log).SendGeneratedPasswordAsync("a@example.com", "Pw-123!", default));
        Assert.Contains("554", Assert.Single(log.Lines));
        Assert.Contains("MessageNotAccepted", log.Lines[0]);
    }

    [Fact]
    public async Task A_successful_send_writes_nothing_to_the_log()
    {
        var log = new ListLogger();
        await Sender(new FakeSmtpClient(), logger: log).SendOtpAsync("a@example.com", OtpPurpose.Login, "1234", TimeSpan.FromSeconds(180), default);
        Assert.Empty(log.Lines);
    }

    [Fact]
    public async Task A_cancelled_request_is_not_disguised_as_an_integration_failure()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Sender(new FakeSmtpClient()).SendOtpAsync("a@example.com", OtpPurpose.Login, "1234", TimeSpan.FromSeconds(180), cts.Token));
    }
}

public class SmtpEmailConfigurationTests
{
    private static readonly IdentityCryptoOptions Crypto = new()
    {
        OtpHmacKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
        PayloadEncryptionKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
    };

    private static SmtpEmailOptions Valid() => new()
    {
        Host = "smtp.ilmi.example", Port = 587, Security = "StartTls", Username = "user", Password = "test-only-password", FromAddress = "no-reply@ilmi.example"
    };

    private static IIdentityEmailSender Resolve(SmtpEmailOptions? smtp, Action<IServiceCollection>? before = null)
    {
        var services = new ServiceCollection();
        before?.Invoke(services);
        services.AddUsersIdentityInfrastructure("Server=x", Crypto, new IdentitySecurityOptions(), smtp);
        return services.BuildServiceProvider().GetRequiredService<IIdentityEmailSender>();
    }

    private static string StartupError(Action<SmtpEmailOptions> change)
    {
        var options = Valid();
        change(options);
        return Assert.Throws<InvalidOperationException>(() => Resolve(options)).Message;
    }

    [Fact]
    public void Without_a_host_the_module_keeps_the_placeholder_that_refuses_to_send()
    {
        Assert.IsType<UnconfiguredEmailSender>(Resolve(null));
        Assert.IsType<UnconfiguredEmailSender>(Resolve(new SmtpEmailOptions()));                 // the appsettings.json default (empty Host)
        Assert.IsType<UnconfiguredEmailSender>(Resolve(new SmtpEmailOptions { Host = "  ", Username = "u" }));
    }

    [Fact]
    public void With_a_valid_configuration_the_smtp_sender_is_registered()
    {
        Assert.IsType<SmtpIdentityEmailSender>(Resolve(Valid()));
        var noAuth = Valid();
        (noAuth.Username, noAuth.Password, noAuth.Security) = (null, null, "None");
        Assert.IsType<SmtpIdentityEmailSender>(Resolve(noAuth));
    }

    [Fact]
    public void A_sender_registered_by_the_host_first_still_wins()
    {
        var own = new RecordingEmailSender();
        Assert.Same(own, Resolve(Valid(), s => s.AddSingleton<IIdentityEmailSender>(own)));
    }

    [Theory]
    [InlineData(null, "FromAddress")]
    [InlineData("", "FromAddress")]
    [InlineData("not-an-address", "FromAddress")]
    [InlineData("a b@example.com", "FromAddress")]
    [InlineData("a@example.com, b@example.com", "FromAddress")]
    public void An_unusable_sender_address_stops_the_host_at_startup(string? from, string expected) =>
        Assert.Contains(expected, StartupError(o => o.FromAddress = from));

    [Fact]
    public void Each_invalid_setting_is_named_in_the_startup_error()
    {
        Assert.Contains("Port", StartupError(o => o.Port = 0));
        Assert.Contains("Port", StartupError(o => o.Port = 70000));
        Assert.Contains("Security", StartupError(o => o.Security = "Tls"));
        Assert.Contains("Host", StartupError(o => o.Host = "smtp://smtp.ilmi.example"));
        Assert.Contains("Host", StartupError(o => o.Host = "smtp ilmi example"));
        Assert.Contains("TimeoutSeconds", StartupError(o => o.TimeoutSeconds = 0));
        Assert.Contains("Username and Password must be set together", StartupError(o => o.Password = null));
        Assert.Contains("Username and Password must be set together", StartupError(o => o.Username = ""));
        Assert.Contains("unencrypted", StartupError(o => o.Security = "None"));
    }

    [Fact]
    public void A_value_pasted_with_its_placeholder_is_named_as_such_and_never_echoed()
    {
        var message = StartupError(o =>
        {
            o.Host = "<smtp host>";
            o.Username = "<smtp username>";
            o.Password = "<smtp password>";
            o.FromAddress = "<my sender>";
        });
        Assert.Contains("Host still contains placeholder", message);
        Assert.Contains("Username still contains placeholder", message);
        Assert.Contains("Password still contains placeholder", message);
        Assert.Contains("FromAddress still contains placeholder", message);
        foreach (var value in new[] { "smtp host", "smtp username", "smtp password", "my sender" }) Assert.DoesNotContain(value, message);
    }

    [Fact]
    public void The_startup_error_never_contains_the_credentials()
    {
        var options = Valid();
        (options.Username, options.Password, options.FromAddress, options.Security) = ("SECRET-USER", "SECRET-PASSWORD", "bad", "None");
        var ex = Assert.Throws<InvalidOperationException>(() => Resolve(options));
        Assert.DoesNotContain("SECRET", ex.ToString());
    }

    [Fact]
    public void The_host_binds_the_settings_from_configuration()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["UsersIdentity:Email:Smtp:Host"] = "smtp.ilmi.example",
            ["UsersIdentity:Email:Smtp:Port"] = "465",
            ["UsersIdentity:Email:Smtp:Security"] = "SslOnConnect",
            ["UsersIdentity:Email:Smtp:Username"] = "user",
            ["UsersIdentity:Email:Smtp:Password"] = "test-only-password",
            ["UsersIdentity:Email:Smtp:FromAddress"] = "no-reply@ilmi.example",
        }).Build();
        var options = config.GetSection("UsersIdentity:Email:Smtp").Get<SmtpEmailOptions>()!;
        Assert.Equal(("smtp.ilmi.example", 465, "SslOnConnect", "Ilmi", 30), (options.Host, options.Port, options.Security, options.FromName, options.TimeoutSeconds));
        Assert.IsType<SmtpIdentityEmailSender>(Resolve(options));
    }
}
