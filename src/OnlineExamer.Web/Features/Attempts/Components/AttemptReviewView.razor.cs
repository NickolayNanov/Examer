using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Attempts.Models;

namespace OnlineExamer.Web.Features.Attempts.Components;

public sealed partial class AttemptReviewView
{
    private static readonly Dictionary<QuestionOutcome, string> Shown = new()
    {
        [QuestionOutcome.Correct] = "Верни",
        [QuestionOutcome.Partial] = "Частично верни",
        [QuestionOutcome.Wrong] = "Грешни",
        [QuestionOutcome.Unanswered] = "Без отговор",
        [QuestionOutcome.Waiting] = "За сравняване",
    };

    [Parameter, EditorRequired] public AttemptReview Review { get; set; } = null!;

    /// <summary>The id of the form that gives points for written answers. Null for someone who only reads the review.</summary>
    [Parameter] public string? AssessForm { get; set; }

    private static string? BadgeText(QuestionOutcome outcome) => outcome switch
    {
        QuestionOutcome.Correct => "Верен",
        QuestionOutcome.Partial => "Частично верен",
        QuestionOutcome.Wrong => "Грешен",
        QuestionOutcome.Unanswered => "Без отговор",
        QuestionOutcome.Waiting => "Сравнете",
        _ => null,
    };

    private static string BadgeColor(QuestionOutcome outcome) => outcome switch
    {
        QuestionOutcome.Correct => "bg-emerald-100 text-emerald-900",
        QuestionOutcome.Wrong => "bg-red-100 text-red-900",
        _ => "bg-amber-100 text-amber-900",
    };

    private static string OptionColor(ReviewedOption option) => option switch
    {
        { IsCorrect: true } => "border-emerald-300 bg-emerald-50 text-emerald-950",
        { IsSelected: true } => "border-red-300 bg-red-50 text-red-950",
        _ => "border-slate-200 text-slate-700",
    };

    private static string? OptionNote(ReviewedOption option) => option switch
    {
        { IsCorrect: true, IsSelected: true } => "Вашият отговор, верен",
        { IsCorrect: true } => "Верен отговор",
        { IsSelected: true } => "Вашият отговор",
        _ => null,
    };
}
