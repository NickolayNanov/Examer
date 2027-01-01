using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Common;
using OnlineExamer.Domain;
using OnlineExamer.Tests;

namespace OnlineExamer.IntegrationTests;

public class SolvingTests(ExamerApp app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Students_solving_the_same_exam_keep_their_own_answers()
    {
        var students = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => app.CreateUserAsync()));

        // Student 0 picks answer А everywhere, student 1 picks Б and so on. The last one picks nothing.
        await Task.WhenAll(students.Select(async (student, index) =>
        {
            var attempt = await StartAsync(student);
            foreach (var question in attempt.Questions.Where(question => index < 4 && question.Options.Count > 0))
            {
                Assert.True((await SaveAsync(student, attempt.Id, question.Id, question.Options[index].Id)).Succeeded);
            }
        }));

        var scores = new List<int>();
        foreach (var (student, index) in students.Select((student, index) => (student, index)))
        {
            var attempt = await StartAsync(student);
            Assert.All(attempt.Questions, question => Assert.Equal(
                index < 4 && question.Options.Count > 0 ? [question.Options[index].Id] : Array.Empty<int>(), question.SelectedOptionIds));
            Assert.True((await SubmitAsync(student, attempt.Id)).Succeeded);
            scores.Add((await ResultAsync(student, attempt.Id))!.Attempt.Score);
        }

        // Each of the 30 questions has one right answer, so the four students share the 30 points.
        Assert.Equal(30, scores.Sum());
        Assert.Equal(0, scores[4]);
    }

    [Fact]
    public async Task A_perfect_attempt_gets_every_point()
    {
        var student = await app.CreateUserAsync();
        var attempt = await StartAsync(student, "balgarski-ezik", "2019");
        var correct = await CorrectOptionsAsync("balgarski-ezik", "2019");
        foreach (var question in attempt.Questions.Where(question => question.Options.Count > 0))
        {
            Assert.True((await SaveAsync(student, attempt.Id, question.Id, [.. correct[question.Id]])).Succeeded);
        }

        await SubmitAsync(student, attempt.Id);

        var summary = (await ResultAsync(student, attempt.Id))!.Attempt;
        Assert.Equal((30, 30, 100), (summary.Score, summary.MaxScore, summary.Percentage));
    }

    [Fact]
    public async Task Opening_an_exam_in_many_tabs_at_once_gives_one_attempt()
    {
        var student = await app.CreateUserAsync();
        var attempts = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => StartAsync(student)));
        Assert.Single(attempts.Select(attempt => attempt.Id).Distinct());
    }

    [Fact]
    public async Task Nobody_else_can_change_or_read_an_attempt()
    {
        var owner = await app.CreateUserAsync();
        var other = await app.CreateUserAsync();
        var admin = await app.CreateUserAsync(isAdmin: true);
        var attempt = await StartAsync(owner);
        var question = attempt.Questions[0];

        Assert.False((await SaveAsync(other, attempt.Id, question.Id, question.Options[0].Id)).Succeeded);
        Assert.False((await SubmitAsync(other, attempt.Id)).Succeeded);

        // The right answers stay hidden until the attempt is submitted, even from the owner.
        Assert.Null(await ReviewAsync(owner, attempt.Id));
        Assert.True((await SubmitAsync(owner, attempt.Id)).Succeeded);

        Assert.Null(await ResultAsync(other, attempt.Id));
        Assert.Null(await ReviewAsync(other, attempt.Id));
        Assert.NotNull(await ReviewAsync(owner, attempt.Id));
        Assert.NotNull(await ReviewAsync(admin, attempt.Id));
    }

    [Fact]
    public async Task A_submitted_attempt_is_final_and_the_next_one_starts_empty()
    {
        var student = await app.CreateUserAsync();
        var first = await StartAsync(student);
        var question = first.Questions[0];
        await SaveAsync(student, first.Id, question.Id, question.Options[0].Id);

        var submits = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => SubmitAsync(student, first.Id)));
        Assert.Single(submits, result => result.Succeeded);
        Assert.False((await SaveAsync(student, first.Id, question.Id, question.Options[1].Id)).Succeeded);

        var second = await StartAsync(student);
        Assert.NotEqual(first.Id, second.Id);
        Assert.All(second.Questions, next => Assert.Empty(next.SelectedOptionIds));
    }

    [Fact]
    public async Task Answers_that_do_not_fit_the_question_are_refused()
    {
        var student = await app.CreateUserAsync();
        var attempt = await StartAsync(student);
        var (first, second) = (attempt.Questions[0], attempt.Questions[1]);

        Assert.False((await SaveAsync(student, attempt.Id, first.Id, second.Options[0].Id)).Succeeded);
        Assert.False((await SaveAsync(student, attempt.Id, first.Id, first.Options[0].Id, first.Options[1].Id)).Succeeded);
        Assert.False((await SaveAsync(student, attempt.Id, 999_999, first.Options[0].Id)).Succeeded);
    }

    private async Task<OpenAttempt> StartAsync(TestUser user, string subject = "geografia", string exam = "2018") =>
        (await app.AsAsync<IAttemptService, OpenAttempt?>(user, service => service.StartOrResumeAsync(subject, exam, Cancellation)))!;

    private Task<Result> SaveAsync(TestUser user, int attemptId, int questionId, params int[] options) =>
        app.AsAsync<IAttemptService, Result>(user, service => service.SaveAnswerAsync(attemptId, questionId, options, Cancellation));

    private Task<Result> SubmitAsync(TestUser user, int attemptId) =>
        app.AsAsync<IAttemptService, Result>(user, service => service.SubmitAsync(attemptId, Cancellation));

    private Task<AttemptResult?> ResultAsync(TestUser user, int attemptId) =>
        app.AsAsync<IAttemptService, AttemptResult?>(user, service => service.GetResultAsync(attemptId, Cancellation));

    private Task<AttemptReview?> ReviewAsync(TestUser user, int attemptId) =>
        app.AsAsync<IAttemptService, AttemptReview?>(user, service => service.GetReviewAsync(attemptId, Cancellation));

    private Task<Dictionary<int, List<int>>> CorrectOptionsAsync(string subject, string slug) =>
        app.AsAsync<IExamerDbContextFactory, Dictionary<int, List<int>>>(null, async factory =>
        {
            await using var context = await factory.CreateAsync(Cancellation);
            return await context.Exams
                .Where(exam => exam.Subject.Slug == subject && exam.Slug == slug)
                .SelectMany(exam => exam.Questions)
                .Include(question => question.Options)
                .ToDictionaryAsync(
                    question => question.Id,
                    question => question.Options.Where(option => option.IsCorrect).Select(option => option.Id).ToList(),
                    Cancellation);
        });
}
