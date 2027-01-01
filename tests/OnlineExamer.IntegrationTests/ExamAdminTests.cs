using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Common;
using OnlineExamer.Application.Exams;
using OnlineExamer.Application.Subjects;
using OnlineExamer.Domain;
using OnlineExamer.Infrastructure.Seeding;
using OnlineExamer.Tests;

namespace OnlineExamer.IntegrationTests;

public class ExamAdminTests(ExamerApp app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_new_database_has_the_twelve_exams_and_importing_them_again_adds_nothing()
    {
        var admin = await app.CreateUserAsync(isAdmin: true);
        foreach (var file in SeedFiles)
        {
            var again = await ImportAsync(admin, file, replace: false);
            Assert.Equal(ImportStatus.ExamExists, again.Status);
        }

        var seeded = (await ListAsync(admin)).Where(exam => exam.SubjectSlug is "geografia" or "balgarski-ezik").ToList();
        Assert.Equal(12, seeded.Count);
        Assert.Equal(12, seeded.Select(exam => (exam.SubjectSlug, exam.Year)).Distinct().Count());
        Assert.All(seeded, exam => Assert.Equal(30, exam.QuestionCount));
    }

    [Fact]
    public async Task Replacing_an_exam_removes_its_old_attempts()
    {
        var admin = await app.CreateUserAsync(isAdmin: true);
        var student = await app.CreateUserAsync();
        var attempt = await StartAsync(student, "geografia", 2014);

        var result = await ImportAsync(admin, SeedFiles.Single(file => file.EndsWith("География_2014.xlsx", StringComparison.Ordinal)), replace: true);

        Assert.Equal((ImportStatus.Imported, 30), (result.Status, result.QuestionCount));
        Assert.NotEqual(attempt!.Id, (await StartAsync(student, "geografia", 2014))!.Id);
    }

    [Fact]
    public async Task An_exam_with_several_correct_answers_can_be_created_solved_and_deleted()
    {
        var admin = await app.CreateUserAsync(isAdmin: true);
        Assert.True((await app.AsAsync<ISubjectService, Result>(admin, service => service.CreateAsync("Химия", Cancellation))).Succeeded);
        Assert.False((await app.AsAsync<ISubjectService, Result>(admin, service => service.CreateAsync("химия", Cancellation))).Succeeded);
        var subject = (await app.AsAsync<ISubjectService, SubjectSummary?>(admin, service => service.FindAsync("himia", Cancellation)))!;

        var draft = new ExamDraft(subject.Id, 2020,
        [
            new(QuestionType.MultipleChoice, "Кои са метали?", 4, [new("Желязо", true), new("Кислород", false), new("Мед", true)]),
            new(QuestionType.Open, "Опишете водата.", 0, []),
        ]);
        Assert.True((await CreateAsync(admin, draft)).Succeeded);
        Assert.False((await CreateAsync(admin, draft)).Succeeded);
        Assert.False((await CreateAsync(admin, draft with { Year = 3000 })).Succeeded);

        var attempt = (await StartAsync(admin, "himia", 2020))!;
        var question = attempt.Questions[0];
        await app.AsAsync<IAttemptService, Result>(admin, service =>
            service.SaveAnswerAsync(attempt.Id, question.Id, [question.Options[0].Id, question.Options[2].Id], Cancellation));
        await app.AsAsync<IAttemptService, Result>(admin, service => service.SubmitAsync(attempt.Id, Cancellation));
        var result = await app.AsAsync<IAttemptService, AttemptResult?>(admin, service => service.GetResultAsync(attempt.Id, Cancellation));
        Assert.Equal((4, 4), (result!.Attempt.Score, result.Attempt.MaxScore));

        var exam = (await ListAsync(admin)).Single(exam => exam.SubjectSlug == "himia");
        Assert.True((await app.AsAsync<IExamAdminService, Result>(admin, service => service.DeleteAsync(exam.Id, Cancellation))).Succeeded);
        Assert.Null(await app.AsAsync<IAttemptService, AttemptResult?>(admin, service => service.GetResultAsync(attempt.Id, Cancellation)));
    }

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

    private Task<OpenAttempt?> StartAsync(TestUser user, string subject, int year) =>
        app.AsAsync<IAttemptService, OpenAttempt?>(user, service => service.StartOrResumeAsync(subject, year, Cancellation));
}
