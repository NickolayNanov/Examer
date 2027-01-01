using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Common;
using OnlineExamer.Domain;

namespace OnlineExamer.Application.Exams;

public interface IExamAdminService
{
    Task<IReadOnlyList<ExamSummary>> ListAsync(CancellationToken cancellationToken = default);

    Task<Result> CreateAsync(ExamDraft draft, CancellationToken cancellationToken = default);

    /// <summary>Deletes the exam with its questions and every student's attempts at it.</summary>
    Task<Result> DeleteAsync(int examId, CancellationToken cancellationToken = default);

    Task<ImportResult> ImportAsync(Stream workbook, string fileName, bool replaceExisting, CancellationToken cancellationToken = default);
}

internal sealed class ExamAdminService(
    IExamerDbContextFactory contextFactory, IExamWorkbookReader reader, ICurrentUser currentUser, TimeProvider timeProvider)
    : IExamAdminService
{
    public async Task<IReadOnlyList<ExamSummary>> ListAsync(CancellationToken cancellationToken = default)
    {
        await currentUser.RequireAdminAsync();
        await using var context = await contextFactory.CreateAsync(cancellationToken);
        return await context.Exams
            .OrderBy(exam => exam.Subject.Name)
            .ThenByDescending(exam => exam.Year)
            .ThenBy(exam => exam.Slug)
            .ToSummaries()
            .ToListAsync(cancellationToken);
    }

    public async Task<Result> CreateAsync(ExamDraft draft, CancellationToken cancellationToken = default)
    {
        await currentUser.RequireAdminAsync();

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (!Exam.IsValidYear(draft.Year, now))
        {
            return Result.Failure($"Годината трябва да е между {Exam.MinYear} и {now.Year}.");
        }

        if (draft.Questions.Count == 0)
        {
            return Result.Failure("Добавете поне един въпрос.");
        }

        for (var i = 0; i < draft.Questions.Count; i++)
        {
            if (QuestionDraftValidator.Validate(draft.Questions[i]) is [var error, ..])
            {
                return Result.Failure($"Въпрос {i + 1}: {error}");
            }
        }

        await using var context = await contextFactory.CreateAsync(cancellationToken);
        var subject = await context.Subjects.SingleOrDefaultAsync(subject => subject.Id == draft.SubjectId, cancellationToken);
        if (subject is null)
        {
            return Result.Failure("Изберете предмет.");
        }

        var exists = Result.Failure($"Вече има изпит по {subject.Name} за {draft.Year} г.");
        var exam = ExamFactory.Create(subject, draft.Year, "", draft.Questions, now);
        if (await context.Exams.AnyAsync(other => other.SubjectId == subject.Id && other.Slug == exam.Slug, cancellationToken))
        {
            return exists;
        }

        context.Exams.Add(exam);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            return exists;
        }

        return Result.Success;
    }

    public async Task<Result> DeleteAsync(int examId, CancellationToken cancellationToken = default)
    {
        await currentUser.RequireAdminAsync();
        await using var context = await contextFactory.CreateAsync(cancellationToken);
        var deleted = await context.Exams.Where(exam => exam.Id == examId).ExecuteDeleteAsync(cancellationToken);
        return deleted == 1 ? Result.Success : Result.Failure("Изпитът вече не съществува.");
    }

    public async Task<ImportResult> ImportAsync(
        Stream workbook, string fileName, bool replaceExisting, CancellationToken cancellationToken = default)
    {
        await currentUser.RequireAdminAsync();

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (!ExamFileName.TryParse(fileName, out var subjectName, out var year, out var edition) || !Exam.IsValidYear(year, now))
        {
            return ImportResult.Failure(
                $"Името на файла трябва да е „Предмет_Година.xlsx“, например „География_2019.xlsx“ или „География_2019_август.xlsx“, с година от {Exam.MinYear} до {now.Year}.");
        }

        await using var context = await contextFactory.CreateAsync(cancellationToken);
        var lowerName = subjectName.ToLowerInvariant();
        var subject = await context.Subjects.SingleOrDefaultAsync(subject => subject.Name.ToLower() == lowerName, cancellationToken);
        if (subject is null)
        {
            return ImportResult.Failure($"Няма предмет „{subjectName}“. Първо го добавете.");
        }

        var content = reader.Read(workbook);
        if (content.Errors.Count > 0)
        {
            return ImportResult.Failure(content.Errors);
        }

        if (content.Questions.Count == 0)
        {
            return ImportResult.Failure("Във файла няма въпроси.");
        }

        var exam = ExamFactory.Create(subject, year, edition, content.Questions, now);
        var label = Exam.Label(exam.Year, exam.Edition);
        var existingId = await context.Exams
            .Where(other => other.SubjectId == subject.Id && other.Slug == exam.Slug)
            .Select(other => (int?)other.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (existingId is not null && !replaceExisting)
        {
            return new ImportResult(ImportStatus.ExamExists, subject.Name, label, content.Questions.Count);
        }

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (existingId is not null)
        {
            await context.Exams.Where(existing => existing.Id == existingId).ExecuteDeleteAsync(cancellationToken);
        }

        context.Exams.Add(exam);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            // Another import created the same exam in the meantime.
            return new ImportResult(ImportStatus.ExamExists, subject.Name, label, content.Questions.Count);
        }

        await transaction.CommitAsync(cancellationToken);
        return new ImportResult(ImportStatus.Imported, subject.Name, label, content.Questions.Count);
    }
}
