using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using OnlineExamer.Application.Common;
using OnlineExamer.Domain;

namespace OnlineExamer.Application.Attempts;

public interface IAttemptService
{
    /// <summary>Continues the student's open attempt at this exam, or starts one. Null when there is no such exam.</summary>
    Task<OpenAttempt?> StartOrResumeAsync(string subjectSlug, string examSlug, CancellationToken cancellationToken = default);

    /// <summary>Saves the options picked for one question, replacing the earlier ones.</summary>
    Task<Result> SaveAnswerAsync(
        int attemptId, int questionId, IReadOnlyCollection<int> optionIds, CancellationToken cancellationToken = default);

    /// <summary>Saves what the student wrote for one open question, a text for each box.</summary>
    Task<Result> SaveTextAsync(
        int attemptId, int questionId, IReadOnlyList<string> parts, CancellationToken cancellationToken = default);

    /// <summary>Gives the student's own points for a written answer of a submitted attempt.</summary>
    Task<Result> AssessAsync(int attemptId, int questionId, int points, CancellationToken cancellationToken = default);

    Task<Result> SubmitAsync(int attemptId, CancellationToken cancellationToken = default);

    /// <summary>The signed-in student's score. Null when the attempt is not theirs.</summary>
    Task<AttemptResult?> GetResultAsync(int attemptId, CancellationToken cancellationToken = default);

    Task<PagedList<AttemptSummary>> ListMineAsync(int page, CancellationToken cancellationToken = default);

    /// <summary>Every question with the right and picked answers, for the student who solved it or an admin.</summary>
    Task<AttemptReview?> GetReviewAsync(int attemptId, CancellationToken cancellationToken = default);

    /// <summary>For admins only.</summary>
    Task<PagedList<AttemptSummary>> ListForUserAsync(string userId, int page, CancellationToken cancellationToken = default);
}

