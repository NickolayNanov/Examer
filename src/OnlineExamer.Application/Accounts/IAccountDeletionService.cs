using OnlineExamer.Application.Common;

namespace OnlineExamer.Application.Accounts;

public interface IAccountDeletionService
{
    /// <summary>Deletes the signed-in user with all their results and signs them out.</summary>
    Task<Result> DeleteOwnAsync(string password);
}
