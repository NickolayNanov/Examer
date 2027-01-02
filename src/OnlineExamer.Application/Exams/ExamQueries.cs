using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Exams.Models;
using OnlineExamer.Domain;

namespace OnlineExamer.Application.Exams;

internal static class ExamQueries
{
    public static IQueryable<ExamSummary> ToSummaries(this IQueryable<Exam> exams) =>
        exams.AsNoTracking().Select(exam => new ExamSummary(
            exam.Id,
            exam.Subject.Name,
            exam.Subject.Slug,
            exam.Year,
            exam.Edition,
            exam.Slug,
            exam.Questions.Count(question => question.Type != QuestionType.ReadingText),
            exam.Attempts.Count(attempt => attempt.SubmittedAt != null),
            exam.CreatedAt));
}
