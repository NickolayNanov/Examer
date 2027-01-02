using Microsoft.Extensions.Options;
using OnlineExamer.Application.Common;
using OnlineExamer.Application.Contact;
using OnlineExamer.Application.Contact.Models;
using OnlineExamer.Application.Email;
using OnlineExamer.Application.Email.Models;

namespace OnlineExamer.Infrastructure.Email;

/// <summary>Sends the contact messages to the owner of the site, who can answer them directly.</summary>
internal sealed class EmailContactService(IEmailSender sender, IOptions<SendGridOptions> options) : IContactService
{
    public Task<Result> SendAsync(ContactMessage message, CancellationToken cancellationToken = default)
    {
        var body = $"От: {message.Name} <{message.Email}>\n\n{message.Body}";
        return sender.SendAsync(
            new EmailMessage(options.Value.ContactAddress, message.Subject, body) { ReplyTo = message.Email }, cancellationToken);
    }
}
