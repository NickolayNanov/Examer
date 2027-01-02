using System.Linq.Expressions;
using OnlineExamer.Application.Attempts.Models;
using OnlineExamer.Domain;

namespace OnlineExamer.Application.Attempts;

/// <summary>Turns attempts and their questions into what the pages show.</summary>
internal static class AttemptMapping
{
    public static readonly Expression<Func<Attempt, AttemptSummary>> ToSummary = attempt => new AttemptSummary(
        attempt.Id, attempt.Exam.Subject.Name, attempt.Exam.Subject.Slug,
        Exam.Label(attempt.Exam.Year, attempt.Exam.Edition), attempt.Exam.Slug,
        attempt.SubmittedAt!.Value, attempt.Score, attempt.MaxScore,
        attempt.Texts.Count(text => text.Points == null),
        attempt.Texts.Where(text => text.IsSelfAssessed).Sum(text => text.Points ?? 0));

    public static ReviewedQuestion Review(Question question, int? number, HashSet<int> selected, AttemptText? text)
    {
        var outcome = question.Points == 0 ? QuestionOutcome.NotScored
            : question.IsText ? OutcomeOf(question, text)
            : selected.Count == 0 ? QuestionOutcome.Unanswered
            : question.Score(selected) > 0 ? QuestionOutcome.Correct
            : QuestionOutcome.Wrong;
        return new ReviewedQuestion(
            question.Id, number, question.Type, question.Text, question.Points, question.ImageUrl, outcome,
            [.. InOrder(question.Options).Select(option => new ReviewedOption(option.Text, option.IsCorrect, selected.Contains(option.Id)))],
            question.IsText
                ? new ReviewedText(
                    Boxes(question, text),
                    question.Solution ?? (question.SolutionImageUrl is null ? question.ParseKey().Describe() : null),
                    question.SolutionImageUrl, text?.Points, text?.IsSelfAssessed ?? false)
                : null);
    }

    private static QuestionOutcome OutcomeOf(Question question, AttemptText? text) =>
        text is null ? QuestionOutcome.Unanswered
        : text.Points is null ? QuestionOutcome.Waiting
        : text.Points == 0 ? QuestionOutcome.Wrong
        : text.Points == question.Points ? QuestionOutcome.Correct
        : QuestionOutcome.Partial;

    public static IReadOnlyList<TextBox> Boxes(Question question, AttemptText? text)
    {
        if (!question.IsText)
        {
            return [];
        }

        var key = question.ParseKey();
        return [.. key.Parts.Select((part, index) => new TextBox(
            part.Label, text?.Parts.ElementAtOrDefault(index) ?? "", key.CanCheck, part.Items.Count > 1))];
    }

    /// <summary>Reading texts are not questions, so they don't get a number.</summary>
    public static IEnumerable<(Question Question, int? Number)> Numbered(Exam exam)
    {
        var number = 0;
        foreach (var question in exam.Questions.OrderBy(question => question.Number))
        {
            yield return (question, question.Type == QuestionType.ReadingText ? null : ++number);
        }
    }

    public static IEnumerable<AnswerOption> InOrder(IEnumerable<AnswerOption> options) => options.OrderBy(option => option.Position);
}
