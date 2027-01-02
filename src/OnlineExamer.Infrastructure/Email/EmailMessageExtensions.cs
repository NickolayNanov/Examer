using OnlineExamer.Application.Email.Models;

namespace OnlineExamer.Infrastructure.Email;

internal static class EmailMessageExtensions
{
    public static string ToText(this EmailMessage message) =>
        message.Link is { } link ? $"{message.Body}\n\n{link.Text}: {link.Address}" : message.Body;
}
