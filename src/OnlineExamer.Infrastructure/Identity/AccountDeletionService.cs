using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Accounts;
using OnlineExamer.Application.Common;
using OnlineExamer.Infrastructure.Persistence;

namespace OnlineExamer.Infrastructure.Identity;

internal sealed class AccountDeletionService(
    ExamerDbContext context,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ICurrentUser currentUser) : IAccountDeletionService
{
    public async Task<Result> DeleteOwnAsync(string password)
    {
        var (id, _, _) = await currentUser.RequireUserAsync();
        var user = await userManager.FindByIdAsync(id) ?? throw new UnauthorizedAccessException("The account was deleted.");
        if (!await userManager.CheckPasswordAsync(user, password))
        {
            return Result.Failure("Грешна парола.");
        }

        await using var transaction = await AdminRole.BeginChangeAsync(context);
        if (await IsLastAdminAsync(id))
        {
            return Result.Failure("Вие сте единственият администратор. Първо дайте права на друг потребител.");
        }

        var result = await userManager.DeleteAsync(user);
        if (result.Succeeded)
        {
            await transaction.CommitAsync();
            await signInManager.SignOutAsync();
        }

        return result.ToResult();
    }

    private async Task<bool> IsLastAdminAsync(string userId)
    {
        var admins = await AdminRole.UserIds(context).Take(2).ToListAsync();
        return admins is [var only] && only == userId;
    }
}
