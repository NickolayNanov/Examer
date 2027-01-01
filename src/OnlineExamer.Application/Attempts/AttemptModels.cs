using OnlineExamer.Domain;

namespace OnlineExamer.Application.Attempts;

/// <summary>An exam as a student solves it. It must never say which options are correct.</summary>
public sealed record OpenAttempt(int Id, string SubjectName, string ExamLabel, IReadOnlyList<OpenQuestion> Questions);

/// <param name="Number">The number shown to the student, or null for a reading text.</param>
public sealed record OpenQuestion(
    int Id, int? Number, QuestionType Type, string Text, int Points, string? ImageUrl,
    IReadOnlyList<OpenOption> Options, IReadOnlyList<int> SelectedOptionIds,
    IReadOnlyList<TextBox> Boxes);

/// <summary>A place to write in, for one part of an open question.</summary>
/// <param name="IsShort">The site checks it, so the answer is a few words.</param>
/// <param name="IsList">Several answers are expected.</param>
public sealed record TextBox(string Label, string Text, bool IsShort, bool IsList);

public sealed record OpenOption(int Id, string Text);

public sealed record AttemptSummary(
    int Id, string SubjectName, string SubjectSlug, string ExamLabel, string ExamSlug, DateTime SubmittedAt, int Score, int MaxScore,
    int WaitingCount, int SelfAssessedPoints)
{
    public int Percentage => MaxScore == 0 ? 0 : (int)Math.Round(100.0 * Score / MaxScore, MidpointRounding.AwayFromZero);
}

/// <param name="Previous">The student's five latest earlier attempts in the same subject.</param>
public sealed record AttemptResult(AttemptSummary Attempt, IReadOnlyList<AttemptSummary> Previous);

public enum QuestionOutcome
{
    NotScored,
    Correct,
    Partial,
    Wrong,
    Unanswered,

    /// <summary>The student has to compare the answer with the official one.</summary>
    Waiting,
}

public sealed record AttemptReview(AttemptSummary Attempt, IReadOnlyList<ReviewedQuestion> Questions);

public sealed record ReviewedQuestion(
    int Id, int? Number, QuestionType Type, string Text, int Points, string? ImageUrl,
    QuestionOutcome Outcome, IReadOnlyList<ReviewedOption> Options, ReviewedText? Written);

/// <param name="Solution">The official answer, unless it is only a picture.</param>
/// <param name="Points">Null while nobody gave points.</param>
public sealed record ReviewedText(
    IReadOnlyList<TextBox> Boxes, string? Solution, string? SolutionImageUrl, int? Points, bool IsSelfAssessed);

public sealed record ReviewedOption(string Text, bool IsCorrect, bool IsSelected);

