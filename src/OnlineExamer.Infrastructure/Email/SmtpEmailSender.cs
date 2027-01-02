using System.Net;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using OnlineExamer.Application.Common;
using OnlineExamer.Application.Email;
using OnlineExamer.Application.Email.Models;

namespace OnlineExamer.Infrastructure.Email;

internal sealed class SmtpEmailSender(IOptions<EmailOptions> options, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private const int EncryptedFromTheStartPort = 465;

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(20);

    private readonly EmailOptions settings = options.Value;

    public async Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        try
        {
            using var email = Create(message);
            using var client = new SmtpClient { Timeout = (int)Timeout.TotalMilliseconds };
            await client.ConnectAsync(settings.Host, settings.Port, Security, cancellationToken);
            if (settings.UserName.Length > 0)
            {
                await client.AuthenticateAsync(settings.UserName, settings.Password, cancellationToken);
            }

            await client.SendAsync(new SendRequest(email), cancellationToken);
            await client.DisconnectAsync(quit: true, cancellationToken);
            return Result.Success;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "The mail server did not take an email.");
            return Result.Failure("Съобщението не беше изпратено. Опитайте отново по-късно.");
        }
    }

    private SecureSocketOptions Security =>
        !settings.UseTls ? SecureSocketOptions.None
        : settings.Port == EncryptedFromTheStartPort ? SecureSocketOptions.SslOnConnect
        : SecureSocketOptions.StartTls;

    private MimeMessage Create(EmailMessage message)
    {
        var email = new MimeMessage
        {
            Subject = message.Subject.ReplaceLineEndings(" "),
            Body = new BodyBuilder { TextBody = message.ToText(), HtmlBody = Html(message) }.ToMessageBody(),
        };
        email.From.Add(new MailboxAddress("Матурник", settings.SenderAddress));
        email.To.Add(MailboxAddress.Parse(message.To));
        if (message.ReplyTo is not null)
        {
            email.ReplyTo.Add(MailboxAddress.Parse(message.ReplyTo));
        }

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
