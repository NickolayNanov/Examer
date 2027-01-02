namespace OnlineExamer.Application.Common;

public interface ICurrentUser
{
    /// <summary>The signed-in user, or null for a visitor.</summary>
    Task<CurrentUser?> GetAsync();
}
