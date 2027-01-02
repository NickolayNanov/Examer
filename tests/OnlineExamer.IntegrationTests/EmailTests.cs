using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MimeKit;
using OnlineExamer.Application.Email.Models;
using OnlineExamer.Infrastructure.Email;

namespace OnlineExamer.IntegrationTests;

public class EmailTests
{
    private static readonly EmailMessage Message = new("student@example.com", "Тема", "<b>здравей</b>")
    {
        ReplyTo = "ani@example.com",
        Link = new EmailLink("Потвърди", "https://example.com/?a=1&b=2"),
    };

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Mail_comes_from_our_address_and_escapes_html()
    {
        using var server = new SmtpStandIn(refuses: false);
        server.Start();
        var received = server.ReceiveAsync(Cancellation);

        Assert.True((await Sender(server.Port, useTls: false).SendAsync(Message, Cancellation)).Succeeded);

        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(await received));
        using var email = await MimeMessage.LoadAsync(stream, Cancellation);
        Assert.Equal("owner@example.com", Assert.Single(email.From.Mailboxes).Address);
        Assert.Equal("student@example.com", Assert.Single(email.To.Mailboxes).Address);
        Assert.Equal("ani@example.com", Assert.Single(email.ReplyTo.Mailboxes).Address);
        Assert.Equal("Тема", email.Subject);
        Assert.Contains("https://example.com/?a=1&b=2", email.TextBody);
        Assert.Contains("&lt;b&gt;здравей", email.HtmlBody);
        Assert.Contains("href=\"https://example.com/?a=1&amp;b=2\"", email.HtmlBody);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)] // The server has no encryption, so the password and the email must not be sent.
    public async Task The_visitor_is_told_when_an_email_was_not_sent(bool refuses, bool useTls)
    {
        using var server = new SmtpStandIn(refuses);
        server.Start();
        var received = server.ReceiveAsync(Cancellation);

        Assert.False((await Sender(server.Port, useTls).SendAsync(Message, Cancellation)).Succeeded);
        Assert.Empty(await received);
    }

    private static SmtpEmailSender Sender(int port, bool useTls) => new(
        Options.Create(new EmailOptions { Host = "127.0.0.1", Port = port, SenderAddress = "owner@example.com", UseTls = useTls }),
        NullLogger<SmtpEmailSender>.Instance);
}
