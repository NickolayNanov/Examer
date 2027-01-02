using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Accounts;

namespace OnlineExamer.Web.Features.Account.Pages;

public sealed partial class ConfirmEmail(IRegistrationService registration, NavigationManager navigation)
{
    private IReadOnlyList<string> errors = [];
    private bool isConfirmed;

    [SupplyParameterFromQuery] private string? UserId { get; set; }

    [SupplyParameterFromQuery] private string? Token { get; set; }

    [SupplyParameterFromQuery] private string? ReturnUrl { get; set; }

    private async Task ConfirmAsync()
    {
        var result = await registration.ConfirmEmailAsync(UserId ?? "", Token ?? "");
        isConfirmed = result.Succeeded;
        errors = result.Error is null ? [] : [result.Error];
    }
}
