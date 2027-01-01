namespace OnlineExamer.Web.Features.Account;

internal static class LocalUrl
{
    /// <summary>Where to go after signing in. Anything that could lead to another site becomes the home page.</summary>
    public static string OrHome(string? url) =>
        url is ['/', ..] && url is not ['/', '/' or '\\', ..] && !url.Any(char.IsControl) ? url : "/";
}
