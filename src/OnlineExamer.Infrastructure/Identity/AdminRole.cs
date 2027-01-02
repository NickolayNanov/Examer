using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using OnlineExamer.Application.Common;
using OnlineExamer.Infrastructure.Persistence;

namespace OnlineExamer.Infrastructure.Identity;

internal static class AdminRole
{
    private const int ChangesLock = 1;

    public static IQueryable<string> UserIds(ExamerDbContext context) =>
        from userRole in context.UserRoles
        join role in context.Roles on userRole.RoleId equals role.Id
        where role.Name == Roles.Admin
        select userRole.UserId;

    /// <summary>
    /// Anything that can remove an admin runs in this transaction, one at a time. So two admins can't leave at the same
    /// moment and the site always keeps one.
    /// </summary>
    public static async Task<IDbContextTransaction> BeginChangeAsync(ExamerDbContext context)
    {
        var transaction = await context.Database.BeginTransactionAsync();
        await context.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({ChangesLock})");
        return transaction;
    }
}
