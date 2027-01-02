using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using OnlineExamer.Infrastructure.Identity;
using OnlineExamer.Web.Features.Account.Models;

namespace OnlineExamer.Web.Features.Account.Pages;

public sealed partial class Login(SignInManager<ApplicationUser> signInManager, NavigationManager navigation)
{
    private IReadOnlyList<string> errors = [];
    private bool needsConfirmation;

    [SupplyParameterFromForm] private LoginModel Input { get; set; } = null!;

    [SupplyParameterFromQuery] private string? ReturnUrl { get; set; }

    protected override void OnInitialized() => Input ??= new();

    private async Task LoginAsync()
    {
        var result = await signInManager.PasswordSignInAsync(
            Input.Username!, Input.Password!, Input.RememberMe, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            navigation.NavigateTo(LocalUrl.OrHome(ReturnUrl));
        }
        else if (result.IsNotAllowed)
        {
            needsConfirmation = true;
        }
        else
        {
            errors = [result.IsLockedOut
                ? "Твърде много неуспешни опити. Опитайте отново след няколко минути."
                : "Грешно потребителско име или парола."];
        }
    }
}
