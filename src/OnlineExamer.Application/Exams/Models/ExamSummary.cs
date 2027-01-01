using OnlineExamer.Domain;

namespace OnlineExamer.Application.Exams.Models;

public sealed record ExamSummary(
    int Id, string SubjectName, string SubjectSlug, int Year, string Edition, string Slug,
    int QuestionCount, int AttemptCount, DateTime CreatedAt)
{
    /// <summary>The year and edition, such as "2019 г., август".</summary>
    public string Label => Exam.Label(Year, Edition);
}
