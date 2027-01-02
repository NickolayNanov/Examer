using Microsoft.Extensions.Logging;
using OnlineExamer.Application.Common;
using OnlineExamer.Application.Email;
using OnlineExamer.Application.Email.Models;

namespace OnlineExamer.Infrastructure.Email;

/// <summary>Writes emails to the log instead of sending them, for trying the site on your own computer.</summary>
internal sealed class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Email to {To}: {Subject}\n{Text}", message.To, message.Subject, message.ToText());
        return Task.FromResult(Result.Success);
    }
}
