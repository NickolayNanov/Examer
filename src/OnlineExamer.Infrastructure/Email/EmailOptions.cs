namespace OnlineExamer.Infrastructure.Email;

/// <summary>The mail server that sends the emails. Any provider with SMTP works.</summary>
public sealed class EmailOptions
{
    public string Host { get; set; } = "";

    /// <summary>587 starts encryption after connecting and 465 is encrypted from the start.</summary>
    public int Port { get; set; } = 587;

    public string UserName { get; set; } = "";

    public string Password { get; set; } = "";

    /// <summary>All mail comes from this address, so the mail server must allow it.</summary>
    public string SenderAddress { get; set; } = "";

    /// <summary>Gets the contact messages.</summary>
    public string ContactAddress { get; set; } = "";

    /// <summary>False only for a mail server on the same computer, because the password would be readable on the way.</summary>
    public bool UseTls { get; set; } = true;
}
