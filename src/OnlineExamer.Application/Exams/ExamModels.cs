using OnlineExamer.Domain;

namespace OnlineExamer.Application.Exams;

public sealed record ExamSummary(
    int Id, string SubjectName, string SubjectSlug, int Year, string Edition, string Slug,
    int QuestionCount, int AttemptCount, DateTime CreatedAt)
{
    /// <summary>The year and edition, such as "2019 г., август".</summary>
    public string Label => Exam.Label(Year, Edition);
}

/// <summary>What anyone can see about an exam. It must never say which options are correct.</summary>
public sealed record ExamPreview(
    ExamSummary Exam, int MaxScore, IReadOnlyList<SampleQuestion> Samples, IReadOnlyList<ExamSummary> Others);

public sealed record SampleQuestion(int Id, string Text, string? ImageUrl, IReadOnlyList<string> Options);

public sealed record ExamDraft(int SubjectId, int Year, IReadOnlyList<QuestionDraft> Questions);

public sealed record QuestionDraft(
    QuestionType Type, string Text, int Points, IReadOnlyList<OptionDraft> Options, string? ImageUrl = null,
    string? AnswerKey = null, string? Solution = null, string? SolutionImageUrl = null);

public sealed record OptionDraft(string Text, bool IsCorrect);

public enum ImportStatus
{
    Imported,
    ExamExists,
    Failed,
}

public sealed record ImportResult(
    ImportStatus Status, string SubjectName = "", string Label = "", int QuestionCount = 0, IReadOnlyList<string>? Errors = null)
{
    public static ImportResult Failure(params IReadOnlyList<string> errors) => new(ImportStatus.Failed, Errors: errors);
}
