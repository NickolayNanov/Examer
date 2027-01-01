namespace OnlineExamer.Domain;

public class AnswerOption
{
    private AnswerOption()
    {
    }

    internal AnswerOption(int position, string text, bool isCorrect)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        Position = position;
        Text = text.Trim();
        IsCorrect = isCorrect;
    }

    public int Id { get; private set; }

    public int QuestionId { get; private set; }

    /// <summary>The position in the question, starting at 1.</summary>
    public int Position { get; private set; }

    public string Text { get; private set; } = "";

    public bool IsCorrect { get; private set; }

    internal void CopyFrom(AnswerOption newer) => (Text, IsCorrect) = (newer.Text, newer.IsCorrect);
}
