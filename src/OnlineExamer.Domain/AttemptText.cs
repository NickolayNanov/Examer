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
    public int? Points { get; private set; }

    /// <summary>The student gave the points, not the site.</summary>
    public bool IsSelfAssessed { get; private set; }

    /// <summary>
    /// Which part of the points the answer earned, from 0 to 1. The points are rounded, so they can't tell it exactly when
    /// the question gets other points later.
    /// </summary>
    public double? EarnedShare { get; private set; }

    /// <summary>Gives the points, unless the student has to compare the answer with the official one.</summary>
    internal void Grade(Question question)
    {
        var key = question.ParseKey();
        if (key.CanCheck)
        {
            SetShare(key.Share(Parts), question);
        }
    }

    /// <summary>The student gives the points.</summary>
    internal void Assess(Question question, int points)
    {
        SetShare((double)points / question.Points, question);
        IsSelfAssessed = true;
    }

    /// <summary>
    /// Gives the points again for a changed question. A better key can only help: the answer keeps the share that it
    /// earned, because it was written for the old key, which can have had other parts.
    /// </summary>
    internal void Regrade(Question newer)
    {
        if (EarnedShare is not { } earned)
        {
            Grade(newer);
            return;
        }

        var key = newer.ParseKey();
        SetShare(IsSelfAssessed || !key.CanCheck ? earned : Math.Max(earned, key.Share(Parts)), newer);
    }

    private void SetShare(double share, Question question)
    {
        EarnedShare = share;
        Points = AnswerKey.PointsFor(share, question.Points);
    }
}
