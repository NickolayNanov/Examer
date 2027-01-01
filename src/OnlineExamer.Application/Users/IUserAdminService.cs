using OnlineExamer.Application.Common;

namespace OnlineExamer.Application.Users;

public sealed record UserSummary(string Id, string UserName, string Email, bool IsAdmin);

/// <summary>For admins only.</summary>
public interface IUserAdminService
{
    Task<PagedList<UserSummary>> ListAsync(string? search, bool admins, int page, CancellationToken cancellationToken = default);

    Task<UserSummary?> FindAsync(string userId, CancellationToken cancellationToken = default);

    /// <summary>Deletes the user with all their attempts.</summary>
    Task<Result> DeleteAsync(string userId);

    Task<Result> SetAdminAsync(string userId, bool isAdmin);
}
