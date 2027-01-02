using OnlineExamer.Application.Attempts.Models;
using OnlineExamer.Application.Common;

namespace OnlineExamer.Application.Attempts;

public interface IAttemptService
{
    /// <summary>Whether the student started this exam and has not submitted it.</summary>
    Task<bool> HasOpenAsync(string subjectSlug, string examSlug, CancellationToken cancellationToken = default);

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
