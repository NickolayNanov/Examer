using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Attempts.Models;
using OnlineExamer.Application.Common;
using OnlineExamer.Application.Users;
using OnlineExamer.Application.Users.Models;

namespace OnlineExamer.Web.Features.Admin.Pages;

public sealed partial class UserResults(
    IUserAdminService userAdmin, IAttemptService attemptService, NavigationManager navigation)
{
    private UserSummary? user;
    private PagedList<AttemptSummary>? attempts;

    [Parameter] public string UserId { get; set; } = "";

    [SupplyParameterFromQuery(Name = "page")] private int? PageNumber { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        user = await userAdmin.FindAsync(UserId);
        if (user is null)
        {
            navigation.NotFound();
            return;
        }

        attempts = await attemptService.ListForUserAsync(UserId, PageNumber ?? 1);
    }
}
