using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Attempts.Models;

namespace OnlineExamer.Web.Features.Attempts.Pages;

public sealed partial class ExamResults(IAttemptService attemptService, NavigationManager navigation)
{
    private AttemptResult? result;

    [Parameter] public int AttemptId { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        result = await attemptService.GetResultAsync(AttemptId);
        if (result is null)
        {
            navigation.NotFound();
        }
    }
}
