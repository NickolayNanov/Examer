using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Attempts.Models;
using OnlineExamer.Application.Common;
using OnlineExamer.Application.Exams;
using OnlineExamer.Application.Exams.Models;
using OnlineExamer.Infrastructure.Persistence;
using OnlineExamer.Infrastructure.Seeding;
using OnlineExamer.Tests;

namespace OnlineExamer.IntegrationTests;

/// <summary>Changes the exam files, so each test has its own app, database and folder.</summary>
public sealed class ExamUpdateTests : IAsyncLifetime
{
    private const string BulgarianFile = "Български език_2013.xlsx";
    private const string ChemistryFile = "Химия_2019.xlsx";
    private const int ChemistryRow = 48;
    private const string KeyColumn = "F";
    private const string PointsColumn = "G";

    private readonly DirectoryInfo folder = Directory.CreateTempSubdirectory("exams");
    private readonly ExamerApp app;

    public ExamUpdateTests()
    {
        app = new ExamerApp { ExamFiles = folder.FullName };
    }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        CopyToFolder(BulgarianFile);
        CopyToFolder(ChemistryFile);
        await app.InitializeAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await app.DisposeAsync();
        folder.Delete(recursive: true);
    }

    [Fact]
    public async Task A_changed_file_updates_its_exam_and_keeps_the_results()
    {
        // Older databases have open questions without points and no link to the file.
        var student = await app.CreateUserAsync();
        await ExecuteAsync("""
            UPDATE questions SET points = 0, answer_key = NULL WHERE type = 'Open';
            UPDATE seeded_exams SET content_hash = '', exam_id = NULL;
            """);
        var old = await StartAsync(student, "balgarski-ezik", "2013");
        Assert.DoesNotContain(old.Questions, question => question.Boxes.Count > 0);
        var question = old.Questions.First(question => question.Options.Count > 0);
        await app.AsAsync<IAttemptService, Result>(
            student, service => service.SaveAnswerAsync(old.Id, question.Id, [question.Options[1].Id], Cancellation));

        await LoadFilesAsync();

        var updated = await StartAsync(student, "balgarski-ezik", "2013");
        Assert.Equal(old.Id, updated.Id);
        Assert.Contains(updated.Questions, other => other.Boxes.Count > 0);
        Assert.Equal([question.Options[1].Id], updated.Questions.Single(other => other.Id == question.Id).SelectedOptionIds);
    }

    [Fact]
    public async Task An_exam_that_an_admin_reworded_is_not_replaced_when_the_link_to_its_file_is_missing()
    {
        await ExecuteAsync("""
            UPDATE questions SET points = 0, answer_key = NULL WHERE type = 'Open';
            UPDATE questions SET text = 'Моят въпрос' WHERE number = 1;
            UPDATE seeded_exams SET content_hash = '', exam_id = NULL;
            """);

        await LoadFilesAsync();
        await ChangeChemistryAsync(PointsColumn, 8);

        var student = await app.CreateUserAsync();
        Assert.Equal("Моят въпрос", (await StartAsync(student, "balgarski-ezik", "2013")).Questions[0].Text);
        Assert.Equal("Моят въпрос", (await StartAsync(student, "himia", "2019")).Questions[0].Text);
    }

    [Fact]
    public async Task An_exam_that_an_admin_imported_first_is_not_replaced_by_its_file()
    {
        const string musicFile = "Музика_2022.xlsx";
        var admin = await app.CreateUserAsync(isAdmin: true);
        await using (var workbook = File.OpenRead(ExamFolder.File(musicFile)))
        {
            var imported = await app.AsAsync<IExamAdminService, ImportResult>(
                admin, service => service.ImportAsync(workbook, musicFile, false, Cancellation));
            Assert.Equal(ImportStatus.Imported, imported.Status);
        }

        await ExecuteAsync("UPDATE questions SET points = 7 WHERE exam_id = (SELECT max(id) FROM exams);");
        CopyToFolder(musicFile);
        await LoadFilesAsync();

        var student = await app.CreateUserAsync();
        var exam = await StartAsync(student, "muzika", "2022");
        Assert.All(exam.Questions, question => Assert.Equal(7, question.Points));
    }

    [Fact]
    public async Task Changing_the_points_and_changing_them_back_gives_the_same_score()
    {
        var student = await app.CreateUserAsync();
        var (attemptId, _) = await SubmitChemistryAsync(student, ["2", "4", "5", "6"]);
        var before = (await ReviewAsync(student, attemptId)).Attempt;
        Assert.Equal(3, before.Score);

        await ChangeChemistryAsync(PointsColumn, 2);
        await ChangeChemistryAsync(PointsColumn, 4);

        var after = (await ReviewAsync(student, attemptId)).Attempt;
        Assert.Equal((3, before.MaxScore), (after.Score, after.MaxScore));
    }

    [Fact]
    public async Task A_right_answer_from_before_the_question_had_four_boxes_keeps_its_points()
    {
        await ChangeChemistryAsync(KeyColumn, "(4) (5) (1) | 2 (4) (5) (1)");
        var student = await app.CreateUserAsync();
        var (attemptId, _) = await SubmitChemistryAsync(student, ["2 4 5 1"]);
        var before = (await ReviewAsync(student, attemptId)).Attempt;
        Assert.Equal(4, before.Score);

        await ChangeChemistryAsync(KeyColumn, "А) 2\nБ) 4\nВ) 5\nГ) 1");

        var after = (await ReviewAsync(student, attemptId)).Attempt;
        Assert.Equal((4, before.MaxScore), (after.Score, after.MaxScore));
    }

    [Fact]
    public async Task New_points_for_a_written_answer_change_the_score_and_the_maximum_together()
    {
        var student = await app.CreateUserAsync();
        var (attemptId, questionId) = await SubmitChemistryAsync(student, ["2", "4", "5", "6"]);
        var other = await app.CreateUserAsync();
        var (skippedId, _) = await SubmitChemistryAsync(other, []);
        var before = (await ReviewAsync(student, attemptId)).Attempt;
        Assert.Equal(3, before.Score);

        // The site graded the answer, so it grades it again.
        await ChangeChemistryAsync(PointsColumn, 8);
        var graded = (await ReviewAsync(student, attemptId)).Attempt;
        Assert.Equal((6, before.MaxScore + 4), (graded.Score, graded.MaxScore));
        var skipped = (await ReviewAsync(other, skippedId)).Attempt;
        Assert.Equal((0, before.MaxScore + 4), (skipped.Score, skipped.MaxScore));

        // The student gave all the points, so it is still all of them.
        Assert.True((await AssessAsync(student, attemptId, questionId, 8)).Succeeded);
        await ChangeChemistryAsync(PointsColumn, 5);
        var assessed = (await ReviewAsync(student, attemptId)).Attempt;
        Assert.Equal((5, before.MaxScore + 1), (assessed.Score, assessed.MaxScore));
        Assert.False((await AssessAsync(student, attemptId, questionId, 8)).Succeeded);
    }

    [Fact]
    public async Task An_interrupted_load_leaves_nothing_behind_and_can_be_repeated()
    {
        CopyToFolder("Музика_2022.xlsx");
        await ExecuteAsync("""
            CREATE FUNCTION interrupt() RETURNS trigger LANGUAGE plpgsql AS 'BEGIN RAISE EXCEPTION ''interrupted''; END';
            CREATE TRIGGER interrupt BEFORE UPDATE ON seeded_exams FOR EACH ROW EXECUTE FUNCTION interrupt();
            """);

        await Assert.ThrowsAsync<DbUpdateException>(LoadFilesAsync);
        Assert.False(await app.AsAsync<ExamerDbContext, bool>(null, context => context.Exams.AnyAsync(exam => exam.Year == 2022, Cancellation)));

        await ExecuteAsync("DROP TRIGGER interrupt ON seeded_exams;");
        await LoadFilesAsync();
        Assert.True(await app.AsAsync<ExamerDbContext, bool>(null, context => context.Set<SeededExam>().AllAsync(file => file.ExamId != null, Cancellation)));
    }

    private void CopyToFolder(string file) => File.Copy(ExamFolder.File(file), Path.Combine(folder.FullName, file));

    private async Task<(int AttemptId, int QuestionId)> SubmitChemistryAsync(TestUser student, string[] answer)
    {
        var attempt = await StartAsync(student, "himia", "2019");
        var question = attempt.Questions.Single(question =>
            question.Text.Contains("Изберете по едно съединение", StringComparison.Ordinal));
        if (answer.Length > 0)
        {
            Assert.True((await app.AsAsync<IAttemptService, Result>(
                student, service => service.SaveTextAsync(attempt.Id, question.Id, answer, Cancellation))).Succeeded);
        }

        await app.AsAsync<IAttemptService, Result>(student, service => service.SubmitAsync(attempt.Id, Cancellation));
        return (attempt.Id, question.Id);
    }

    private async Task ChangeChemistryAsync(string column, XLCellValue value)
    {
        using (var workbook = new XLWorkbook(Path.Combine(folder.FullName, ChemistryFile)))
        {
            workbook.Worksheet(1).Cell(ChemistryRow, column).Value = value;
            workbook.Save();
        }

        await LoadFilesAsync();
    }

    private Task LoadFilesAsync() => app.AsAsync<DatabaseInitializer, bool>(null, async initializer =>
    {
        await initializer.InitializeAsync(Cancellation);
        return true;
    });

    private async Task<OpenAttempt> StartAsync(TestUser student, string subject, string exam)
    {
        var attempt = await app.AsAsync<IAttemptService, OpenAttempt?>(
            student, service => service.StartOrResumeAsync(subject, exam, Cancellation));
        Assert.NotNull(attempt);
        return attempt;
    }

    private async Task<AttemptReview> ReviewAsync(TestUser student, int attemptId)
    {
        var review = await app.AsAsync<IAttemptService, AttemptReview?>(student, service => service.GetReviewAsync(attemptId, Cancellation));
        Assert.NotNull(review);
        return review;
    }

    private Task<Result> AssessAsync(TestUser student, int attemptId, int questionId, int points) =>
        app.AsAsync<IAttemptService, Result>(student, service => service.AssessAsync(attemptId, questionId, points, Cancellation));

    private Task ExecuteAsync(string sql) =>
        app.AsAsync<ExamerDbContext, int>(null, context => context.Database.ExecuteSqlRawAsync(sql, Cancellation));
}
