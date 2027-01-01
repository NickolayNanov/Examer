using OnlineExamer.Application.Common;

namespace OnlineExamer.Application.Contact;

public sealed record ContactMessage(string Name, string Email, string Subject, string Body);

public interface IContactService
{
    Task<Result> SendAsync(ContactMessage message, CancellationToken cancellationToken = default);
}
