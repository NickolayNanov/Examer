using OnlineExamer.Application.Accounts.Models;
using OnlineExamer.Application.Common;

namespace OnlineExamer.Application.Accounts;

public interface IRegistrationService
{
    /// <summary>Creates a student who can sign in after opening the link in the email.</summary>
    Task<RegistrationResult> RegisterAsync(NewAccount account, string? returnUrl, CancellationToken cancellationToken = default);

    /// <summary>Succeeds for an unknown address too, so that nobody can find out who has an account.</summary>
    Task<Result> ResendConfirmationAsync(string email, CancellationToken cancellationToken = default);

    Task<Result> ConfirmEmailAsync(string userId, string token);
}
