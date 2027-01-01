namespace OnlineExamer.Application.Attempts.Models;

public enum QuestionOutcome
{
    NotScored,
    Correct,
    Partial,
    Wrong,
    Unanswered,

    /// <summary>The student has to compare the answer with the official one.</summary>
    Waiting,
}
