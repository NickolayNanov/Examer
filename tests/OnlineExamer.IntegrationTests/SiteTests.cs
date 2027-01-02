using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OnlineExamer.Application.Email.Models;
using OnlineExamer.Infrastructure.Email;
using OnlineExamer.Tests;
using SendGrid;

namespace OnlineExamer.IntegrationTests;

public class SiteTests(ExamerApp app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/", HttpStatusCode.OK)]
    [InlineData("/izpiti/geografia/2019", HttpStatusCode.OK)]
    [InlineData("/poveritelnost", HttpStatusCode.OK)]
    [InlineData("/health", HttpStatusCode.OK)]
    [InlineData("/no-such-page", HttpStatusCode.NotFound)]
    [InlineData("/izpiti/no-such-subject", HttpStatusCode.NotFound)]
    [InlineData("/izpiti/geografia/1999", HttpStatusCode.NotFound)]
    public async Task Public_pages_answer_with_security_headers(string address, HttpStatusCode expected)
    {
        using var visitor = Browser.Open(app);
        var response = await visitor.GetAsync(address, Cancellation);
        Assert.Equal(expected, response.StatusCode);
        Assert.Contains("default-src 'self'", string.Join(";", response.Headers.GetValues("Content-Security-Policy")));
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
    }

    [Fact]
    public async Task The_contact_form_hands_over_the_message()
    {
        using var visitor = Browser.Open(app);
        var response = await Browser.SubmitAsync(visitor, "/kontakti", "contact", new()
        {
            ["Input.Name"] = "Ани",
            ["Input.Email"] = "ani@example.com",
            ["Input.Subject"] = "Грешка",
            ["Input.Message"] = "Въпрос 3 е грешен.",
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var email = Assert.Single(app.Emails.Messages, message => message.Subject == "Грешка");
        Assert.Equal("ani@example.com", email.ReplyTo);
        Assert.Contains("Въпрос 3 е грешен.", email.Body);
    }

    [Theory]
    [InlineData(HttpStatusCode.Accepted, true)]
    [InlineData(HttpStatusCode.Unauthorized, false)]
    public async Task Mail_comes_from_our_address_escapes_html_and_is_not_tracked(HttpStatusCode status, bool succeeds)
    {
        var sendGrid = new SendGridStandIn(status);
        var service = new SendGridEmailSender(
            new SendGridClient(new HttpClient(sendGrid), "key"),
            Options.Create(new SendGridOptions { ContactAddress = "owner@example.com" }),
            NullLogger<SendGridEmailSender>.Instance);

        var result = await service.SendAsync(
            new EmailMessage("student@example.com", "Тема", "<b>здравей</b>")
            {
                ReplyTo = "ani@example.com",
                Link = new EmailLink("Потвърди", "https://example.com/?a=1&b=2"),
            },
            Cancellation);

        Assert.Equal(succeeds, result.Succeeded);
        var mail = JsonDocument.Parse(sendGrid.Body).RootElement;
        Assert.Equal("owner@example.com", mail.GetProperty("from").GetProperty("email").GetString());
        Assert.Equal("ani@example.com", mail.GetProperty("reply_to").GetProperty("email").GetString());
        var html = mail.GetProperty("content").EnumerateArray().Single(part => part.GetProperty("type").GetString() == "text/html");
        Assert.Contains("&lt;b&gt;", html.GetProperty("value").GetString());
        Assert.Contains("href=\"https://example.com/?a=1&amp;b=2\"", html.GetProperty("value").GetString());
        Assert.False(mail.GetProperty("tracking_settings").GetProperty("click_tracking").GetProperty("enable").GetBoolean());
    }
}
