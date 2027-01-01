using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Common;
using OnlineExamer.Infrastructure.Identity;
using OnlineExamer.Web.Features.Account.Models;

namespace OnlineExamer.Web.Features.Account.Pages;

public sealed partial class Register(
    UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, NavigationManager navigation)
{
    private IReadOnlyList<string> errors = [];

    [SupplyParameterFromForm] private RegisterModel Input { get; set; } = null!;

    [SupplyParameterFromQuery] private string? ReturnUrl { get; set; }

    protected override void OnInitialized() => Input ??= new();

    private async Task RegisterAsync()
    {
        var user = new ApplicationUser { UserName = Input.Username, Email = Input.Email };
        IdentityResult result;
        try
        {
            result = await userManager.CreateAsync(user, Input.Password!);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            // Someone registered the same name or address between the check and the save.
            errors = ["Вече има профил с това потребителско име или тази е-поща."];
            return;
        }

        if (result.Succeeded)
        {
            result = await userManager.AddToRoleAsync(user, Roles.User);
        }

        if (!result.Succeeded)
        {
            errors = [.. result.Errors.Select(error => error.Description)];
            return;
        }

        await signInManager.SignInAsync(user, isPersistent: false);
        navigation.NavigateTo(LocalUrl.OrHome(ReturnUrl));
    }
}
