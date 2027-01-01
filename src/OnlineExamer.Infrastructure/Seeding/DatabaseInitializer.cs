using System.Reflection;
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

        await LoadNewExamsAsync(cancellationToken);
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

    /// <summary>Loads the exam files that this database has not had yet. The first start loads hundreds of them.</summary>
    private async Task LoadNewExamsAsync(CancellationToken cancellationToken)
    {
        var assembly = typeof(DatabaseInitializer).Assembly;
        var loaded = await context.Set<SeededExam>().Select(seeded => seeded.FileName).ToHashSetAsync(cancellationToken);
        var files = assembly.GetManifestResourceNames()
            .Where(name => name.EndsWith(".xlsx", StringComparison.Ordinal) && !loaded.Contains(name))
            .Order(StringComparer.Ordinal)
            .ToList();
        if (files.Count == 0)
        {
            return;
        }

        logger.LogInformation("Loading {Count} exams. This happens once.", files.Count);
        var subjects = await AddMissingSubjectsAsync(cancellationToken);
        var existing = (await context.Exams.Select(exam => new { exam.SubjectId, exam.Slug }).ToListAsync(cancellationToken))
            .Select(exam => (exam.SubjectId, exam.Slug))
            .ToHashSet();
        var now = timeProvider.GetUtcNow().UtcDateTime;
        foreach (var batch in files.Chunk(40))
        {
            // Reading the files takes longer than saving them, so that part runs in parallel.
            var exams = batch.AsParallel().AsOrdered().Select(file => Read(assembly, file, subjects, now)).ToList();
            context.AttachRange(subjects.Values);
            context.Exams.AddRange(exams.Where(exam => !existing.Contains((exam.SubjectId, exam.Slug))));
            context.AddRange(batch.Select(file => new SeededExam { FileName = file }));
            await context.SaveChangesAsync(cancellationToken);
            context.ChangeTracker.Clear();
        }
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
