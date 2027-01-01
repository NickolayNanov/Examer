using OnlineExamer.Application.Exams;
using OnlineExamer.Domain;

namespace OnlineExamer.Web.Features.Admin;

/// <summary>A question while an admin is editing it.</summary>
public sealed class QuestionFormModel
{
    public const int OptionCount = 4;

    public QuestionType Type { get; set; } = QuestionType.SingleChoice;

    public string? Text { get; set; }

    public int Points { get; set; } = 1;

    public string? ImageUrl { get; set; }

    public string? AnswerKey { get; set; }

    public string? Solution { get; set; }

    public string? SolutionImageUrl { get; set; }

    public List<OptionFormModel> Options { get; init; } = [.. Enumerable.Range(0, OptionCount).Select(_ => new OptionFormModel())];

    public bool HasOptions => Type is QuestionType.SingleChoice or QuestionType.MultipleChoice;

    public static QuestionFormModel From(QuestionDraft draft)
    {
        var model = new QuestionFormModel
        {
            Type = draft.Type, Text = draft.Text, Points = draft.Type == QuestionType.Open ? draft.Points : Math.Max(1, draft.Points), ImageUrl = draft.ImageUrl,
            AnswerKey = draft.AnswerKey, Solution = draft.Solution, SolutionImageUrl = draft.SolutionImageUrl,
        };
        for (var i = 0; i < draft.Options.Count; i++)
        {
            model.Options[i].Text = draft.Options[i].Text;
            model.Options[i].IsCorrect = draft.Options[i].IsCorrect;
        }

        return model;
    }

    /// <summary>Empty answers at the end are left out, so a question can have fewer than four.</summary>
    public QuestionDraft ToDraft()
    {
        var last = Options.FindLastIndex(option => !string.IsNullOrWhiteSpace(option.Text) || option.IsCorrect);
        return new QuestionDraft(
            Type,
            Text?.Trim() ?? "",
            Type == QuestionType.ReadingText ? 0 : Points,
            HasOptions ? [.. Options.Take(last + 1).Select(option => new OptionDraft(option.Text?.Trim() ?? "", option.IsCorrect))] : [],
            Clean(ImageUrl),
            Type == QuestionType.Open ? Clean(AnswerKey) : null,
            Type == QuestionType.Open ? Clean(Solution) : null,
            Type == QuestionType.Open ? Clean(SolutionImageUrl) : null);
    }

    public void SetCorrect(OptionFormModel option, bool isCorrect)
    {
        if (Type == QuestionType.SingleChoice)
        {
            Options.ForEach(other => other.IsCorrect = false);
        }

        option.IsCorrect = isCorrect;
    }

    public void SetType(QuestionType type)
    {
        Type = type;
        Points = type == QuestionType.Open ? 0 : Math.Max(1, Points);

        if (type == QuestionType.SingleChoice && Options.Count(option => option.IsCorrect) > 1)
        {
            Options.ForEach(option => option.IsCorrect = false);
        }
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

public sealed class OptionFormModel
{
    public string? Text { get; set; }

    public bool IsCorrect { get; set; }
}
