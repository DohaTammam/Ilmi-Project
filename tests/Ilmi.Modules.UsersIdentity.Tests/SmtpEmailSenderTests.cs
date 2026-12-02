using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using Ilmi.Modules.UsersIdentity.Application;
using Ilmi.Modules.UsersIdentity.Application.Abstractions;
using Ilmi.Modules.UsersIdentity.Domain.Enums;
using Ilmi.Modules.UsersIdentity.Infrastructure;
using Ilmi.Modules.UsersIdentity.Infrastructure.ExternalServices;
using Microsoft.Extensions.DependencyInjection;
using MimeKit;

namespace Ilmi.Modules.UsersIdentity.Tests;

/// <summary>A minimal SMTP server on a loopback port, so the real MailKit client runs end to end without any external account.</summary>
public sealed class FakeSmtpServer : IAsyncDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stop = new();
    private readonly Task _loop;
    private readonly List<byte[]> _messages = [];

    /// <summary>When set, the server answers RCPT TO with this reply (for example "550 mailbox unavailable").</summary>
    public string? RejectRecipientWith { get; set; }
    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;
    public IReadOnlyList<MimeMessage> Messages { get { lock (_messages) return _messages.Select(b => MimeMessage.Load(new MemoryStream(b))).ToList(); } }

    public FakeSmtpServer()
    {
        _listener.Start();
        _loop = Task.Run(async () =>
        {
            while (!_stop.IsCancellationRequested)
            {
                TcpClient client;
                try { client = await _listener.AcceptTcpClientAsync(_stop.Token); } catch { return; }
                _ = Task.Run(() => Serve(client));
            }
        });
    }

    private async Task Serve(TcpClient client)
    {
        using var _ = client;
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII);
        async Task Say(string line) => await stream.WriteAsync(Encoding.ASCII.GetBytes(line + "\r\n"));
        try
        {
            await Say("220 fake.local ready");
            while (await reader.ReadLineAsync() is { } line)
            {
                var command = line.Split(' ')[0].ToUpperInvariant();
                switch (command)
                {
                    case "EHLO": await Say("250-fake.local"); await Say("250 8BITMIME"); break;
                    case "RCPT": await Say(RejectRecipientWith ?? "250 OK"); break;
                    case "DATA":
                        await Say("354 end with <CRLF>.<CRLF>");
                        var data = new StringBuilder();
                        while (await reader.ReadLineAsync() is { } l && l != ".") data.Append(l.StartsWith("..") ? l[1..] : l).Append("\r\n");
                        lock (_messages) _messages.Add(Encoding.UTF8.GetBytes(data.ToString()));
                        await Say("250 queued");
                        break;
                    case "QUIT": await Say("221 bye"); return;
                    default: await Say("250 OK"); break;
                }
            }
        }
        catch (IOException) { }
    }

    public async ValueTask DisposeAsync()
    {
        _stop.Cancel();
        _listener.Stop();
        await _loop;
    }
}

public class SmtpEmailSenderTests
{
    private static SmtpEmailOptions Options(FakeSmtpServer server) => new()
    {
        Host = "127.0.0.1", Port = server.Port, Security = SmtpSecurity.None, FromAddress = "no-reply@ilmi.example", FromName = "Ilmi"
    };

