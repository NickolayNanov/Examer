namespace OnlineExamer.Application.Common;

/// <summary>
/// Creates a context for one operation. A Blazor connection can live for hours and run operations at the same time,
/// so it must not share one context.
/// </summary>
public interface IExamerDbContextFactory
{
    Task<IExamerDbContext> CreateAsync(CancellationToken cancellationToken = default);
}
