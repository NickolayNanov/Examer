using OnlineExamer.Application.Common;
using OnlineExamer.Application.Email.Models;

namespace OnlineExamer.Application.Email;

public interface IEmailSender
{
    Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
