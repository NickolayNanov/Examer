using System.Net;
using OnlineExamer.Tests;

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
}
