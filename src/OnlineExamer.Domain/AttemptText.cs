namespace OnlineExamer.Domain;

/// <summary>What a student wrote for one open question.</summary>
public class AttemptText
{
    public const int PartMaxLength = 4000;

    private AttemptText()
    {
    }

    public AttemptText(int attemptId, int questionId, IEnumerable<string> parts)
    {
        AttemptId = attemptId;
        QuestionId = questionId;
        Parts = [.. parts];
    }

    public int AttemptId { get; private set; }

    public int QuestionId { get; private set; }

    /// <summary>The text of each part of the question, empty where the student wrote nothing.</summary>
    public List<string> Parts { get; private set; } = [];

    /// <summary>Null until the attempt is submitted, and then while the student has to compare it with the official answer.</summary>
    public int? Points { get; internal set; }

    /// <summary>The student gave the points, not the site.</summary>
    public bool IsSelfAssessed { get; internal set; }

    /// <summary>The points from the site, or null when the student has to compare the answer with the official one.</summary>
    internal int? Grade(Question question)
    {
        var key = question.ParseKey();
        return key.CanCheck ? key.Score(Parts, question.Points) : null;
    }

    /// <summary>
    /// Gives the points again for a changed question. A better key can only help: the answer keeps its share of the points,
    /// because it was written for the old key, which can have had other parts. Points that the student gave stay as they
    /// are, up to the new maximum.
    /// </summary>
    internal void Regrade(Question question, Question newer)
    {
        if (Points is not { } old)
        {
            Points = Grade(newer);
        }
        else if (IsSelfAssessed)
        {
            Points = Math.Min(old, newer.Points);
        }
        else
        {
            var share = (int)Math.Round((double)old * newer.Points / question.Points, MidpointRounding.AwayFromZero);
            Points = Math.Max(share, Grade(newer) ?? 0);
        }
    }
}
