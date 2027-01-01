using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Attempts.Models;
using OnlineExamer.Application.Common;

namespace OnlineExamer.Web.Features.Attempts.Pages;

public sealed partial class SolvedExams(IAttemptService attemptService)
{
    private PagedList<AttemptSummary>? attempts;

    [SupplyParameterFromQuery(Name = "page")] private int? PageNumber { get; set; }

    protected override async Task OnParametersSetAsync() => attempts = await attemptService.ListMineAsync(PageNumber ?? 1);
}
