using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using OnlineExamer.Application.Common;
using OnlineExamer.Application.Users;
using OnlineExamer.Application.Users.Models;
using OnlineExamer.Infrastructure.Persistence;

namespace OnlineExamer.Infrastructure.Identity;

/// <summary>
/// UserManager keeps one database context, so each call gets its own scope instead of sharing one for the whole
/// Blazor connection.
/// </summary>
internal sealed class UserAdminService(
    IDbContextFactory<ExamerDbContext> contextFactory, IServiceScopeFactory scopeFactory, ICurrentUser currentUser)
    : IUserAdminService
{
    private const int PageSize = 20;
    private const int AdminChangesLock = 1;
    private static readonly Result NotFound = Result.Failure("Потребителят вече не съществува.");

    public async Task<PagedList<UserSummary>> ListAsync(
        string? search, bool admins, int page, CancellationToken cancellationToken = default)
    {
        await currentUser.RequireAdminAsync();
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var adminIds = AdminIds(context);
        var users = context.Users.AsNoTracking().Where(user => adminIds.Contains(user.Id) == admins);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            users = users.Where(user => user.UserName!.ToLower().Contains(term) || user.Email!.ToLower().Contains(term));
        }

        var count = await users.CountAsync(cancellationToken);
        page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(count / (double)PageSize)));
        var items = await users
            .OrderBy(user => user.UserName)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(user => new UserSummary(user.Id, user.UserName!, user.Email ?? "", admins))
            .ToListAsync(cancellationToken);
        return new PagedList<UserSummary>(items, page, PageSize, count);
    }

    public async Task<UserSummary?> FindAsync(string userId, CancellationToken cancellationToken = default)
    {
        await currentUser.RequireAdminAsync();
        await using var context = await contextFactory.CreateDbContextAsync(cancellationToken);
        var adminIds = AdminIds(context);
        return await context.Users
            .Where(user => user.Id == userId)
            .Select(user => new UserSummary(user.Id, user.UserName!, user.Email ?? "", adminIds.Contains(user.Id)))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Result> DeleteAsync(string userId)
    {
        var admin = await currentUser.RequireAdminAsync();
        if (admin.Id == userId)
        {
            return Result.Failure("Не можете да изтриете собствения си профил.");
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await using var transaction = await BeginAsAdminAsync(scope.ServiceProvider, admin.Id);
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return NotFound;
        }

        var result = await userManager.DeleteAsync(user);
        if (result.Succeeded)
        {
            await transaction.CommitAsync();
        }

        return ToResult(result);
    }

    public async Task<Result> SetAdminAsync(string userId, bool isAdmin)
    {
        var admin = await currentUser.RequireAdminAsync();
        if (admin.Id == userId)
        {
            return Result.Failure("Не можете да променяте собствените си права.");
        }

        await using var scope = scopeFactory.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        // The user manager saves to the same context, so both role changes and the new stamp succeed or fail together.
        await using var transaction = await BeginAsAdminAsync(services, admin.Id);
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return NotFound;
        }

        if (await userManager.IsInRoleAsync(user, Roles.Admin) == isAdmin)
        {
            return Result.Success;
        }

        var (added, removed) = isAdmin ? (Roles.Admin, Roles.User) : (Roles.User, Roles.Admin);
        var result = await userManager.AddToRoleAsync(user, added);
        if (result.Succeeded && await userManager.IsInRoleAsync(user, removed))
        {
            result = await userManager.RemoveFromRoleAsync(user, removed);
        }

        if (result.Succeeded)
        {
            // Ends the user's sessions, which still carry the old role.
            result = await userManager.UpdateSecurityStampAsync(user);
        }

        if (result.Succeeded)
        {
            await transaction.CommitAsync();
        }

        return ToResult(result);
    }

    /// <summary>
    /// The sign-in can be up to a minute behind the database, so two admins could remove each other. One change at a time,
    /// made by someone who is still an admin, means there is always an admin left.
    /// </summary>
    private static async Task<IDbContextTransaction> BeginAsAdminAsync(IServiceProvider services, string adminId)
    {
        var context = services.GetRequiredService<ExamerDbContext>();
        var transaction = await context.Database.BeginTransactionAsync();
        await context.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({AdminChangesLock})");
        if (!await AdminIds(context).ContainsAsync(adminId))
        {
            await transaction.DisposeAsync();
            throw new UnauthorizedAccessException("The Admin role is required.");
        }

        return transaction;
    }

    private static IQueryable<string> AdminIds(ExamerDbContext context) =>
        from userRole in context.UserRoles
        join role in context.Roles on userRole.RoleId equals role.Id
        where role.Name == Roles.Admin
        select userRole.UserId;

    private static Result ToResult(IdentityResult result) =>
        result.Succeeded ? Result.Success : Result.Failure(string.Join(" ", result.Errors.Select(error => error.Description)));
}
