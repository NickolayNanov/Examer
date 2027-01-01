using OnlineExamer.Application.Exams.Models;
using OnlineExamer.Domain;

namespace OnlineExamer.Application.Exams;

/// <summary>The rules for a question, shared by the form and the Excel import.</summary>
public static class QuestionDraftValidator
{
    /// <summary>The pictures that come with the site.</summary>
    public const string SitePictures = "/exam-images/";

    public static IReadOnlyList<string> Validate(QuestionDraft draft)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(draft.Text))
        {
            errors.Add("Въпросът няма текст.");
        }

        if (!string.IsNullOrWhiteSpace(draft.ImageUrl) && !IsWebAddress(draft.ImageUrl))
        {
            errors.Add("Адресът на снимката трябва да започва с https://.");
        }

        if (draft.Type == QuestionType.Open)
        {
            errors.AddRange(ValidateOpen(draft));
        }

        if (draft.Type is not (QuestionType.SingleChoice or QuestionType.MultipleChoice))
        {
            return errors;
        }

        if (draft.Points is < 1 or > Question.MaxPoints)
        {
            errors.Add($"Точките трябва да са между 1 и {Question.MaxPoints}.");
        }

        if (draft.Options.Count < Question.MinOptions)
        {
            errors.Add($"Въпросът трябва да има поне {Question.MinOptions} отговора.");
        }

        if (draft.Options.Any(option => string.IsNullOrWhiteSpace(option.Text)))
        {
            errors.Add("Има отговор без текст.");
        }

        var correct = draft.Options.Count(option => option.IsCorrect);
        if (draft.Type == QuestionType.SingleChoice && correct != 1)
        {
            errors.Add("Изберете точно един верен отговор.");
        }
        else if (draft.Type == QuestionType.MultipleChoice && correct == 0)
        {
            errors.Add("Изберете поне един верен отговор.");
        }

        return errors;
    }

    private static IEnumerable<string> ValidateOpen(QuestionDraft draft)
    {
        var hasAnswer = !string.IsNullOrWhiteSpace(draft.Solution) || !string.IsNullOrWhiteSpace(draft.SolutionImageUrl)
            || AnswerKey.Parse(draft.AnswerKey).CanCheck;
        if (!string.IsNullOrWhiteSpace(draft.SolutionImageUrl) && !IsWebAddress(draft.SolutionImageUrl))
        {
            yield return "Адресът на снимката на отговора трябва да започва с https://.";
        }

        if (draft.Points is < 0 or > Question.MaxOpenPoints || (draft.Points == 0 && hasAnswer))
        {
            yield return $"Точките на въпрос със свободен отговор трябва да са между 1 и {Question.MaxOpenPoints}.";
        }
        else if (draft.Points > 0 && !hasAnswer)
        {
            yield return "Въпрос със свободен отговор и точки трябва да има верен отговор.";
        }
    }

    internal static Question ToQuestion(QuestionDraft draft) => draft.Type switch
    {
        QuestionType.Open when draft.Points > 0 => Question.Open(
            draft.Text, draft.Points, draft.AnswerKey, draft.Solution, draft.SolutionImageUrl, draft.ImageUrl),
        QuestionType.Open => Question.Open(draft.Text, draft.ImageUrl),
        QuestionType.ReadingText => Question.ReadingText(draft.Text, draft.ImageUrl),
        _ => Question.Choice(
            draft.Type, draft.Text, draft.Points, [.. draft.Options.Select(option => (option.Text, option.IsCorrect))], draft.ImageUrl),
    };

    private static bool IsWebAddress(string value) =>
        value.Trim().Length <= Question.ImageUrlMaxLength
        && (value.Trim().StartsWith(SitePictures, StringComparison.Ordinal) || Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps);
}
