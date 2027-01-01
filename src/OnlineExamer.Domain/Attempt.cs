namespace OnlineExamer.Domain;

/// <summary>One student solving one exam. It is open until it is submitted.</summary>
public class Attempt
{
    private Attempt()
    {
    }

    public Attempt(string userId, int examId, DateTime startedAt)
    {
        UserId = userId;
        ExamId = examId;
        StartedAt = startedAt;
        LastActivityAt = startedAt;
    }

    public int Id { get; private set; }

    public string UserId { get; private set; } = "";

    public int ExamId { get; private set; }

    public Exam Exam { get; private set; } = null!;

    public DateTime StartedAt { get; private set; }

    public DateTime LastActivityAt { get; private set; }

    public DateTime? SubmittedAt { get; private set; }

    public int Score { get; private set; }

    /// <summary>The most points the exam gave when the attempt was submitted.</summary>
    public int MaxScore { get; private set; }

    public List<AttemptAnswer> Answers { get; private set; } = [];

    public void Submit(Exam exam, DateTime now)
    {
        if (SubmittedAt is not null)
        {
            throw new InvalidOperationException("The attempt is already submitted.");
        }

        var selected = Answers.ToLookup(answer => answer.QuestionId, answer => answer.OptionId);
        Score = exam.Questions.Sum(question => question.Score(selected[question.Id]));
        MaxScore = exam.MaxScore;
        SubmittedAt = now;
    }
}
