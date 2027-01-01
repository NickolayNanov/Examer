using System.Globalization;
using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Attempts.Models;

namespace OnlineExamer.Web.Features.Attempts.Pages;

public sealed partial class ReviewAttempt(IAttemptService attemptService, NavigationManager navigation)
{
    private const string AssessForm = "assess";

    private AttemptReview? review;
    private string? error;

    /// <summary>The pressed button, such as "12:2" for two points for question 12.</summary>
    [SupplyParameterFromForm] private string? Assessment { get; set; }

    [Parameter] public int AttemptId { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        review = await attemptService.GetReviewAsync(AttemptId);
        if (review is null)
        {
            navigation.NotFound();
        }
    }

    private async Task AssessAsync()
    {
        if (Assessment?.Split(':') is not [var question, var points]
            || !int.TryParse(question, NumberStyles.None, CultureInfo.InvariantCulture, out var questionId)
            || !int.TryParse(points, NumberStyles.None, CultureInfo.InvariantCulture, out var value))
        {
            return;
        }

        error = (await attemptService.AssessAsync(AttemptId, questionId, value)).Error;
        review = await attemptService.GetReviewAsync(AttemptId);
    }
}
