using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Common;

namespace OnlineExamer.Web.Features.Exams.Pages;

/// <summary>Opens the exam only when the server has memory for one more.</summary>
public sealed partial class SolveExam(ExamRoom room, IAttemptService attempts, ICurrentUser currentUser)
{
    private bool hasSeat;

    [Parameter] public string Subject { get; set; } = "";

    [Parameter] public string Exam { get; set; } = "";

    protected override async Task OnInitializedAsync()
    {
        var user = await currentUser.RequireUserAsync();
        hasSeat = room.TryReserve(user.Id)
            || (await attempts.HasOpenAsync(Subject, Exam) && room.TryReserve(user.Id, isReturning: true));
    }
}
