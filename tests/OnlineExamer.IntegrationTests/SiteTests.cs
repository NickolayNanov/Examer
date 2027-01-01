using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OnlineExamer.Application.Contact;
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
        Assert.Contains(new ContactMessage("Ани", "ani@example.com", "Грешка", "Въпрос 3 е грешен."), app.Contact.Messages);
    }

    [Theory]
    [InlineData(HttpStatusCode.Accepted, true)]
    [InlineData(HttpStatusCode.Unauthorized, false)]
    public async Task Contact_mail_comes_from_our_address_and_escapes_html(HttpStatusCode status, bool succeeds)
    {
        var sendGrid = new SendGridStandIn(status);
        var service = new SendGridContactService(
            new SendGridClient(new HttpClient(sendGrid), "key"),
            Options.Create(new SendGridOptions { ContactAddress = "owner@example.com" }),
            NullLogger<SendGridContactService>.Instance);

        var result = await service.SendAsync(new ContactMessage("Ани", "ani@example.com", "Тема", "<b>здравей</b>"), Cancellation);

        Assert.Equal(succeeds, result.Succeeded);
        var mail = JsonDocument.Parse(sendGrid.Body).RootElement;
        Assert.Equal("owner@example.com", mail.GetProperty("from").GetProperty("email").GetString());
        Assert.Equal("ani@example.com", mail.GetProperty("reply_to").GetProperty("email").GetString());
        var html = mail.GetProperty("content").EnumerateArray().Single(part => part.GetProperty("type").GetString() == "text/html");
        Assert.Contains("&lt;b&gt;", html.GetProperty("value").GetString());
    }

    private sealed class SendGridStandIn(HttpStatusCode status) : HttpMessageHandler
    {
        public string Body { get; private set; } = "";

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Body = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent("") };
        }
    }
}
