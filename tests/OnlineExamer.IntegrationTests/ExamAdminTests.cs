using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Attempts.Models;
using OnlineExamer.Application.Common;
using OnlineExamer.Application.Exams;
using OnlineExamer.Application.Exams.Models;
using OnlineExamer.Application.Subjects;
using OnlineExamer.Application.Subjects.Models;
using OnlineExamer.Domain;
using OnlineExamer.Infrastructure.Seeding;
using OnlineExamer.Tests;

namespace OnlineExamer.IntegrationTests;

public class ExamAdminTests(ExamerApp app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_new_database_has_every_exam_and_importing_one_again_adds_nothing()
    {
        var admin = await app.CreateUserAsync(isAdmin: true);
        var again = await ImportAsync(admin, SeedFile("Български език_2019_август.xlsx"), replace: false);
        Assert.Equal((ImportStatus.ExamExists, "2019 г., август"), (again.Status, again.Label));

        var exams = await ListAsync(admin);
        Assert.InRange(exams.Count, SeedFiles.Count - 1, SeedFiles.Count + 2); // Other tests add some for a while and delete one.
        Assert.All(exams, exam => Assert.NotEqual(0, exam.QuestionCount));
    }

    [Fact]
    public async Task A_deleted_exam_does_not_come_back_at_the_next_start()
    {
        var admin = await app.CreateUserAsync(isAdmin: true);
        var exam = (await ListAsync(admin)).Single(exam => exam is { SubjectSlug: "muzika", Slug: "2022" });
        await app.AsAsync<IExamAdminService, Result>(admin, service => service.DeleteAsync(exam.Id, Cancellation));

        await app.AsAsync<DatabaseInitializer, bool>(null, async initializer =>
        {
            await initializer.InitializeAsync(Cancellation);
            return true;
        });

        Assert.DoesNotContain(await ListAsync(admin), exam => exam is { SubjectSlug: "muzika", Slug: "2022" });
    }

    [Fact]
    public async Task Replacing_an_exam_removes_its_old_attempts()
    {
        var admin = await app.CreateUserAsync(isAdmin: true);
        var student = await app.CreateUserAsync();
        var attempt = await StartAsync(student, "geografia", "2014");

        var result = await ImportAsync(admin, SeedFile("География_2014.xlsx"), replace: true);

        Assert.Equal((ImportStatus.Imported, 39), (result.Status, result.QuestionCount));
        Assert.NotEqual(attempt!.Id, (await StartAsync(student, "geografia", "2014"))!.Id);
    }

    [Fact]
    public async Task An_exam_with_several_correct_answers_can_be_created_solved_and_deleted()
    {
        var admin = await app.CreateUserAsync(isAdmin: true);
        Assert.True((await app.AsAsync<ISubjectService, Result>(admin, service => service.CreateAsync("Йога", Cancellation))).Succeeded);
        Assert.False((await app.AsAsync<ISubjectService, Result>(admin, service => service.CreateAsync("йога", Cancellation))).Succeeded);
        var subject = (await app.AsAsync<ISubjectService, SubjectSummary?>(admin, service => service.FindAsync("yoga", Cancellation)))!;

        var draft = new ExamDraft(subject.Id, 2020,
        [
            new(QuestionType.MultipleChoice, "Кои са метали?", 4, [new("Желязо", true), new("Кислород", false), new("Мед", true)]),
            new(QuestionType.Open, "Опишете водата.", 0, []),
        ]);
        Assert.True((await CreateAsync(admin, draft)).Succeeded);
        Assert.False((await CreateAsync(admin, draft)).Succeeded);
        Assert.False((await CreateAsync(admin, draft with { Year = 3000 })).Succeeded);

        var attempt = (await StartAsync(admin, "yoga", "2020"))!;
        var question = attempt.Questions[0];
        await app.AsAsync<IAttemptService, Result>(admin, service =>
            service.SaveAnswerAsync(attempt.Id, question.Id, [question.Options[0].Id, question.Options[2].Id], Cancellation));
        await app.AsAsync<IAttemptService, Result>(admin, service => service.SubmitAsync(attempt.Id, Cancellation));
        var result = await app.AsAsync<IAttemptService, AttemptResult?>(admin, service => service.GetResultAsync(attempt.Id, Cancellation));
        Assert.Equal((4, 4), (result!.Attempt.Score, result.Attempt.MaxScore));

        var exam = (await ListAsync(admin)).Single(exam => exam.SubjectSlug == "yoga");
        Assert.True((await app.AsAsync<IExamAdminService, Result>(admin, service => service.DeleteAsync(exam.Id, Cancellation))).Succeeded);
        Assert.Null(await app.AsAsync<IAttemptService, AttemptResult?>(admin, service => service.GetResultAsync(attempt.Id, Cancellation)));
    }

    private static string SeedFile(string name) => SeedFiles.Single(file => file == name);

    private static List<string> SeedFiles =>
        [.. typeof(DatabaseInitializer).Assembly.GetManifestResourceNames().Where(name => name.EndsWith(".xlsx", StringComparison.Ordinal))];

    private async Task<ImportResult> ImportAsync(TestUser admin, string file, bool replace)
    {
        await using var workbook = typeof(DatabaseInitializer).Assembly.GetManifestResourceStream(file)!;
        return await app.AsAsync<IExamAdminService, ImportResult>(
            admin, service => service.ImportAsync(workbook, file, replace, Cancellation));
    }

    private Task<Result> CreateAsync(TestUser admin, ExamDraft draft) =>
        app.AsAsync<IExamAdminService, Result>(admin, service => service.CreateAsync(draft, Cancellation));

    private Task<IReadOnlyList<ExamSummary>> ListAsync(TestUser admin) =>
        app.AsAsync<IExamAdminService, IReadOnlyList<ExamSummary>>(admin, service => service.ListAsync(Cancellation));

    private Task<OpenAttempt?> StartAsync(TestUser user, string subject, string exam) =>
        app.AsAsync<IAttemptService, OpenAttempt?>(user, service => service.StartOrResumeAsync(subject, exam, Cancellation));
}
