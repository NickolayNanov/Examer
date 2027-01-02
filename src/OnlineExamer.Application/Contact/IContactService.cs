using OnlineExamer.Application.Common;

using OnlineExamer.Application.Contact.Models;

namespace OnlineExamer.Application.Contact;

public interface IContactService
{
    Task<Result> SendAsync(ContactMessage message, CancellationToken cancellationToken = default);
}
