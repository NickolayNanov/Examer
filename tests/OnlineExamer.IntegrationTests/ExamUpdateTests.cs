using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Attempts.Models;
using OnlineExamer.Application.Common;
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
        // The oldest databases have exams without open questions and without a link to the file.
        var student = await app.CreateUserAsync();
        await ExecuteAsync("""
            DELETE FROM questions WHERE type = 'Open' AND exam_id = (SELECT exam_id FROM seeded_exams WHERE file_name LIKE 'Български%');
            UPDATE seeded_exams SET content_hash = '', exam_id = NULL WHERE file_name LIKE 'Български%';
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
    public async Task New_points_for_a_written_answer_change_the_score_and_the_maximum_together()
    {
        var student = await app.CreateUserAsync();
        var attempt = await StartAsync(student, "himia", "2019");
        var question = attempt.Questions.Single(question => question.Text.Contains("Изберете по едно съединение", StringComparison.Ordinal));
        await app.AsAsync<IAttemptService, Result>(
            student, service => service.SaveTextAsync(attempt.Id, question.Id, ["2", "4", "5", "6"], Cancellation));
        await app.AsAsync<IAttemptService, Result>(student, service => service.SubmitAsync(attempt.Id, Cancellation));
        var before = (await ReviewAsync(student, attempt.Id)).Attempt;
        Assert.Equal(3, before.Score);

        // The site graded the answer, so it grades it again.
        await ChangePointsAsync(8);
        var graded = (await ReviewAsync(student, attempt.Id)).Attempt;
        Assert.Equal((6, before.MaxScore + 4), (graded.Score, graded.MaxScore));

        // The student gave the points, so they stay, but not above the new maximum.
        Assert.True((await AssessAsync(student, attempt.Id, question.Id, 8)).Succeeded);
        await ChangePointsAsync(5);
        var assessed = (await ReviewAsync(student, attempt.Id)).Attempt;
        Assert.Equal((5, before.MaxScore + 1), (assessed.Score, assessed.MaxScore));
        Assert.False((await AssessAsync(student, attempt.Id, question.Id, 8)).Succeeded);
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

    private async Task ChangePointsAsync(int points)
    {
        using (var workbook = new XLWorkbook(Path.Combine(folder.FullName, ChemistryFile)))
        {
            workbook.Worksheet(1).Cell(ChemistryRow, PointsColumn).Value = points;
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
