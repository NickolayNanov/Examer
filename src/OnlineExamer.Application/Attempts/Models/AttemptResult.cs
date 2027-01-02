namespace OnlineExamer.Application.Attempts.Models;

/// <param name="Previous">The student's five latest earlier attempts in the same subject.</param>
public sealed record AttemptResult(AttemptSummary Attempt, IReadOnlyList<AttemptSummary> Previous);
