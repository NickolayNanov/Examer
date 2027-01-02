using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Accounts;
using OnlineExamer.Application.Accounts.Models;
using OnlineExamer.Application.Common;

namespace OnlineExamer.Infrastructure.Identity;

internal sealed class RegistrationService(UserManager<ApplicationUser> userManager, AccountEmails emails) : IRegistrationService
{
    public async Task<RegistrationResult> RegisterAsync(
        NewAccount account, string? returnUrl, CancellationToken cancellationToken = default)
    {
        var user = new ApplicationUser { UserName = account.Username, Email = account.Email };
        var created = await CreateStudentAsync(user, account.Password);
        if (!created.Succeeded)
        {
            return new RegistrationResult(created.Error, IsEmailSent: false);
        }

        var sent = await emails.SendConfirmationAsync(user, returnUrl, cancellationToken);
        return new RegistrationResult(Error: null, sent.Succeeded);
    }

    public async Task<Result> ResendConfirmationAsync(string email, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(email);
        return user is null or { EmailConfirmed: true }
            ? Result.Success
            : await emails.SendConfirmationAsync(user, returnUrl: null, cancellationToken);
    }

    public async Task<Result> ConfirmEmailAsync(string userId, string token)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return Result.Failure(BulgarianIdentityErrorDescriber.InvalidLink);
        }

        // Opening the link a second time is not a mistake.
        return user.EmailConfirmed ? Result.Success : (await userManager.ConfirmEmailAsync(user, token)).ToResult();
    }

    private async Task<Result> CreateStudentAsync(ApplicationUser user, string password)
    {
        try
        {
            var result = await userManager.CreateAsync(user, password);
            if (result.Succeeded)
            {
                result = await userManager.AddToRoleAsync(user, Roles.User);
            }

            return result.ToResult();
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            // Someone registered the same name or address between the check and the save.
            return Result.Failure("Вече има профил с това потребителско име или тази е-поща.");
        }
    }
}
