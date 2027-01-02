using Microsoft.AspNetCore.Identity;
using OnlineExamer.Application.Accounts;
using OnlineExamer.Application.Common;

namespace OnlineExamer.Infrastructure.Identity;

internal sealed class PasswordService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ICurrentUser currentUser,
    AccountEmails emails) : IPasswordService
{
    public async Task<Result> SendResetLinkAsync(string email, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(email);
        return user is null ? Result.Success : await emails.SendPasswordResetAsync(user, cancellationToken);
    }

    public async Task<Result> ResetAsync(string userId, string token, string newPassword)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return Result.Failure(BulgarianIdentityErrorDescriber.InvalidLink);
        }

        var result = await userManager.ResetPasswordAsync(user, token, newPassword);
        if (result.Succeeded)
        {
            // The link came by email, so the address is theirs. Wrong passwords from before no longer matter.
            user.EmailConfirmed = true;
            user.LockoutEnd = null;
            user.AccessFailedCount = 0;
            result = await userManager.UpdateAsync(user);
        }

        return result.ToResult();
    }

    public async Task<Result> ChangeAsync(string currentPassword, string newPassword)
    {
        var (id, _, _) = await currentUser.RequireUserAsync();
        var user = await userManager.FindByIdAsync(id) ?? throw new UnauthorizedAccessException("The account was deleted.");
        var result = await userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (result.Succeeded)
        {
            // The new password ends all sessions. This one continues.
            await signInManager.RefreshSignInAsync(user);
        }

        return result.ToResult();
    }
}
