using System.Net;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnlineExamer.Application.Common;
using OnlineExamer.Application.Email;
using OnlineExamer.Application.Email.Models;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace OnlineExamer.Infrastructure.Email;

internal sealed class SendGridEmailSender(
    ISendGridClient client, IOptions<SendGridOptions> options, ILogger<SendGridEmailSender> logger) : IEmailSender
{
    private static readonly Result Failed = Result.Failure("Съобщението не беше изпратено. Опитайте отново по-късно.");

    public async Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await client.SendEmailAsync(Create(message), cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return Result.Success;
            }

            logger.LogError("SendGrid refused an email with status {Status}.", response.StatusCode);
        }
        catch (HttpRequestException exception)
        {
            logger.LogError(exception, "SendGrid could not be reached.");
        }

        return Failed;
    }

    private SendGridMessage Create(EmailMessage message)
    {
        var sender = new EmailAddress(options.Value.ContactAddress, "Матурник");
        var subject = message.Subject.ReplaceLineEndings(" ");
        var email = MailHelper.CreateSingleEmail(sender, new EmailAddress(message.To), subject, message.ToText(), Html(message));
        if (message.ReplyTo is not null)
        {
            email.ReplyTo = new EmailAddress(message.ReplyTo);
        }

        // Tracking would send the links, which hold one-time codes, through the servers of SendGrid.
        email.SetClickTracking(enable: false, enableText: false);
        email.SetOpenTracking(enable: false);
        return email;
    }

    private static string Html(EmailMessage message)
    {
        var body = $"<div style=\"white-space: pre-line\">{WebUtility.HtmlEncode(message.Body)}</div>";
        return message.Link is { } link
            ? $"{body}<p><a href=\"{WebUtility.HtmlEncode(link.Address)}\">{WebUtility.HtmlEncode(link.Text)}</a></p>"
            : body;
    }
}
