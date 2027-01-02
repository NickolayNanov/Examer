namespace OnlineExamer.Application.Email.Models;

/// <summary>A plain text email. The link, if any, comes after the text.</summary>
public sealed record EmailMessage(string To, string Subject, string Body)
{
    public EmailLink? Link { get; init; }

    public string? ReplyTo { get; init; }
}
