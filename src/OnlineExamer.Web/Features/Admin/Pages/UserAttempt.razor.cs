using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Attempts.Models;

namespace OnlineExamer.Web.Features.Admin.Pages;

public sealed partial class UserAttempt(IAttemptService attemptService, NavigationManager navigation)
{
    private AttemptReview? review;

    [Parameter] public string UserId { get; set; } = "";

    [Parameter] public int AttemptId { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        review = await attemptService.GetReviewAsync(AttemptId);
        if (review is null)
        {
            navigation.NotFound();
        }
    }
}
