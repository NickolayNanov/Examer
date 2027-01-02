namespace OnlineExamer.Domain;

/// <summary>One option that a student picked.</summary>
public class AttemptAnswer
{
    private AttemptAnswer()
    {
    }

    public AttemptAnswer(int attemptId, int questionId, int optionId)
    {
        AttemptId = attemptId;
        QuestionId = questionId;
        OptionId = optionId;
    }

    public int AttemptId { get; private set; }

    public int QuestionId { get; private set; }

    public int OptionId { get; private set; }
}
