using OnlineExamer.Application.Admin.Models;

namespace OnlineExamer.Application.Admin;

public interface IDashboardService
{
    Task<Dashboard> GetAsync(CancellationToken cancellationToken = default);
}
