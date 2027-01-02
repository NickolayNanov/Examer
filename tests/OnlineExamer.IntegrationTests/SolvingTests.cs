using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Attempts;
using OnlineExamer.Application.Attempts.Models;
using OnlineExamer.Application.Common;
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

        var open = attempt.Questions.Where(question => question.Boxes.Count > 0).ToList();
        foreach (var question in open)
        {
            Assert.True((await SaveTextAsync(student, attempt.Id, question.Id, [.. question.Boxes.Select(_ => "отговор")])).Succeeded);
        }

        await SubmitAsync(student, attempt.Id);
        foreach (var question in open)
        {
            Assert.True((await AssessAsync(student, attempt.Id, question.Id, question.Points)).Succeeded);
        }

        var summary = (await ResultAsync(student, attempt.Id))!.Attempt;
        var points = 30 + open.Sum(question => question.Points);
        Assert.Equal((points, points, 100), (summary.Score, summary.MaxScore, summary.Percentage));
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

    [Fact]
    public async Task Written_answers_are_checked_by_the_site_or_by_the_student()
    {
        var student = await app.CreateUserAsync();
        var other = await app.CreateUserAsync();
        var attempt = await StartAsync(student, "balgarski-ezik", "2025");
        var checkedBySite = attempt.Questions.First(question => question.Boxes is [{ IsShort: true }]);
        var inParts = attempt.Questions.First(question => question.Boxes is [{ Label: "А", IsShort: true }, _, ..]);
        var checkedByStudent = attempt.Questions.First(question => question.Boxes is [{ IsShort: false }]);

        Assert.False((await SaveTextAsync(other, attempt.Id, checkedBySite.Id, "свежестта")).Succeeded);
        Assert.False((await SaveTextAsync(student, attempt.Id, checkedBySite.Id, "свежестта", "още")).Succeeded);
        Assert.False((await SaveTextAsync(student, attempt.Id, attempt.Questions.First(question => question.Options.Count > 0).Id, "А")).Succeeded);
        Assert.True((await SaveTextAsync(student, attempt.Id, checkedBySite.Id, "нещо друго")).Succeeded);
        Assert.True((await SaveTextAsync(student, attempt.Id, checkedBySite.Id, " Свежестта\0")).Succeeded);
        Assert.True((await SaveTextAsync(student, attempt.Id, inParts.Id, ["грешка", .. inParts.Boxes.Skip(1).Select(_ => "")])).Succeeded);
        Assert.True((await SaveTextAsync(student, attempt.Id, checkedByStudent.Id, "Моят отговор")).Succeeded);

        var resumed = await StartAsync(student, "balgarski-ezik", "2025");
        Assert.Equal("Свежестта", resumed.Questions.Single(question => question.Id == checkedBySite.Id).Boxes[0].Text);
        Assert.False((await AssessAsync(student, attempt.Id, checkedByStudent.Id, 1)).Succeeded);
        Assert.True((await SubmitAsync(student, attempt.Id)).Succeeded);
        Assert.False((await SaveTextAsync(student, attempt.Id, checkedBySite.Id, "свежестта")).Succeeded);

        var review = (await ReviewAsync(student, attempt.Id))!;
        Assert.Equal((checkedBySite.Points, 1), (review.Attempt.Score, review.Attempt.WaitingCount));
        Assert.Equal(QuestionOutcome.Correct, Outcome(review, checkedBySite.Id));
        Assert.Equal(QuestionOutcome.Wrong, Outcome(review, inParts.Id));
        Assert.Equal(QuestionOutcome.Waiting, Outcome(review, checkedByStudent.Id));
        Assert.All(review.Questions.Where(question => question.Written is not null), question =>
            Assert.True(question.Written!.Solution is not null || question.Written.SolutionImageUrl is not null));

        Assert.False((await AssessAsync(other, attempt.Id, checkedByStudent.Id, 1)).Succeeded);
        Assert.False((await AssessAsync(student, attempt.Id, checkedByStudent.Id, checkedByStudent.Points + 1)).Succeeded);
        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => AssessAsync(student, attempt.Id, checkedByStudent.Id, 1)));

        var result = (await ResultAsync(student, attempt.Id))!.Attempt;
        Assert.Equal(
            (checkedBySite.Points + 1, review.Attempt.MaxScore + checkedByStudent.Points, 0, 1),
            (result.Score, result.MaxScore, result.WaitingCount, result.SelfAssessedPoints));
    }

    private static QuestionOutcome Outcome(AttemptReview review, int questionId) =>
        review.Questions.Single(question => question.Id == questionId).Outcome;

    private Task<Result> SaveTextAsync(TestUser user, int attemptId, int questionId, params string[] parts) =>
        app.AsAsync<IAttemptService, Result>(user, service => service.SaveTextAsync(attemptId, questionId, parts, Cancellation));

    private Task<Result> AssessAsync(TestUser user, int attemptId, int questionId, int points) =>
        app.AsAsync<IAttemptService, Result>(user, service => service.AssessAsync(attemptId, questionId, points, Cancellation));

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
