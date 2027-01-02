using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Accounts;
using OnlineExamer.Web.Features.Account.Models;

namespace OnlineExamer.Web.Features.Account.Pages;

public sealed partial class ResetPassword(IPasswordService passwords)
{
    private IReadOnlyList<string> errors = [];
    private bool isChanged;

    [SupplyParameterFromForm] private NewPasswordModel Input { get; set; } = null!;

    [SupplyParameterFromQuery] private string? UserId { get; set; }

    [SupplyParameterFromQuery] private string? Token { get; set; }

    protected override void OnInitialized() => Input ??= new();

    private async Task ResetAsync()
    {
        var result = await passwords.ResetAsync(UserId ?? "", Token ?? "", Input.NewPassword!);
        isChanged = result.Succeeded;
        errors = result.Error is null ? [] : [result.Error];
    }
}
