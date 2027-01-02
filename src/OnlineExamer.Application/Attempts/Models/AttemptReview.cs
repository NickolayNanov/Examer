namespace OnlineExamer.Application.Attempts.Models;

public sealed record AttemptReview(AttemptSummary Attempt, IReadOnlyList<ReviewedQuestion> Questions);
