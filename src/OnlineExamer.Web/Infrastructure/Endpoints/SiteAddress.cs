namespace OnlineExamer.Web.Infrastructure.Endpoints;

internal static class SiteAddress
{
    /// <summary>The public address of the site without a slash at the end, or the one in use when it is not set.</summary>
    public static string Get(IConfiguration configuration, string current) =>
        (configuration["Site:Url"] is { Length: > 0 } url ? url : current).TrimEnd('/');
}
