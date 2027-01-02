using Microsoft.Extensions.Caching.Memory;

namespace OnlineExamer.Infrastructure.Identity;

/// <summary>Stops anyone from filling a mailbox by asking for the same email again and again.</summary>
internal sealed class EmailCooldown(IMemoryCache cache)
{
    private static readonly TimeSpan Wait = TimeSpan.FromMinutes(1);

    public bool IsActive(string purpose, string userId) => cache.TryGetValue((purpose, userId), out _);

    public void Start(string purpose, string userId) => cache.Set((purpose, userId), true, Wait);
}
