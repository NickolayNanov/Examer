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

            text.Points = text.Grade(question);
            Score += text.Points ?? 0;
            if (text.Points is null)
            {
                MaxScore -= question.Points;
            }
        }

        SubmittedAt = now;
    }

    /// <summary>
    /// The open question has a new answer key or other points, so the score and the maximum of a submitted attempt change
    /// with it.
    /// </summary>
    /// <param name="countsUnanswered">The maximum has the points of the open questions that the student left empty.</param>
    internal void Regrade(Question question, Question newer, bool countsUnanswered)
    {
        if (SubmittedAt is null)
        {
            return;
        }

        if (Texts.Find(text => text.QuestionId == question.Id) is not { } text)
        {
            MaxScore += countsUnanswered ? newer.Points - question.Points : 0;
            return;
        }

        if (text.Points is { } oldPoints)
        {
            Score -= oldPoints;
            MaxScore -= question.Points;
        }

        text.Regrade(question, newer);
        if (text.Points is { } newPoints)
        {
            Score += newPoints;
            MaxScore += newer.Points;
        }
    }

    /// <summary>
    /// Whether the maximum is the one of the whole exam. Attempts from before open questions could be answered have a
    /// lower one, and it stays.
    /// </summary>
    internal bool CountsAllQuestions(Exam exam)
    {
        var waiting = Texts.Where(text => text.Points is null).Select(text => text.QuestionId).ToHashSet();
        return MaxScore == exam.MaxScore - exam.Questions.Where(question => waiting.Contains(question.Id)).Sum(question => question.Points);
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
