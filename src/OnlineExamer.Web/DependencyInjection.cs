using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using OnlineExamer.Application.Accounts;
using OnlineExamer.Application.Common;
using OnlineExamer.Infrastructure.Persistence;
using OnlineExamer.Web.Infrastructure.Endpoints;
using OnlineExamer.Web.Infrastructure.Security;

namespace OnlineExamer.Web;

internal static class DependencyInjection
{
    private const long MaxHubMessageBytes = 1024 * 1024;

    public static IServiceCollection AddWeb(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddRazorComponents().AddInteractiveServerComponents()
            // The first message of the exam page carries the whole exam, which is more than the default 32 KB.
            .AddHubOptions(options => options.MaximumReceiveMessageSize = MaxHubMessageBytes);
        services.AddCascadingAuthenticationState();
        services.AddScoped<AuthenticationStateProvider, RevalidatingIdentityStateProvider>();
        services.AddScoped<ICurrentUser, BlazorCurrentUser>();
        services.AddScoped<IAccountLinks, AccountLinks>();

        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Authentication/Login";
            options.AccessDeniedPath = "/Authentication/AccessDenied";
        });
        services.Configure<SecurityStampValidatorOptions>(options =>
            options.ValidationInterval = RevalidatingIdentityStateProvider.Interval);
        services.AddAuthorizationBuilder().AddPolicy(Policies.Admin, policy => policy.RequireRole(Roles.Admin));

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, cancellationToken) => new ValueTask(Results
                .Text("Твърде много опити. Върнете се назад и опитайте отново след минута.", "text/plain", Encoding.UTF8)
                .ExecuteAsync(context.HttpContext));
            options.AddPolicy(Policies.FormPosts, context => HttpMethods.IsPost(context.Request.Method)
                ? RateLimitPartition.GetFixedWindowLimiter(
                    (context.Connection.RemoteIpAddress, context.Request.Path.Value?.ToLowerInvariant()),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = configuration.GetValue("RateLimiting:FormPostsPerMinute", 10),
                        Window = TimeSpan.FromMinutes(1),
                    })
                : RateLimitPartition.GetNoLimiter((context.Connection.RemoteIpAddress, (string?)null)));
        });

        services.AddHealthChecks().AddDbContextCheck<ExamerDbContext>();

        // In a container the keys must be on a volume, or everyone is signed out when it is recreated.
        if (configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
        {
            services.AddDataProtection().SetApplicationName("OnlineExamer").PersistKeysToFileSystem(new DirectoryInfo(keysPath));
        }

        return services;
    }
}
