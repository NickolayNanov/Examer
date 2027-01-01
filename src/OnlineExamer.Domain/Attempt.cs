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

    /// <summary>The most points the exam gives, without the written answers that still wait for the student's points.</summary>
    public int MaxScore { get; private set; }

    public List<AttemptAnswer> Answers { get; private set; } = [];

    public List<AttemptText> Texts { get; private set; } = [];

    public void Submit(Exam exam, DateTime now)
    {
        if (SubmittedAt is not null)
        {
            throw new InvalidOperationException("The attempt is already submitted.");
        }

        var selected = Answers.ToLookup(answer => answer.QuestionId, answer => answer.OptionId);
        Score = exam.Questions.Sum(question => question.Score(selected[question.Id]));
        MaxScore = exam.MaxScore;
        foreach (var question in exam.Questions.Where(question => question.IsText))
        {
            if (Texts.Find(text => text.QuestionId == question.Id) is not { } text)
            {
                continue;
            }

            var key = question.ParseKey();
            if (key.CanCheck)
            {
                text.Points = key.Score(text.Parts, question.Points);
                Score += text.Points.Value;
            }
            else
            {
                MaxScore -= question.Points;
            }
        }

        SubmittedAt = now;
    }

    /// <summary>The student compared an answer with the official one and gives the points for it.</summary>
    public void Assess(Question question, int points)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(points);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(points, question.Points);
        if (SubmittedAt is null || Texts.Find(text => text.QuestionId == question.Id) is not { } text)
        {
            throw new InvalidOperationException("Only the written answers of a submitted attempt can be assessed.");
        }

        if (text.Points is null)
        {
            MaxScore += question.Points;
        }

        Score += points - (text.Points ?? 0);
        text.Points = points;
        text.IsSelfAssessed = true;
    }
}