    [Fact]
    public async Task An_otp_email_reaches_the_recipient_with_the_code_and_the_lifetime()
    {
        await using var server = new FakeSmtpServer();
        var sender = new SmtpIdentityEmailSender(Options(server));

        await sender.SendOtpAsync("sara@example.com", OtpPurpose.Login, "4821", TimeSpan.FromSeconds(180), default);

        var message = Assert.Single(server.Messages);
        Assert.Equal("sara@example.com", message.To.Mailboxes.Single().Address);
        Assert.Equal("no-reply@ilmi.example", message.From.Mailboxes.Single().Address);
        Assert.Equal("Ilmi", message.From.Mailboxes.Single().Name);
        Assert.Contains("4821", message.TextBody);
        Assert.Contains("4821", message.HtmlBody);
        Assert.Contains("3 minutes", message.TextBody);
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

    [Fact]
    public async Task The_generated_password_is_delivered_and_html_encoded_in_the_html_part()
    {
        await using var server = new FakeSmtpServer();
        var sender = new SmtpIdentityEmailSender(Options(server));

        await sender.SendGeneratedPasswordAsync("sara@example.com", "a<b>&c!", default);

        var message = Assert.Single(server.Messages);
        Assert.Contains("a<b>&c!", message.TextBody);
        Assert.Contains("a&lt;b&gt;&amp;c!", message.HtmlBody);
    }

    [Fact]
    public async Task A_rejected_recipient_is_reported_as_an_integration_failure_without_the_code()
    {
        await using var server = new FakeSmtpServer { RejectRecipientWith = "550 mailbox unavailable" };
        var sender = new SmtpIdentityEmailSender(Options(server));

        var ex = await Assert.ThrowsAsync<ExternalIntegrationException>(() =>
            sender.SendOtpAsync("nobody@example.com", OtpPurpose.Registration, "7342", TimeSpan.FromSeconds(180), default));

        Assert.Equal("Email", ex.Integration);
        Assert.NotNull(ex.InnerException);                                        // the cause is kept for diagnosis
        Assert.DoesNotContain("7342", ex.ToString());                             // never the code
        Assert.Empty(server.Messages);
    }

    [Fact]
    public async Task An_unreachable_server_is_reported_as_an_integration_failure()
    {
        int closedPort;
        using (var probe = new TcpListener(IPAddress.Loopback, 0)) { probe.Start(); closedPort = ((IPEndPoint)probe.LocalEndpoint).Port; }
        var sender = new SmtpIdentityEmailSender(new SmtpEmailOptions
        { Host = "127.0.0.1", Port = closedPort, Security = SmtpSecurity.None, FromAddress = "no-reply@ilmi.example", TimeoutSeconds = 5 });

        var ex = await Assert.ThrowsAsync<ExternalIntegrationException>(() =>
            sender.SendOtpAsync("sara@example.com", OtpPurpose.Login, "1111", TimeSpan.FromSeconds(180), default));
        Assert.DoesNotContain("1111", ex.ToString());
    }

    [Fact]
    public async Task A_cancelled_request_is_not_disguised_as_an_integration_failure()
    {
        await using var server = new FakeSmtpServer();
        var sender = new SmtpIdentityEmailSender(Options(server));
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            sender.SendOtpAsync("sara@example.com", OtpPurpose.Login, "1234", TimeSpan.FromSeconds(180), cts.Token));
    }
}

public class SmtpEmailConfigurationTests
{
    private static readonly IdentityCryptoOptions Crypto = new()
    {
        OtpHmacKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
        PayloadEncryptionKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
    };

    private static IIdentityEmailSender Resolve(SmtpEmailOptions? smtp)
    {
        var services = new ServiceCollection();
        services.AddUsersIdentityInfrastructure("Server=x", Crypto, new IdentitySecurityOptions(), smtp);
        return services.BuildServiceProvider().GetRequiredService<IIdentityEmailSender>();
    }

    [Fact]
    public void Without_a_smtp_host_the_module_keeps_the_placeholder_that_refuses_to_send()
    {
        Assert.IsType<UnconfiguredEmailSender>(Resolve(null));
        Assert.IsType<UnconfiguredEmailSender>(Resolve(new SmtpEmailOptions { Host = "" }));   // the appsettings.json default
    }

    [Fact]
    public void With_a_smtp_host_the_smtp_sender_is_registered()
    {
        var sender = Resolve(new SmtpEmailOptions { Host = "smtp.example.com", FromAddress = "no-reply@ilmi.example", UserName = "u", Password = "p" });
        Assert.IsType<SmtpIdentityEmailSender>(sender);
    }

    [Theory]
    [InlineData("", "u", "p", SmtpSecurity.StartTls, 587, "FromAddress")]
    [InlineData("not-an-address", "u", "p", SmtpSecurity.StartTls, 587, "FromAddress")]
    [InlineData("no-reply@ilmi.example", "u", null, SmtpSecurity.StartTls, 587, "UserName and Password")]
    [InlineData("no-reply@ilmi.example", "u", "p", SmtpSecurity.None, 587, "Credentials require")]
    [InlineData("no-reply@ilmi.example", null, null, SmtpSecurity.StartTls, 0, "Port")]
    public void An_unusable_smtp_setting_stops_the_host_at_startup(string from, string? user, string? password, SmtpSecurity security, int port, string expected)
    {
        var smtp = new SmtpEmailOptions { Host = "smtp.example.com", FromAddress = from, UserName = user, Password = password, Security = security, Port = port };
        var ex = Assert.Throws<InvalidOperationException>(() => Resolve(smtp));
        Assert.Contains(expected, ex.Message);
    }

    [Fact]
    public void The_startup_error_never_contains_the_smtp_secret()
    {
        var smtp = new SmtpEmailOptions { Host = "smtp.example.com", FromAddress = "bad", UserName = "user-xyz", Password = "s3cr3t-value" };
        var ex = Assert.Throws<InvalidOperationException>(() => Resolve(smtp));
        Assert.DoesNotContain("s3cr3t-value", ex.ToString());
    }
}
