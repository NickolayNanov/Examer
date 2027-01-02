using OnlineExamer.Application.Admin;
using OnlineExamer.Application.Admin.Models;

namespace OnlineExamer.Web.Features.Admin.Pages;

public sealed partial class Index(IDashboardService dashboardService)
{
    private Dashboard? dashboard;

    protected override async Task OnInitializedAsync() => dashboard = await dashboardService.GetAsync();
}
