using System.Net;
using OnlineExamer.Tests;

namespace OnlineExamer.IntegrationTests;

public class PasswordTests(ExamerApp app)
{
    private const string NewPassword = "battery staple";

    [Fact]
    public async Task A_forgotten_password_is_replaced_once_through_the_email()
    {
        var user = await app.CreateUserAsync();
        using var client = Browser.Open(app);
        Assert.Contains("Ако има профил", await AskForLinkAsync(client, user.Email));
        var link = app.Emails.LastLinkTo(user.Email);

        Assert.Contains("Паролата е сменена", await ResetAsync(client, link, NewPassword));
        Assert.Contains("невалидна", await ResetAsync(client, link, "another password"));

        Assert.Equal(HttpStatusCode.OK, (await Browser.SignInAsync(client, user.Name, ExamerApp.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await Browser.SignInAsync(client, user.Name, NewPassword)).StatusCode);
    }

    [Fact]
    public async Task An_unknown_address_gets_the_same_answer_and_no_email()
    {
        using var client = Browser.Open(app);
        Assert.Contains("Ако има профил", await AskForLinkAsync(client, "stranger@example.com"));
        Assert.DoesNotContain(app.Emails.Messages, message => message.To == "stranger@example.com");
    }

    [Fact]
    public async Task A_link_of_one_student_does_not_change_the_password_of_another()
    {
        var student = await app.CreateUserAsync();
        var other = await app.CreateUserAsync();
        using var client = Browser.Open(app);
        await AskForLinkAsync(client, student.Email);

        var link = app.Emails.LastLinkTo(student.Email).Replace(student.Id, other.Id, StringComparison.Ordinal);
        Assert.Contains("невалидна", await ResetAsync(client, link, NewPassword));
    }

    [Fact]
    public async Task Changing_the_password_needs_the_current_one_and_keeps_this_session()
    {
        var user = await app.CreateUserAsync();
        using var client = await Browser.SignInAsync(app, user);

        Assert.Contains("Грешна текуща парола", await ChangeAsync(client, "wrong password"));
        Assert.Contains("Паролата е сменена", await ChangeAsync(client, ExamerApp.Password));

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Account", TestContext.Current.CancellationToken)).StatusCode);
        using var later = Browser.Open(app);
        Assert.Equal(HttpStatusCode.Redirect, (await Browser.SignInAsync(later, user.Name, NewPassword)).StatusCode);
    }

    private static async Task<string> AskForLinkAsync(HttpClient client, string email) =>
        await Browser.TextAsync(await Browser.SubmitAsync(
            client, "/Authentication/ForgotPassword", "email", new() { ["Input.Email"] = email }));

    private static async Task<string> ResetAsync(HttpClient client, string link, string password) =>
        await Browser.TextAsync(await Browser.SubmitAsync(client, link, "reset-password", new()
        {
            ["Input.NewPassword"] = password,
            ["Input.ConfirmPassword"] = password,
        }));

    private static async Task<string> ChangeAsync(HttpClient client, string current) =>
        await Browser.TextAsync(await Browser.SubmitAsync(client, "/Account", "change-password", new()
        {
            ["Input.CurrentPassword"] = current,
            ["Input.NewPassword"] = NewPassword,
            ["Input.ConfirmPassword"] = NewPassword,
        }));
}
