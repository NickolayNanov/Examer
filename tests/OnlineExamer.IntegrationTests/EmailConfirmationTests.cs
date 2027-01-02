using System.Net;
using OnlineExamer.Tests;

namespace OnlineExamer.IntegrationTests;

public class EmailConfirmationTests(ExamerApp app)
{
    [Fact]
    public async Task A_new_student_confirms_the_email_before_signing_in()
    {
        var (name, email) = NewStudent();
        using var client = Browser.Open(app);

        var registered = await Browser.RegisterAsync(client, name, email, "?ReturnUrl=%2FSolvedExams");
        Assert.Contains(email, await Browser.TextAsync(registered));
        var early = await Browser.SignInAsync(client, name, ExamerApp.Password);
        Assert.Contains("Първо потвърдете", await Browser.TextAsync(early));

        // Opening the link is not enough, because mail programs do that by themselves.
        var link = app.Emails.LastLinkTo(email);
        await client.GetStringAsync(link, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, (await Browser.SignInAsync(client, name, ExamerApp.Password)).StatusCode);

        var confirmed = await Browser.TextAsync(await Browser.SubmitAsync(client, link, "confirm-email", []));
        Assert.Contains("Е-пощата е потвърдена", confirmed);
        Assert.Contains("ReturnUrl=%2FSolvedExams", confirmed);
        Assert.Equal(HttpStatusCode.Redirect, (await Browser.SignInAsync(client, name, ExamerApp.Password)).StatusCode);
    }

    [Fact]
    public async Task A_link_with_a_wrong_code_confirms_nothing()
    {
        var (name, email) = NewStudent();
        using var client = Browser.Open(app);
        await Browser.RegisterAsync(client, name, email);

        var link = app.Emails.LastLinkTo(email);
        var response = await Browser.SubmitAsync(client, link.Replace("Token=", "Token=x", StringComparison.Ordinal), "confirm-email", []);

        Assert.Contains("невалидна", await Browser.TextAsync(response));
        Assert.Equal(HttpStatusCode.OK, (await Browser.SignInAsync(client, name, ExamerApp.Password)).StatusCode);
    }

    [Fact]
    public async Task Asking_again_at_once_sends_no_second_email_and_says_the_same_for_an_unknown_address()
    {
        var (name, email) = NewStudent();
        using var client = Browser.Open(app);
        await Browser.RegisterAsync(client, name, email);

        foreach (var address in new[] { email, "nobody@example.com" })
        {
            var response = await Browser.SubmitAsync(
                client, "/Authentication/ResendConfirmation", "email", new() { ["Input.Email"] = address });
            Assert.Contains("Ако има непотвърден профил", await Browser.TextAsync(response));
        }

        Assert.Single(app.Emails.Messages, message => message.To == email);
        Assert.DoesNotContain(app.Emails.Messages, message => message.To == "nobody@example.com");
    }

    private static (string Name, string Email) NewStudent()
    {
        var name = $"n{Guid.NewGuid():N}"[..20];
        return (name, $"{name}@example.com");
    }
}
