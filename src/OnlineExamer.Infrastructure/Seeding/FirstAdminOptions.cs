namespace OnlineExamer.Infrastructure.Seeding;

/// <summary>The account that is created when the site has no accounts yet.</summary>
public sealed class FirstAdminOptions
{
    public string UserName { get; set; } = "admin";

    public string Email { get; set; } = "";

    public string Password { get; set; } = "";
}
