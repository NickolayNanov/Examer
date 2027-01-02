using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Accounts;
using OnlineExamer.Web.Features.Account.Models;

namespace OnlineExamer.Web.Features.Account.Components;

public sealed partial class ChangePasswordForm(IPasswordService passwords)
{
    private bool isChanged;
    private string? error;

    [SupplyParameterFromForm(FormName = "change-password")] private ChangePasswordModel Input { get; set; } = null!;

    protected override void OnInitialized() => Input ??= new();

    private async Task ChangeAsync()
    {
        var result = await passwords.ChangeAsync(Input.CurrentPassword!, Input.NewPassword!);
        isChanged = result.Succeeded;
        error = result.Error;
    }
}
