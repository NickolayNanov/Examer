using OnlineExamer.Application.Common;

namespace OnlineExamer.Application.Accounts;

public interface IPasswordService
{
    /// <summary>Succeeds for an unknown address too, so that nobody can find out who has an account.</summary>
    Task<Result> SendResetLinkAsync(string email, CancellationToken cancellationToken = default);

    Task<Result> ResetAsync(string userId, string token, string newPassword);

    /// <summary>Changes the password of the signed-in user and signs them out everywhere else.</summary>
    Task<Result> ChangeAsync(string currentPassword, string newPassword);
}
