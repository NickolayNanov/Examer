using System.Reflection;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OnlineExamer.Application.Common;
using OnlineExamer.Application.Exams;
using OnlineExamer.Domain;
using OnlineExamer.Infrastructure.Identity;
using OnlineExamer.Infrastructure.Persistence;

namespace OnlineExamer.Infrastructure.Seeding;

/// <summary>Brings the database up to date at startup and fills a new one.</summary>
public sealed class DatabaseInitializer(
    ExamerDbContext context,
    RoleManager<IdentityRole> roleManager,
    UserManager<ApplicationUser> userManager,
    IExamWorkbookReader reader,
    TimeProvider timeProvider,
    ILogger<DatabaseInitializer> logger)
{
    private static readonly string[] Subjects =
    [
        "Български език", "Математика", "История", "География", "Биология", "Химия", "Физика", "Философия", "Психология",
        "Английски език", "Немски език", "Френски език", "Испански език", "Италиански език", "Руски език",
        "Информатика", "Информационни технологии", "Предприемачество", "Музика", "Изобразително изкуство",
    ];

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await context.Database.MigrateAsync(cancellationToken);
        await SeedRolesAndAdminAsync();

        await LoadChangedExamsAsync(cancellationToken);
    }

    private async Task SeedRolesAndAdminAsync()
    {
        foreach (var role in new[] { Roles.Admin, Roles.User })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                ThrowIfFailed(await roleManager.CreateAsync(new IdentityRole(role)));
            }
        }

        if (!await userManager.Users.AnyAsync())
        {
            var admin = new ApplicationUser { UserName = "admin", Email = "nickolaynanov17@gmail.com" };
            ThrowIfFailed(await userManager.CreateAsync(admin, "fr3s7ed23"));
            ThrowIfFailed(await userManager.AddToRoleAsync(admin, Roles.Admin));
        }
    }

    /// <summary>
    /// Loads the exam files that are new or changed since the last start. The first start loads hundreds of them. An exam
    /// that an admin deleted or replaced is left alone.
    /// </summary>
    private async Task LoadChangedExamsAsync(CancellationToken cancellationToken)
    {
        var assembly = typeof(DatabaseInitializer).Assembly;
        var known = await context.Set<SeededExam>().AsNoTracking().ToDictionaryAsync(seeded => seeded.FileName, cancellationToken);
        var files = assembly.GetManifestResourceNames()
            .Where(name => name.EndsWith(".xlsx", StringComparison.Ordinal))
            .Select(name => (Name: name, Hash: Hash(assembly, name)))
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
            var exams = batch.AsParallel().AsOrdered().Select(file => Read(assembly, file.Name, subjects, now)).ToList();
            context.AttachRange(subjects.Values);

            var loaded = new List<(SeededExam Seeded, Exam Exam)>();
            foreach (var (file, exam) in batch.Zip(exams))
            {
                var isKnown = known.TryGetValue(file.Name, out var seeded);
                seeded ??= new SeededExam { FileName = file.Name };

                // Databases from before the site kept the link find the exam by its address.
                var id = seeded.ExamId
                    ?? (seeded.ContentHash.Length == 0 && existing.TryGetValue((exam.SubjectId, exam.Slug), out var found) ? found : null);
                seeded.ContentHash = file.Hash;
                seeded.ExamId = id;
                context.Entry(seeded).State = isKnown ? EntityState.Modified : EntityState.Added;
                if (!isKnown && id is null)
                {
                    context.Exams.Add(exam);
                }

                loaded.Add((seeded, exam));
            }

            await UpdateAsync(loaded, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);

            foreach (var (seeded, exam) in loaded)
            {
                if (exam.Id > 0)
                {
                    seeded.ExamId = exam.Id;
                }
            }

            await context.SaveChangesAsync(cancellationToken);
            context.ChangeTracker.Clear();
        }
    }

    private async Task UpdateAsync(List<(SeededExam Seeded, Exam Exam)> files, CancellationToken cancellationToken)
    {
        var newer = files.Where(file => file.Seeded.ExamId is not null).ToDictionary(file => file.Seeded.ExamId!.Value, file => file);
        if (newer.Count == 0)
        {
            return;
        }

        var exams = await context.Exams
            .Where(exam => newer.Keys.Contains(exam.Id))
            .Include(exam => exam.Questions)
            .ThenInclude(question => question.Options)
            .AsSplitQuery()
            .ToListAsync(cancellationToken);
        var withTexts = await context.Exams
            .Where(exam => newer.Keys.Contains(exam.Id) && exam.Attempts.Any(attempt => attempt.Texts.Count > 0))
            .Select(exam => exam.Id)
            .ToHashSetAsync(cancellationToken);
        foreach (var exam in exams)
        {
            var (seeded, source) = newer[exam.Id];
            if (!exam.TryUpdate(source, withTexts.Contains(exam.Id)))
            {
                logger.LogWarning("Exam {ExamId} differs from {FileName}, so it was not updated.", exam.Id, seeded.FileName);
            }
        }
    }

    private static string Hash(Assembly assembly, string file)
    {
        using var workbook = assembly.GetManifestResourceStream(file)!;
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

    private Exam Read(Assembly assembly, string file, Dictionary<string, Subject> subjects, DateTime now)
    {
        using var workbook = assembly.GetManifestResourceStream(file)!;
        var content = reader.Read(workbook);
        if (content.Errors.Count > 0 || !ExamFileName.TryParse(file, out var subject, out var year, out var edition))
        {
            throw new InvalidOperationException($"Could not load {file}: {string.Join(" ", content.Errors)}");
        }

        return ExamFactory.Create(subjects[SlugGenerator.Create(subject)], year, edition, content.Questions, now);
    }

    private static void ThrowIfFailed(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }
    }
}
