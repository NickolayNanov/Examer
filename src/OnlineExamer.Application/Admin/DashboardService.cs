using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Common;
using OnlineExamer.Application.Users;

namespace OnlineExamer.Application.Admin;

public sealed record Dashboard(int Users, int Exams, int Subjects, int SubmittedAttempts);

public interface IDashboardService
{
    Task<Dashboard> GetAsync(CancellationToken cancellationToken = default);
}

internal sealed class DashboardService(
    IExamerDbContextFactory contextFactory, IUserAdminService users, ICurrentUser currentUser) : IDashboardService
{
    public async Task<Dashboard> GetAsync(CancellationToken cancellationToken = default)
    {
        await currentUser.RequireAdminAsync();
        var students = await users.ListAsync(search: null, admins: false, page: 1, cancellationToken);
        await using var context = await contextFactory.CreateAsync(cancellationToken);
        return new Dashboard(
            students.TotalCount,
            await context.Exams.CountAsync(cancellationToken),
            await context.Subjects.CountAsync(cancellationToken),
            await context.Attempts.CountAsync(attempt => attempt.SubmittedAt != null, cancellationToken));
    }
}
