using OnlineExamer.Application;
using OnlineExamer.Infrastructure;
using OnlineExamer.Infrastructure.Seeding;
using OnlineExamer.Web;
using OnlineExamer.Web.Components;
using OnlineExamer.Web.Features.Account;
using OnlineExamer.Web.Infrastructure.Endpoints;
using OnlineExamer.Web.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddWeb(builder.Configuration, builder.Environment.ContentRootPath);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();

    // Not in development, because the policy would block hot reload.
    app.UseSecurityHeaders();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseRequestLocalization("bg-BG");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapExamPictures();
app.MapHealthChecks("/health");
app.MapLogout();
app.MapSearchEngines();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode(options =>
    options.ContentSecurityFrameAncestorsPolicy = "'none'");

// A broken database must stop the app, not surface later as strange errors.
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync();
}

// The start above loads the exam files if there is a folder with them. This is for loading them without starting the site.
if (args.Contains("--load-exams"))
{
    return;
}

await app.RunAsync();
