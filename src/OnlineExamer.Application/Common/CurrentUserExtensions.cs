namespace OnlineExamer.Application.Common;

public static class CurrentUserExtensions
{
    public static async Task<CurrentUser> RequireUserAsync(this ICurrentUser currentUser) =>
        await currentUser.GetAsync() ?? throw new UnauthorizedAccessException("Sign-in is required.");

    public static async Task<CurrentUser> RequireAdminAsync(this ICurrentUser currentUser)
    {
        var user = await currentUser.RequireUserAsync();
        return user.IsAdmin ? user : throw new UnauthorizedAccessException("The Admin role is required.");
    }
}
