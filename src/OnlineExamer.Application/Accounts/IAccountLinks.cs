namespace OnlineExamer.Application.Accounts;

/// <summary>The full addresses that account emails lead to.</summary>
public interface IAccountLinks
{
    string ConfirmEmail(string userId, string token, string? returnUrl);

    string ResetPassword(string userId, string token);
}
