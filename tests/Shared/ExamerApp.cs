using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using OnlineExamer.Application.Common;
using OnlineExamer.Application.Email;
using OnlineExamer.Infrastructure.Identity;
using OnlineExamer.Tests;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(ExamerApp))]

namespace OnlineExamer.Tests;

/// <summary>The whole app on an empty PostgreSQL database in Docker. Every test run creates and seeds it once.</summary>
public sealed class ExamerApp : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Password = "correct horse";

    private readonly PostgreSqlContainer database = new PostgreSqlBuilder("postgres:18").Build();

    /// <summary>The folder that the app loads the exams from.</summary>
    public string ExamFiles { get; init; } = ExamFolder.Path;

    public FakeEmailSender Emails { get; } = new();

    public async ValueTask InitializeAsync()
    {
        await database.StartAsync(TestContext.Current.CancellationToken);

        // A real port, because the browser tests can't use the in-memory server.
        UseKestrel(0);
        StartServer();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await database.DisposeAsync();
    }

    public async Task<TestUser> CreateUserAsync(bool isAdmin = false)
    {
        await using var scope = Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var name = $"u{Guid.NewGuid():N}"[..20];
        var user = new ApplicationUser { UserName = name, Email = $"{name}@example.com", EmailConfirmed = true };
        Assert.True((await users.CreateAsync(user, Password)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, isAdmin ? Roles.Admin : Roles.User)).Succeeded);
        return new TestUser(user.Id, name, user.Email, isAdmin);
    }

    /// <summary>Calls a service the way a page does for this user, or for a visitor when it is null.</summary>
    public async Task<TResult> AsAsync<TService, TResult>(TestUser? user, Func<TService, Task<TResult>> call)
        where TService : notnull
    {
        await using var scope = Services.CreateAsyncScope();
        var identity = user is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity(
                [
                    new(ClaimTypes.NameIdentifier, user.Id),
                    new(ClaimTypes.Name, user.Name),
                    new(ClaimTypes.Role, user.IsAdmin ? Roles.Admin : Roles.User),
                ], "test");
        var state = (IHostEnvironmentAuthenticationStateProvider)scope.ServiceProvider.GetRequiredService<AuthenticationStateProvider>();
        state.SetAuthenticationState(Task.FromResult(new AuthenticationState(new ClaimsPrincipal(identity))));
        return await call(scope.ServiceProvider.GetRequiredService<TService>());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // As in production, so that the tests cover the security headers and the error page.
        builder.UseEnvironment("Production");
        builder.UseStaticWebAssets();
        builder.UseSetting("ConnectionStrings:DefaultConnection", database.GetConnectionString());
        builder.UseSetting("ExamFiles:Path", ExamFiles);
        builder.UseSetting("RateLimiting:FormPostsPerMinute", "1000");
        builder.UseSetting("RateLimiting:ClassFormPostsPerMinute", "1000");
        builder.UseSetting("Admin:Email", "admin@example.com");
        builder.UseSetting("Admin:Password", Password);
        builder.ConfigureTestServices(services => services.AddSingleton<IEmailSender>(Emails));
    }
}
