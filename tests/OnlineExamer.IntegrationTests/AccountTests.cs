using System.Net;
using OnlineExamer.Application.Users;
using OnlineExamer.Application.Users.Models;
using OnlineExamer.Tests;

namespace OnlineExamer.IntegrationTests;

public class AccountTests(ExamerApp app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_new_student_is_signed_in_and_can_sign_out()
    {
        using var client = Browser.Open(app);
        var registered = await RegisterAsync(client, $"n{Guid.NewGuid():N}"[..20]);
        Assert.Equal(HttpStatusCode.Redirect, registered.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/SolvedExams", Cancellation)).StatusCode);

        var forged = await client.PostAsync("/Authentication/Logout", new FormUrlEncodedContent([]), Cancellation);
        Assert.Equal(HttpStatusCode.BadRequest, forged.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/SolvedExams", Cancellation)).StatusCode);

        await Browser.SubmitAsync(client, "/", "", [], target: "/Authentication/Logout");
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/SolvedExams", Cancellation)).StatusCode);
    }

    [Fact]
    public async Task A_taken_name_is_refused_in_bulgarian()
    {
        var existing = await app.CreateUserAsync();
        using var client = Browser.Open(app);
        var response = await RegisterAsync(client, existing.Name);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("заето", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(Cancellation)));
    }

    [Theory]
    [InlineData("?ReturnUrl=%2FSolvedExams", "/SolvedExams")]
    [InlineData("?ReturnUrl=https%3A%2F%2Fevil.example", "/")]
    [InlineData("?ReturnUrl=%2F%2Fevil.example", "/")]
    public async Task Sign_in_returns_only_to_this_site(string query, string expected)
    {
        var user = await app.CreateUserAsync();
        using var client = Browser.Open(app);
        var response = await Browser.SignInAsync(client, user.Name, ExamerApp.Password, query);
        var location = new Uri(client.BaseAddress!, response.Headers.Location!);
        Assert.Equal((client.BaseAddress!.Host, expected), (location.Host, location.AbsolutePath));
    }

    [Fact]
    public async Task Five_wrong_passwords_lock_the_account()
    {
        var user = await app.CreateUserAsync();
        using var client = Browser.Open(app);
        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await Browser.SignInAsync(client, user.Name, "wrong password")).StatusCode);
        }

        var response = await Browser.SignInAsync(client, user.Name, ExamerApp.Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Твърде много", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(Cancellation)));
    }

    [Fact]
    public async Task Too_many_form_posts_are_refused()
    {
        await using var limited = app.WithWebHostBuilder(builder => builder.UseSetting("RateLimiting:FormPostsPerMinute", "2"));
        limited.UseKestrel(0);
        limited.StartServer();
        using var client = Browser.Open(limited);
        var statuses = new List<HttpStatusCode>();
        var last = "";
        for (var i = 0; i < 3; i++)
        {
            var response = await Browser.SignInAsync(client, "nobody", "wrong password");
            statuses.Add(response.StatusCode);
            last = await response.Content.ReadAsStringAsync(Cancellation);
        }

        Assert.StartsWith("Твърде много опити", last);

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests], statuses);
    }

    [Fact]
    public async Task Admins_manage_others_but_not_themselves()
    {
        var admin = await app.CreateUserAsync(isAdmin: true);
        var student = await app.CreateUserAsync();

        Assert.False((await app.AsAsync<IUserAdminService, Application.Common.Result>(admin, service => service.DeleteAsync(admin.Id))).Succeeded);
        Assert.False((await app.AsAsync<IUserAdminService, Application.Common.Result>(admin, service => service.SetAdminAsync(admin.Id, false))).Succeeded);

        Assert.True((await app.AsAsync<IUserAdminService, Application.Common.Result>(admin, service => service.SetAdminAsync(student.Id, true))).Succeeded);
        var found = await app.AsAsync<IUserAdminService, Application.Common.PagedList<UserSummary>>(
            admin, service => service.ListAsync(student.Name.ToUpperInvariant(), admins: true, 1, Cancellation));
        Assert.Equal(student.Id, Assert.Single(found.Items).Id);

        Assert.True((await app.AsAsync<IUserAdminService, Application.Common.Result>(admin, service => service.DeleteAsync(student.Id))).Succeeded);
        Assert.Null(await app.AsAsync<IUserAdminService, UserSummary?>(admin, service => service.FindAsync(student.Id, Cancellation)));
    }

    [Fact]
    public async Task Two_admins_removing_each_other_at_once_leave_one()
    {
        var first = await app.CreateUserAsync(isAdmin: true);
        var second = await app.CreateUserAsync(isAdmin: true);

        var outcomes = await Task.WhenAll(TryDemoteAsync(first, second), TryDemoteAsync(second, first));

        Assert.Single(outcomes, succeeded => succeeded);

        async Task<bool> TryDemoteAsync(TestUser admin, TestUser other)
        {
            try
            {
                return (await app.AsAsync<IUserAdminService, Application.Common.Result>(
                    admin, service => service.SetAdminAsync(other.Id, false))).Succeeded;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }
    }

    private static Task<HttpResponseMessage> RegisterAsync(HttpClient client, string name) =>
        Browser.SubmitAsync(client, "/Authentication/Register", "register", new()
        {
            ["Input.Email"] = $"{Guid.NewGuid():N}@example.com",
            ["Input.Username"] = name,
            ["Input.Password"] = ExamerApp.Password,
            ["Input.ConfirmPassword"] = ExamerApp.Password,
        });
}
