namespace OnlineExamer.Web.Infrastructure.Security;

public static class Policies
{
    public const string Admin = "Admin";

    /// <summary>Limits how often one address can post a form.</summary>
    public const string FormPosts = "FormPosts";
}
