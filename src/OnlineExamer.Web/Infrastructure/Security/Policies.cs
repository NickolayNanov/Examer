namespace OnlineExamer.Web.Infrastructure.Security;

public static class Policies
{
    public const string Admin = "Admin";

    /// <summary>Limits how often one address can post a form.</summary>
    public const string FormPosts = "FormPosts";

    /// <summary>The same for the forms that a whole class sends at once, because a school usually has one address.</summary>
    public const string ClassFormPosts = "ClassFormPosts";
}
