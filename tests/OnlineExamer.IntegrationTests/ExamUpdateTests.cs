using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Attempts.Models;
using OnlineExamer.Infrastructure.Persistence;
using OnlineExamer.Infrastructure.Seeding;
using OnlineExamer.Tests;

namespace OnlineExamer.IntegrationTests;

public class ExamUpdateTests(ExamerApp app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_changed_file_updates_its_exam_and_keeps_the_results()
    {
        // The oldest databases have exams without open questions and without a link to the file.
        var student = await app.CreateUserAsync();
        await ExecuteAsync("""
            DELETE FROM questions WHERE type = 'Open' AND exam_id = (SELECT id FROM exams WHERE slug = '2013' AND subject_id = (SELECT id FROM subjects WHERE slug = 'balgarski-ezik'));
            UPDATE seeded_exams SET content_hash = '', exam_id = NULL WHERE file_name LIKE '%Български език_2013.xlsx';
            """);
        var old = await StartAsync(student, "2013");
        Assert.NotNull(old);
        Assert.DoesNotContain(old.Questions, question => question.Boxes.Count > 0);
        var question = old.Questions.First(question => question.Options.Count > 0);
        await app.AsAsync<IAttemptService, bool>(student, async service =>
            (await service.SaveAnswerAsync(old.Id, question.Id, [question.Options[1].Id], Cancellation)).Succeeded);

        await app.AsAsync<DatabaseInitializer, bool>(null, async initializer =>
        {
            await initializer.InitializeAsync(Cancellation);
            return true;
        });

        var updated = await StartAsync(student, "2013");
        Assert.Equal(old.Id, updated!.Id);
        Assert.Contains(updated.Questions, other => other.Boxes.Count > 0);
        Assert.Equal([question.Options[1].Id], updated.Questions.Single(other => other.Id == question.Id).SelectedOptionIds);
    }

    private Task<OpenAttempt?> StartAsync(TestUser student, string slug) =>
        app.AsAsync<IAttemptService, OpenAttempt?>(student, service => service.StartOrResumeAsync("balgarski-ezik", slug, Cancellation));

    private Task ExecuteAsync(string sql) => app.AsAsync<ExamerDbContext, int>(null, context => context.Database.ExecuteSqlRawAsync(sql, Cancellation));
}
