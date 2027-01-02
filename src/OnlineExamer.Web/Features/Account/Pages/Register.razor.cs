using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Accounts;
using OnlineExamer.Application.Accounts.Models;
using OnlineExamer.Web.Features.Account.Models;

namespace OnlineExamer.Web.Features.Account.Pages;

public sealed partial class Register(IRegistrationService registration)
{
    private IReadOnlyList<string> errors = [];
    private RegistrationResult? registered;

    [SupplyParameterFromForm] private RegisterModel Input { get; set; } = null!;

    [SupplyParameterFromQuery] private string? ReturnUrl { get; set; }

    protected override void OnInitialized() => Input ??= new();

    private async Task RegisterAsync()
    {
        var result = await registration.RegisterAsync(
            new NewAccount(Input.Username!, Input.Email!, Input.Password!), LocalUrl.OrHome(ReturnUrl));
        if (result.Error is null)
        {
            registered = result;
        }
        else
        {
            errors = [result.Error];
        }
    }
}