internal sealed class AttemptService(IExamerDbContextFactory contextFactory, ICurrentUser currentUser, TimeProvider timeProvider)
    : IAttemptService
{
    private const int PageSize = 12;
    private const int PreviousCount = 5;
    private static readonly Result Closed = Result.Failure("Този опит вече е предаден или не съществува.");

    private DateTime Now => timeProvider.GetUtcNow().UtcDateTime;

    public async Task<OpenAttempt?> StartOrResumeAsync(string subjectSlug, string examSlug, CancellationToken cancellationToken = default)
    {
        var user = await currentUser.RequireUserAsync();
        subjectSlug = subjectSlug.ToLowerInvariant();
        examSlug = examSlug.ToLowerInvariant();

        await using var context = await contextFactory.CreateAsync(cancellationToken);
        var exam = await WithQuestions(context.Exams.Include(exam => exam.Subject))
            .SingleOrDefaultAsync(exam => exam.Subject.Slug == subjectSlug && exam.Slug == examSlug, cancellationToken);
        if (exam is null || exam.Questions.Count == 0)
        {
            return null;
        }

        var attempt = await FindOpenAsync(context, user.Id, exam.Id, cancellationToken);
        if (attempt is null)
        {
            attempt = new Attempt(user.Id, exam.Id, Now);
            context.Attempts.Add(attempt);
            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (exception.IsUniqueViolation())
            {
                // The same student opened the exam in two tabs at once. The database allows one open attempt, so use that one.
                await using var retry = await contextFactory.CreateAsync(cancellationToken);
                attempt = await FindOpenAsync(retry, user.Id, exam.Id, cancellationToken);
                if (attempt is null)
                {
                    throw;
                }
            }
        }

        var selected = attempt.Answers.ToLookup(answer => answer.QuestionId, answer => answer.OptionId);
        var texts = attempt.Texts.ToDictionary(text => text.QuestionId);
        return new OpenAttempt(
            attempt.Id,
            exam.Subject.Name,
            Exam.Label(exam.Year, exam.Edition),
            [.. Numbered(exam).Select(item => new OpenQuestion(
                item.Question.Id, item.Number, item.Question.Type, item.Question.Text, item.Question.Points, item.Question.ImageUrl,
                [.. InOrder(item.Question.Options).Select(option => new OpenOption(option.Id, option.Text))],
                [.. selected[item.Question.Id]],
                Boxes(item.Question, texts.GetValueOrDefault(item.Question.Id))))]);
    }

    public async Task<Result> SaveAnswerAsync(
        int attemptId, int questionId, IReadOnlyCollection<int> optionIds, CancellationToken cancellationToken = default)
    {
        var user = await currentUser.RequireUserAsync();
        await using var context = await contextFactory.CreateAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await LockOpenAsync(context, attemptId, user.Id, cancellationToken))
        {
            return Closed;
        }

        var question = await context.Attempts
            .Where(attempt => attempt.Id == attemptId)
            .SelectMany(attempt => attempt.Exam.Questions)
            .Where(question => question.Id == questionId)
            .Select(question => new { question.Type, OptionIds = question.Options.Select(option => option.Id).ToList() })
            .SingleOrDefaultAsync(cancellationToken);

        var selected = optionIds.Distinct().ToList();
        if (question is null
            || question.Type is not (QuestionType.SingleChoice or QuestionType.MultipleChoice)
            || (question.Type == QuestionType.SingleChoice && selected.Count > 1)
            || selected.Except(question.OptionIds).Any())
        {
            return Result.Failure("Невалиден отговор.");
        }

        await context.AttemptAnswers
            .Where(answer => answer.AttemptId == attemptId && answer.QuestionId == questionId)
            .ExecuteDeleteAsync(cancellationToken);
        context.AttemptAnswers.AddRange(selected.Select(optionId => new AttemptAnswer(attemptId, questionId, optionId)));
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success;
    }

    public async Task<Result> SaveTextAsync(
        int attemptId, int questionId, IReadOnlyList<string> parts, CancellationToken cancellationToken = default)
    {
        var user = await currentUser.RequireUserAsync();
        await using var context = await contextFactory.CreateAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await LockOpenAsync(context, attemptId, user.Id, cancellationToken))
        {
            return Closed;
        }

        var question = await context.Attempts
            .Where(attempt => attempt.Id == attemptId)
            .SelectMany(attempt => attempt.Exam.Questions)
            .AsNoTracking()
            .SingleOrDefaultAsync(question => question.Id == questionId, cancellationToken);
        if (question is not { IsText: true } || parts.Count != question.ParseKey().Parts.Count)
        {
            return Result.Failure("Невалиден отговор.");
        }

        if (parts.Any(part => part.Length > AttemptText.PartMaxLength))
        {
            return Result.Failure($"Отговорът е по-дълъг от {AttemptText.PartMaxLength} знака.");
        }

        await context.AttemptTexts
            .Where(text => text.AttemptId == attemptId && text.QuestionId == questionId)
            .ExecuteDeleteAsync(cancellationToken);
        if (parts.Any(part => !string.IsNullOrWhiteSpace(part)))
        {
            // PostgreSQL can't store the zero character.
            context.AttemptTexts.Add(new AttemptText(
                attemptId, questionId, parts.Select(part => part.Replace("\0", "", StringComparison.Ordinal).Trim())));
            await context.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return Result.Success;
    }

    public async Task<Result> AssessAsync(int attemptId, int questionId, int points, CancellationToken cancellationToken = default)
    {
        var user = await currentUser.RequireUserAsync();
        var invalid = Result.Failure("Тези точки не могат да бъдат записани.");
        await using var context = await contextFactory.CreateAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        // Updating the row locks it, so two presses at once can't both change the score.
        if (await context.Attempts
            .Where(attempt => attempt.Id == attemptId && attempt.UserId == user.Id && attempt.SubmittedAt != null)
            .ExecuteUpdateAsync(update => update.SetProperty(attempt => attempt.Score, attempt => attempt.Score), cancellationToken) == 0)
        {
            return invalid;
        }

        var attempt = await context.Attempts
            .Include(attempt => attempt.Texts.Where(text => text.QuestionId == questionId))
            .SingleAsync(attempt => attempt.Id == attemptId, cancellationToken);
        var question = await context.Exams
            .Where(exam => exam.Id == attempt.ExamId)
            .SelectMany(exam => exam.Questions)
            .SingleOrDefaultAsync(question => question.Id == questionId, cancellationToken);
        if (question is null || attempt.Texts.Count == 0 || points < 0 || points > question.Points)
        {
            return invalid;
        }

        attempt.Assess(question, points);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success;
    }

    public async Task<Result> SubmitAsync(int attemptId, CancellationToken cancellationToken = default)
    {
        var user = await currentUser.RequireUserAsync();
        await using var context = await contextFactory.CreateAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await LockOpenAsync(context, attemptId, user.Id, cancellationToken))
        {
            return Closed;
        }

        var attempt = await context.Attempts
            .Include(attempt => attempt.Answers)
            .Include(attempt => attempt.Texts)
            .AsSplitQuery()
            .SingleAsync(attempt => attempt.Id == attemptId, cancellationToken);
        var exam = await WithQuestions(context.Exams).SingleAsync(exam => exam.Id == attempt.ExamId, cancellationToken);
        attempt.Submit(exam, Now);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success;
    }

    public async Task<AttemptResult?> GetResultAsync(int attemptId, CancellationToken cancellationToken = default)
    {
        var user = await currentUser.RequireUserAsync();
        await using var context = await contextFactory.CreateAsync(cancellationToken);
        var submitted = Submitted(context, user.Id);
        var attempt = await submitted
            .Where(attempt => attempt.Id == attemptId)
            .Select(ToSummary)
            .SingleOrDefaultAsync(cancellationToken);
        if (attempt is null)
        {
            return null;
        }

        var previous = await submitted
            .Where(other => other.Id != attemptId
                && other.Exam.Subject.Slug == attempt.SubjectSlug
                && other.SubmittedAt <= attempt.SubmittedAt)
            .OrderByDescending(other => other.SubmittedAt)
            .Take(PreviousCount)
            .Select(ToSummary)
            .ToListAsync(cancellationToken);
        return new AttemptResult(attempt, previous);
    }

    public async Task<PagedList<AttemptSummary>> ListMineAsync(int page, CancellationToken cancellationToken = default)
    {
        var user = await currentUser.RequireUserAsync();
        return await ListAsync(user.Id, page, cancellationToken);
    }

    public async Task<PagedList<AttemptSummary>> ListForUserAsync(
        string userId, int page, CancellationToken cancellationToken = default)
    {
        await currentUser.RequireAdminAsync();
        return await ListAsync(userId, page, cancellationToken);
    }

    public async Task<AttemptReview?> GetReviewAsync(int attemptId, CancellationToken cancellationToken = default)
    {
        var user = await currentUser.RequireUserAsync();
        await using var context = await contextFactory.CreateAsync(cancellationToken);
        var attempt = await context.Attempts
            .AsNoTracking()
            .Include(attempt => attempt.Answers)
            .Include(attempt => attempt.Texts)
            .AsSplitQuery()
            .SingleOrDefaultAsync(
                attempt => attempt.Id == attemptId && attempt.SubmittedAt != null && (user.IsAdmin || attempt.UserId == user.Id),
                cancellationToken);
        if (attempt is null)
        {
            return null;
        }

        var exam = await WithQuestions(context.Exams.Include(exam => exam.Subject))
            .SingleAsync(exam => exam.Id == attempt.ExamId, cancellationToken);
        var selected = attempt.Answers.ToLookup(answer => answer.QuestionId, answer => answer.OptionId);
        var summary = new AttemptSummary(
            attempt.Id, exam.Subject.Name, exam.Subject.Slug, Exam.Label(exam.Year, exam.Edition), exam.Slug,
            attempt.SubmittedAt!.Value, attempt.Score, attempt.MaxScore,
            attempt.Texts.Count(text => text.Points == null),
            attempt.Texts.Where(text => text.IsSelfAssessed).Sum(text => text.Points ?? 0));
        var texts = attempt.Texts.ToDictionary(text => text.QuestionId);
        return new AttemptReview(
            summary,
            [.. Numbered(exam).Select(item => Review(
                item.Question, item.Number, [.. selected[item.Question.Id]], texts.GetValueOrDefault(item.Question.Id)))]);
    }

    private static ReviewedQuestion Review(Question question, int? number, HashSet<int> selected, AttemptText? text)
    {
        var outcome = question.Points == 0 ? QuestionOutcome.NotScored
            : question.IsText ? OutcomeOf(question, text)
            : selected.Count == 0 ? QuestionOutcome.Unanswered
            : question.Score(selected) > 0 ? QuestionOutcome.Correct
            : QuestionOutcome.Wrong;
        return new ReviewedQuestion(
            question.Id, number, question.Type, question.Text, question.Points, question.ImageUrl, outcome,
            [.. InOrder(question.Options).Select(option => new ReviewedOption(option.Text, option.IsCorrect, selected.Contains(option.Id)))],
            question.IsText
                ? new ReviewedText(
                    Boxes(question, text),
                    question.Solution ?? (question.SolutionImageUrl is null ? question.ParseKey().Describe() : null),
                    question.SolutionImageUrl, text?.Points, text?.IsSelfAssessed ?? false)
                : null);
    }

    private static QuestionOutcome OutcomeOf(Question question, AttemptText? text) =>
        text is null ? QuestionOutcome.Unanswered
        : text.Points is null ? QuestionOutcome.Waiting
        : text.Points == 0 ? QuestionOutcome.Wrong
        : text.Points == question.Points ? QuestionOutcome.Correct
        : QuestionOutcome.Partial;

    private static IReadOnlyList<TextBox> Boxes(Question question, AttemptText? text)
    {
        if (!question.IsText)
        {
            return [];
        }

        var key = question.ParseKey();
        return [.. key.Parts.Select((part, index) => new TextBox(
            part.Label, text?.Parts.ElementAtOrDefault(index) ?? "", key.CanCheck, part.Items.Count > 1))];
    }

    private static async Task<PagedList<AttemptSummary>> ListAsync(
        IExamerDbContext context, string userId, int page, CancellationToken cancellationToken)
    {
        var attempts = Submitted(context, userId);
        var count = await attempts.CountAsync(cancellationToken);
        page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(count / (double)PageSize)));
        var items = await attempts
            .OrderByDescending(attempt => attempt.SubmittedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(ToSummary)
            .ToListAsync(cancellationToken);
        return new PagedList<AttemptSummary>(items, page, PageSize, count);
    }

    private async Task<PagedList<AttemptSummary>> ListAsync(string userId, int page, CancellationToken cancellationToken)
    {
        await using var context = await contextFactory.CreateAsync(cancellationToken);
        return await ListAsync(context, userId, page, cancellationToken);
    }

    private static IQueryable<Attempt> Submitted(IExamerDbContext context, string userId) =>
        context.Attempts.AsNoTracking().Where(attempt => attempt.UserId == userId && attempt.SubmittedAt != null);

    private static readonly Expression<Func<Attempt, AttemptSummary>> ToSummary = attempt => new AttemptSummary(
        attempt.Id, attempt.Exam.Subject.Name, attempt.Exam.Subject.Slug,
        Exam.Label(attempt.Exam.Year, attempt.Exam.Edition), attempt.Exam.Slug,
        attempt.SubmittedAt!.Value, attempt.Score, attempt.MaxScore,
        attempt.Texts.Count(text => text.Points == null),
        attempt.Texts.Where(text => text.IsSelfAssessed).Sum(text => text.Points ?? 0));

    private static IQueryable<Exam> WithQuestions(IQueryable<Exam> exams) =>
        exams.AsNoTracking()
            .Include(exam => exam.Questions.OrderBy(question => question.Number))
            .ThenInclude(question => question.Options)
            .AsSplitQuery();

    private static Task<Attempt?> FindOpenAsync(
        IExamerDbContext context, string userId, int examId, CancellationToken cancellationToken) =>
        context.Attempts
            .Include(attempt => attempt.Answers)
            .Include(attempt => attempt.Texts)
            .AsSplitQuery()
            .SingleOrDefaultAsync(
                attempt => attempt.UserId == userId && attempt.ExamId == examId && attempt.SubmittedAt == null, cancellationToken);

    /// <summary>
    /// Updating the row locks it until the transaction ends, so an answer can't be saved while the attempt is being submitted.
    /// </summary>
    private async Task<bool> LockOpenAsync(IExamerDbContext context, int attemptId, string userId, CancellationToken cancellationToken)
    {
        var now = Now;
        return await context.Attempts
            .Where(attempt => attempt.Id == attemptId && attempt.UserId == userId && attempt.SubmittedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(attempt => attempt.LastActivityAt, now), cancellationToken) == 1;
    }

    /// <summary>Reading texts are not questions, so they don't get a number.</summary>
    private static IEnumerable<(Question Question, int? Number)> Numbered(Exam exam)
    {
        var number = 0;
        foreach (var question in exam.Questions.OrderBy(question => question.Number))
        {
            yield return (question, question.Type == QuestionType.ReadingText ? null : ++number);
        }
    }

    private static IEnumerable<AnswerOption> InOrder(IEnumerable<AnswerOption> options) => options.OrderBy(option => option.Position);
}
