namespace OnlineExamer.Infrastructure.Email;

public sealed class SendGridOptions
{
    public string ApiKey { get; set; } = "";

    /// <summary>Gets the contact messages. They are also sent from it, so it must be a verified sender in SendGrid.</summary>
    public string ContactAddress { get; set; } = "";
}
