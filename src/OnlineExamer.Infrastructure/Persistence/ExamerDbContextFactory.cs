using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Common;

namespace OnlineExamer.Infrastructure.Persistence;

internal sealed class ExamerDbContextFactory(IDbContextFactory<ExamerDbContext> factory) : IExamerDbContextFactory
{
    public async Task<IExamerDbContext> CreateAsync(CancellationToken cancellationToken = default) =>
        await factory.CreateDbContextAsync(cancellationToken);
}
