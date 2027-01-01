using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Common;
using OnlineExamer.Domain;

namespace OnlineExamer.Application.Exams;

public interface IExamCatalogService
{
    /// <summary>The exams of a subject that have questions, newest first.</summary>
    Task<IReadOnlyList<ExamSummary>> ListBySubjectAsync(string subjectSlug, CancellationToken cancellationToken = default);
}

internal sealed class ExamCatalogService(IExamerDbContextFactory contextFactory) : IExamCatalogService
{
    public async Task<IReadOnlyList<ExamSummary>> ListBySubjectAsync(string subjectSlug, CancellationToken cancellationToken = default)
    {
        subjectSlug = subjectSlug.ToLowerInvariant();
        await using var context = await contextFactory.CreateAsync(cancellationToken);
        return await context.Exams
            .Where(exam => exam.Subject.Slug == subjectSlug && exam.Questions.Any())
            .OrderByDescending(exam => exam.Year)
            .ToSummaries()
            .ToListAsync(cancellationToken);
    }
}

internal static class ExamQueries
{
    public static IQueryable<ExamSummary> ToSummaries(this IQueryable<Exam> exams) =>
        exams.AsNoTracking().Select(exam => new ExamSummary(
            exam.Id,
            exam.Subject.Name,
            exam.Subject.Slug,
            exam.Year,
            exam.Questions.Count(question => question.Type != QuestionType.ReadingText),
            exam.Attempts.Count(attempt => attempt.SubmittedAt != null)));
}
