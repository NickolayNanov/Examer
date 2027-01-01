using System.Text;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using OnlineExamer.Infrastructure.Identity;

namespace OnlineExamer.Web.Features.Account;

internal static class LogoutEndpoint
{
    /// <summary>Signing out changes state, so it is a form post with a token. A link from another site can't trigger it.</summary>
    public static void MapLogout(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/Authentication/Logout", async (
            HttpContext context, IAntiforgery antiforgery, SignInManager<ApplicationUser> signInManager) =>
        {
            if (!await antiforgery.IsRequestValidAsync(context))
            {
                return Results.Text(
                    "Страницата е остаряла. Върнете се назад, презаредете я и опитайте отново.",
                    "text/plain", Encoding.UTF8, StatusCodes.Status400BadRequest);
            }

            await signInManager.SignOutAsync();
            return Results.LocalRedirect("/");
        });
}
