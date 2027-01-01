namespace OnlineExamer.Application.Attempts.Models;

public sealed record AttemptSummary(
    int Id, string SubjectName, string SubjectSlug, string ExamLabel, string ExamSlug, DateTime SubmittedAt, int Score, int MaxScore,
    int WaitingCount, int SelfAssessedPoints)
{
    public int Percentage => MaxScore == 0 ? 0 : (int)Math.Round(100.0 * Score / MaxScore, MidpointRounding.AwayFromZero);
}
