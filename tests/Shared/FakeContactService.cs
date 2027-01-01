using OnlineExamer.Application.Common;
using OnlineExamer.Application.Contact;
using OnlineExamer.Application.Contact.Models;
using OnlineExamer.Tests;

[assembly: AssemblyFixture(typeof(ExamerApp))]

namespace OnlineExamer.Tests;

/// <summary>Keeps the messages, so that no test sends a real email.</summary>
public sealed class FakeContactService : IContactService
{
    public List<ContactMessage> Messages { get; } = [];

    public Task<Result> SendAsync(ContactMessage message, CancellationToken cancellationToken = default)
    {
        Messages.Add(message);
        return Task.FromResult(Result.Success);
    }
}
