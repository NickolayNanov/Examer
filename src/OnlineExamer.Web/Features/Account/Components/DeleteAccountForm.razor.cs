using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Accounts;
using OnlineExamer.Web.Features.Account.Models;

namespace OnlineExamer.Web.Features.Account.Components;

public sealed partial class DeleteAccountForm(IAccountDeletionService accounts, NavigationManager navigation)
{
    private string? error;

    [SupplyParameterFromForm(FormName = "delete-account")] private DeleteAccountModel Input { get; set; } = null!;

    protected override void OnInitialized() => Input ??= new();

    private async Task DeleteAsync()
    {
        var result = await accounts.DeleteOwnAsync(Input.Password!);
        error = result.Error;
        if (result.Succeeded)
        {
            navigation.NavigateTo("/Authentication/AccountDeleted");
        }
    }
}
