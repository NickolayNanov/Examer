using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Common;
using OnlineExamer.Domain;

namespace OnlineExamer.Application.Subjects;

public sealed record SubjectSummary(int Id, string Name, string Slug, int ExamCount);

public interface ISubjectService
{
    /// <summary>All subjects by name. The count leaves out exams that have no questions.</summary>
    Task<IReadOnlyList<SubjectSummary>> ListAsync(CancellationToken cancellationToken = default);

    Task<SubjectSummary?> FindAsync(string slug, CancellationToken cancellationToken = default);

    Task<Result> CreateAsync(string name, CancellationToken cancellationToken = default);
}

internal sealed class SubjectService(IExamerDbContextFactory contextFactory, ICurrentUser currentUser) : ISubjectService
{
    public async Task<IReadOnlyList<SubjectSummary>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var context = await contextFactory.CreateAsync(cancellationToken);
        return await Summaries(context.Subjects.OrderBy(subject => subject.Name)).ToListAsync(cancellationToken);
    }

    public async Task<SubjectSummary?> FindAsync(string slug, CancellationToken cancellationToken = default)
    {
        slug = slug.ToLowerInvariant();
        await using var context = await contextFactory.CreateAsync(cancellationToken);
        return await Summaries(context.Subjects.Where(subject => subject.Slug == slug)).SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<Result> CreateAsync(string name, CancellationToken cancellationToken = default)
    {
        await currentUser.RequireAdminAsync();

        name = name.Trim();
        var slug = SlugGenerator.Create(name);
        if (slug.Length == 0 || name.Length > Subject.NameMaxLength)
        {
            return Result.Failure($"Името трябва да съдържа букви или цифри и да е до {Subject.NameMaxLength} символа.");
        }

        await using var context = await contextFactory.CreateAsync(cancellationToken);
        var lowerName = name.ToLowerInvariant();
        if (await context.Subjects.AnyAsync(subject => subject.Name.ToLower() == lowerName || subject.Slug == slug, cancellationToken))
        {
            return Result.Failure("Вече има такъв предмет.");
        }

        context.Subjects.Add(new Subject(name, slug));
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            // Another admin added the same subject between the check and the save.
            return Result.Failure("Вече има такъв предмет.");
        }

        return Result.Success;
    }

    private static IQueryable<SubjectSummary> Summaries(IQueryable<Subject> subjects) =>
        subjects.AsNoTracking().Select(subject => new SubjectSummary(
            subject.Id, subject.Name, subject.Slug, subject.Exams.Count(exam => exam.Questions.Any())));
}
