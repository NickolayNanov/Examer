using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using OnlineExamer.Application.Common;

namespace OnlineExamer.Web.Infrastructure.Security;

/// <summary>Works both while a page is rendered for a request and on a live connection.</summary>
internal sealed class BlazorCurrentUser(AuthenticationStateProvider authenticationStateProvider) : ICurrentUser
{
    public async Task<CurrentUser?> GetAsync()
    {
#pragma warning disable BL0013 // The state is read again on every call and never kept, so it can't become stale.
        var user = (await authenticationStateProvider.GetAuthenticationStateAsync()).User;
#pragma warning restore BL0013
        return user.Identity?.IsAuthenticated == true && user.FindFirstValue(ClaimTypes.NameIdentifier) is { } id
            ? new CurrentUser(id, user.Identity.Name ?? "", user.IsInRole(Roles.Admin))
            : null;
    }
}
