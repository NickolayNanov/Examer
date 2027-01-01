using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Common;
using OnlineExamer.Domain;

namespace OnlineExamer.Application.Exams;

public interface IExamCatalogService
{
    /// <summary>The exams of a subject that have questions, newest first.</summary>
    Task<IReadOnlyList<ExamSummary>> ListBySubjectAsync(string subjectSlug, CancellationToken cancellationToken = default);

    /// <summary>All exams that have questions.</summary>
    Task<IReadOnlyList<ExamSummary>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>The public description of an exam. Null when there is no such exam.</summary>
    Task<ExamPreview?> FindPreviewAsync(string subjectSlug, string examSlug, CancellationToken cancellationToken = default);
}

internal sealed class ExamCatalogService(IExamerDbContextFactory contextFactory) : IExamCatalogService
{
    private const int SampleCount = 3;

    public async Task<IReadOnlyList<ExamSummary>> ListBySubjectAsync(string subjectSlug, CancellationToken cancellationToken = default)
    {
        subjectSlug = subjectSlug.ToLowerInvariant();
        await using var context = await contextFactory.CreateAsync(cancellationToken);
        return await context.Exams
            .Where(exam => exam.Subject.Slug == subjectSlug && exam.Questions.Any())
            .OrderByDescending(exam => exam.Year)
            .ThenBy(exam => exam.Slug)
            .ToSummaries()
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ExamSummary>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateAsync(cancellationToken);
        return await context.Exams
            .Where(exam => exam.Questions.Any())
            .OrderBy(exam => exam.Subject.Slug)
            .ThenByDescending(exam => exam.Year)
            .ThenBy(exam => exam.Slug)
            .ToSummaries()
            .ToListAsync(cancellationToken);
    }

    public async Task<ExamPreview?> FindPreviewAsync(string subjectSlug, string examSlug, CancellationToken cancellationToken = default)
    {
        var exams = await ListBySubjectAsync(subjectSlug, cancellationToken);
        if (exams.FirstOrDefault(exam => exam.Slug == examSlug.ToLowerInvariant()) is not { } exam)
        {
            return null;
        }

        await using var context = await contextFactory.CreateAsync(cancellationToken);
        var questions = context.Exams
            .Where(other => other.Id == exam.Id)
            .SelectMany(other => other.Questions);
        var maxScore = await questions.SumAsync(question => question.Points, cancellationToken);
        var samples = await questions
            .Where(question => question.Options.Any())
            .OrderBy(question => question.Number)
            .Take(SampleCount)
            .Select(question => new SampleQuestion(
                question.Id,
                question.Text,
                question.ImageUrl,
                question.Options.OrderBy(option => option.Position).Select(option => option.Text).ToList()))
            .ToListAsync(cancellationToken);
        return new ExamPreview(exam, maxScore, samples, [.. exams.Where(other => other.Id != exam.Id)]);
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
            exam.Edition,
            exam.Slug,
            exam.Questions.Count(question => question.Type != QuestionType.ReadingText),
            exam.Attempts.Count(attempt => attempt.SubmittedAt != null),
            exam.CreatedAt));
}
