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
    private static readonly (string Name, string Slug)[] Subjects =
    [
        ("Биология", "biology"),
        ("История", "history"),
        ("Математика", "math"),
        ("География", "geography"),
        ("Английски език", "english"),
        ("Български език", "bulgarian"),
        ("Психология", "psychology"),
    ];

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await context.Database.MigrateAsync(cancellationToken);
        await SeedRolesAndAdminAsync();

        // Only a new database has no subjects, so exams that an admin deletes don't come back.
        if (!await context.Subjects.AnyAsync(cancellationToken))
        {
            AddSubjectsAndExams();
            await context.SaveChangesAsync(cancellationToken);
        }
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

    private void AddSubjectsAndExams()
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var subjects = Subjects.Select(subject => new Subject(subject.Name, subject.Slug)).ToDictionary(subject => subject.Name);
        context.Subjects.AddRange(subjects.Values);

        var assembly = typeof(DatabaseInitializer).Assembly;
        foreach (var file in assembly.GetManifestResourceNames().Where(name => name.EndsWith(".xlsx", StringComparison.Ordinal)))
        {
            using var workbook = assembly.GetManifestResourceStream(file)!;
            var content = reader.Read(workbook);
            if (content.Errors.Count > 0 || !ExamFileName.TryParse(file, out var subject, out var year))
            {
                throw new InvalidOperationException($"Could not load {file}: {string.Join(" ", content.Errors)}");
            }

            context.Exams.Add(ExamFactory.Create(subjects[subject], year, content.Questions, now));
            logger.LogInformation("Loading {File}.", file);
        }
    }

    private static void ThrowIfFailed(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }
    }
}
