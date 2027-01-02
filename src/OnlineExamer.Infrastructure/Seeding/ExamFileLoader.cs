using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnlineExamer.Application.Exams;
using OnlineExamer.Domain;
using OnlineExamer.Infrastructure.Persistence;

namespace OnlineExamer.Infrastructure.Seeding;

/// <summary>Loads the past exams from a folder of Excel files. The files are not part of the app.</summary>
public sealed class ExamFileLoader(
    ExamerDbContext context,
    IExamWorkbookReader reader,
    IOptions<ExamFilesOptions> options,
    IHostEnvironment environment,
    TimeProvider timeProvider,
    ILogger<ExamFileLoader> logger)
{
    private static readonly string[] Subjects =
    [
        "Български език", "Математика", "История", "География", "Биология", "Химия", "Физика", "Философия", "Психология",
        "Английски език", "Немски език", "Френски език", "Испански език", "Италиански език", "Руски език",
        "Информатика", "Информационни технологии", "Предприемачество", "Музика", "Изобразително изкуство",
    ];

    /// <summary>
    /// Loads the exam files that are new or changed since the last start. The first start loads hundreds of them. An exam
    /// that an admin deleted or replaced is left alone.
    /// </summary>
    public async Task LoadChangedAsync(CancellationToken cancellationToken)
    {
        if (options.Value.Path is not { Length: > 0 } path)
        {
            return;
        }

        var folder = Path.GetFullPath(path, environment.ContentRootPath);
        var known = await context.Set<SeededExam>().AsNoTracking().ToDictionaryAsync(seeded => seeded.FileName, cancellationToken);
        var files = Directory.EnumerateFiles(folder, "*.xlsx")
            .Where(file => !Path.GetFileName(file).StartsWith("~$", StringComparison.Ordinal)) // Excel makes these while a file is open.
            .Select(file => (Path: file, Name: NameOf(file), Hash: Hash(file)))
            .Where(file => known.GetValueOrDefault(file.Name)?.ContentHash != file.Hash)
            .OrderBy(file => file.Name, StringComparer.Ordinal)
            .ToList();
        if (files.Count == 0)
        {
            return;
        }

        logger.LogInformation("Loading {Count} new or changed exams. This happens once.", files.Count);
        var subjects = await AddMissingSubjectsAsync(cancellationToken);
        var existing = (await context.Exams.Select(exam => new { exam.Id, exam.SubjectId, exam.Slug }).ToListAsync(cancellationToken))
            .ToDictionary(exam => (exam.SubjectId, exam.Slug), exam => exam.Id);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        foreach (var batch in files.Chunk(40))
        {
            // Reading the files takes longer than saving them, so that part runs in parallel.
            var exams = batch.AsParallel().AsOrdered().Select(file => Read(file.Path, subjects, now)).ToList();
            context.AttachRange(subjects.Values);

            // The exams and the links to their files are saved in two steps. One without the other would look like an exam
            // that an admin deleted.
            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

            var loaded = new List<LoadedExam>();
            foreach (var (file, exam) in batch.Zip(exams))
            {
                var isKnown = known.TryGetValue(file.Name, out var seeded);
                seeded ??= new SeededExam { FileName = file.Name };

                // Databases from before the site kept the link find the exam by its address.
                var isLinked = seeded.ExamId is not null;
                var id = seeded.ExamId
                    ?? (seeded.ContentHash.Length == 0 && existing.TryGetValue((exam.SubjectId, exam.Slug), out var found) ? found : null);
                seeded.ContentHash = file.Hash;
                seeded.ExamId = id;
                context.Entry(seeded).State = isKnown ? EntityState.Modified : EntityState.Added;
                if (!isKnown && id is null)
                {
                    context.Exams.Add(exam);
                }

                loaded.Add(new LoadedExam(seeded, exam, isKnown, isLinked));
            }

            await UpdateAsync(loaded, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            foreach (var (seeded, exam, _, _) in loaded)
            {
                if (exam.Id > 0)
                {
                    seeded.ExamId = exam.Id;
                }
            }

            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            context.ChangeTracker.Clear();
        }
    }

    private async Task UpdateAsync(List<LoadedExam> files, CancellationToken cancellationToken)
    {
        var newer = files.Where(file => file.Seeded.ExamId is not null).ToDictionary(file => file.Seeded.ExamId!.Value, file => file);
        if (newer.Count == 0)
        {
            return;
        }

        // Updating the rows locks them, so nobody can submit or assess an attempt during the update.
        await context.Attempts
            .Where(attempt => newer.Keys.Contains(attempt.ExamId))
            .ExecuteUpdateAsync(update => update.SetProperty(attempt => attempt.Score, attempt => attempt.Score), cancellationToken);
        var exams = await context.Exams
            .Where(exam => newer.Keys.Contains(exam.Id))
            .Include(exam => exam.Questions)
            .ThenInclude(question => question.Options)
            .Include(exam => exam.Attempts.Where(attempt => attempt.SubmittedAt != null || attempt.Texts.Count > 0))
            .ThenInclude(attempt => attempt.Texts)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
        foreach (var exam in exams)
        {
            var (seeded, source, isKnown, isLinked) = newer[exam.Id];
            if (!isLinked && !(SeedFingerprint.IsSeed(exam, isKnown ? source : null) && exam.TryUpdate(source)))
            {
                logger.LogInformation("Exam {ExamId} is not the one from {FileName}, so it stays as it is.", exam.Id, seeded.FileName);
                seeded.ExamId = null;
            }
            else if (isLinked && !exam.TryUpdate(source))
            {
                logger.LogWarning("Exam {ExamId} differs from {FileName}, so it was not updated.", exam.Id, seeded.FileName);
            }
        }
    }

    /// <summary>A Mac can store й as two characters. The database has it as one.</summary>
    private static string NameOf(string path) => Path.GetFileName(path).Normalize();

    private static string Hash(string path)
    {
        using var workbook = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(workbook));
    }

    private async Task<Dictionary<string, Subject>> AddMissingSubjectsAsync(CancellationToken cancellationToken)
    {
        var subjects = await context.Subjects.ToDictionaryAsync(subject => subject.Slug, cancellationToken);
        foreach (var subject in Subjects.Select(name => new Subject(name)).Where(subject => !subjects.ContainsKey(subject.Slug)))
        {
            subjects.Add(subject.Slug, context.Subjects.Add(subject).Entity);
        }

        await context.SaveChangesAsync(cancellationToken);
        context.ChangeTracker.Clear();
        return subjects;
    }

    private Exam Read(string path, Dictionary<string, Subject> subjects, DateTime now)
    {
        var file = NameOf(path);
        using var workbook = File.OpenRead(path);
        var content = reader.Read(workbook);
        if (content.Errors.Count > 0 || !ExamFileName.TryParse(file, out var subject, out var year, out var edition))
        {
            throw new InvalidOperationException($"Could not load {file}: {string.Join(" ", content.Errors)}");
        }

        return ExamFactory.Create(subjects[SlugGenerator.Create(subject)], year, edition, content.Questions, now);
    }
}
