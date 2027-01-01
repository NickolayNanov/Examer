using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnlineExamer.Application.Common;
using OnlineExamer.Application.Contact;
using OnlineExamer.Application.Contact.Models;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace OnlineExamer.Infrastructure.Email;

internal sealed class SendGridContactService(
    ISendGridClient client, IOptions<SendGridOptions> options, ILogger<SendGridContactService> logger) : IContactService
{
    private static readonly Result Failed = Result.Failure("Съобщението не беше изпратено. Опитайте отново по-късно.");

    public async Task<Result> SendAsync(ContactMessage message, CancellationToken cancellationToken = default)
    {
        var address = new EmailAddress(options.Value.ContactAddress, "Матурник");
        var body = $"От: {message.Name} <{message.Email}>\n\n{message.Body}";
        var html = $"<div style=\"white-space: pre-line\">{WebUtility.HtmlEncode(body)}</div>";
        var email = MailHelper.CreateSingleEmail(address, address, SingleLine(message.Subject), body, html);
        email.ReplyTo = new EmailAddress(message.Email, SingleLine(message.Name));

        try
        {
            var response = await client.SendEmailAsync(email, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return Result.Success;
            }

            logger.LogError("SendGrid refused a contact message with status {Status}.", response.StatusCode);
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "SendGrid could not be reached.");
        }

        return Failed;
    }

    private static string SingleLine(string text) => text.ReplaceLineEndings(" ");
}
