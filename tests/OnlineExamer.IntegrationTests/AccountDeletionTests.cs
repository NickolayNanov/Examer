using System.Net;
using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Attempts.Models;
using OnlineExamer.Infrastructure.Persistence;
using OnlineExamer.Tests;

namespace OnlineExamer.IntegrationTests;

public class AccountDeletionTests(ExamerApp app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_student_deletes_the_account_with_all_results()
    {
        var user = await app.CreateUserAsync();
        var attempt = await app.AsAsync<IAttemptService, OpenAttempt?>(
            user, service => service.StartOrResumeAsync("geografia", "2019", Cancellation));
        Assert.NotNull(attempt);
        using var client = await Browser.SignInAsync(app, user);

        Assert.Contains("Грешна парола", await Browser.TextAsync(await DeleteAsync(client, "wrong password")));
        Assert.Equal(HttpStatusCode.Redirect, (await DeleteAsync(client, ExamerApp.Password)).StatusCode);

        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/Account", Cancellation)).StatusCode);
        Assert.False(await app.AsAsync<ExamerDbContext, bool>(null, context => context.Users.AnyAsync(other => other.Id == user.Id, Cancellation)));
        Assert.False(await app.AsAsync<ExamerDbContext, bool>(null, context => context.Attempts.AnyAsync(other => other.Id == attempt.Id, Cancellation)));
    }

    private static Task<HttpResponseMessage> DeleteAsync(HttpClient client, string password) =>
        Browser.SubmitAsync(client, "/Account", "delete-account", new() { ["Input.Password"] = password });
}
