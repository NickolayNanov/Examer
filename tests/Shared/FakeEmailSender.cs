using System.Collections.Concurrent;
using OnlineExamer.Application.Common;
using OnlineExamer.Application.Email;
using OnlineExamer.Application.Email.Models;

namespace OnlineExamer.Tests;

/// <summary>Keeps the emails, so that no test sends a real one.</summary>
public sealed class FakeEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> messages = new();

    public IReadOnlyList<EmailMessage> Messages => [.. messages];

    public Task<Result> SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        messages.Enqueue(message);
        return Task.FromResult(Result.Success);
    }

    /// <summary>The page that the last email to this address leads to.</summary>
    public string LastLinkTo(string address) =>
        new Uri(messages.Last(message => message.To == address).Link!.Address).PathAndQuery;
}
