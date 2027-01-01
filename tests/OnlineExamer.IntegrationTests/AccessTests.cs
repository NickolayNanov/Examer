using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using OnlineExamer.Application.Admin;
using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Common;
using OnlineExamer.Application.Exams;
using OnlineExamer.Application.Subjects;
using OnlineExamer.Application.Users;
using OnlineExamer.Tests;

namespace OnlineExamer.IntegrationTests;

/// <summary>The addresses come from the running app, so a new admin page is checked without changing the tests.</summary>
public partial class AccessTests(ExamerApp app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private List<string> AdminAddresses => [.. app.Services.GetRequiredService<EndpointDataSource>().Endpoints
        .OfType<RouteEndpoint>()
        .Select(endpoint => "/" + endpoint.RoutePattern.RawText!.TrimStart('/'))
        .Where(route => route.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase))
        .Select(route => Parameter().Replace(route, "1"))
        .Distinct()];

    [Fact]
    public async Task Visitors_are_sent_to_sign_in_from_every_admin_address()
    {
        using var visitor = Browser.Open(app);
        await AssertRefusedAsync(visitor, "/Authentication/Login");
    }

    [Fact]
    public async Task Students_are_refused_at_every_admin_address()
    {
        using var student = await Browser.SignInAsync(app, await app.CreateUserAsync());
        await AssertRefusedAsync(student, "/Authentication/AccessDenied");
    }

    [Fact]
    public async Task Admins_can_open_the_admin_pages()
    {
        using var admin = await Browser.SignInAsync(app, await app.CreateUserAsync(isAdmin: true));
        foreach (var address in AdminAddresses.Where(address => !address.Contains("/1", StringComparison.Ordinal)))
        {
            Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(address, Cancellation)).StatusCode);
        }
    }

    [Theory]
    [InlineData("/AllExams")]
    [InlineData("/AllExams/geography")]
    [InlineData("/AllExams/geography/2019")]
    [InlineData("/SolvedExams")]
    [InlineData("/SolvedExams/1")]
    [InlineData("/ExamResults/1")]
    public async Task Visitors_must_sign_in_to_solve_exams(string address)
    {
        using var visitor = Browser.Open(app);
        var response = await visitor.GetAsync(address, Cancellation);
        Assert.StartsWith("/Authentication/Login", response.Headers.Location?.PathAndQuery);
    }

    [Fact]
    public async Task Admin_services_refuse_students_even_without_a_page()
    {
        var student = await app.CreateUserAsync();
        foreach (var user in new[] { student, null })
        {
            await AssertForbiddenAsync<IDashboardService>(user, service => service.GetAsync(Cancellation));
            await AssertForbiddenAsync<ISubjectService>(user, service => service.CreateAsync("Химия", Cancellation));
            await AssertForbiddenAsync<IExamAdminService>(user, service => service.ListAsync(Cancellation));
            await AssertForbiddenAsync<IExamAdminService>(user, service => service.DeleteAsync(1, Cancellation));
            await AssertForbiddenAsync<IExamAdminService>(user, service => service.CreateAsync(new ExamDraft(1, 2020, []), Cancellation));
            await AssertForbiddenAsync<IExamAdminService>(user, service => service.ImportAsync(Stream.Null, "a", true, Cancellation));
            await AssertForbiddenAsync<IUserAdminService>(user, service => service.ListAsync(null, false, 1, Cancellation));
            await AssertForbiddenAsync<IUserAdminService>(user, service => service.FindAsync(student.Id, Cancellation));
            await AssertForbiddenAsync<IUserAdminService>(user, service => service.DeleteAsync(student.Id));
            await AssertForbiddenAsync<IUserAdminService>(user, service => service.SetAdminAsync(student.Id, true));
            await AssertForbiddenAsync<IAttemptService>(user, service => service.ListForUserAsync(student.Id, 1, Cancellation));
        }
    }

    private async Task AssertRefusedAsync(HttpClient client, string expectedPage)
    {
        Assert.True(AdminAddresses.Count >= 8);
        foreach (var address in AdminAddresses)
        {
            var response = await client.GetAsync(address, Cancellation);
            Assert.True(
                response.StatusCode == HttpStatusCode.Redirect
                    && response.Headers.Location!.PathAndQuery.StartsWith(expectedPage, StringComparison.Ordinal),
                $"{address} answered {response.StatusCode} {response.Headers.Location}");
        }
    }

    private async Task AssertForbiddenAsync<TService>(TestUser? user, Func<TService, Task> call)
        where TService : notnull =>
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => app.AsAsync<TService, bool>(user, async service =>
        {
            await call(service);
            return true;
        }));

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex Parameter();
}
