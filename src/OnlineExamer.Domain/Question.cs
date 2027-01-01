namespace OnlineExamer.Domain;

public class Question
{
    public const int MinOptions = 2;
    public const int MaxPoints = 100;
    public const int ImageUrlMaxLength = 2000;

    private Question()
    {
    }

    private Question(QuestionType type, string text, int points, string? imageUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        Type = type;
        Text = text.Trim();
        Points = points;
        ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim();
    }

    public int Id { get; private set; }

    public int ExamId { get; private set; }

    /// <summary>The position in the exam, starting at 1.</summary>
    public int Number { get; internal set; }

    public QuestionType Type { get; private set; }

    public string Text { get; private set; } = "";

    public int Points { get; private set; }

    public string? ImageUrl { get; private set; }

    public List<AnswerOption> Options { get; private set; } = [];

    public bool IsScored => Type is QuestionType.SingleChoice or QuestionType.MultipleChoice;

    public static Question Choice(
        QuestionType type, string text, int points, IReadOnlyList<(string Text, bool IsCorrect)> options, string? imageUrl = null)
    {
        if (type is not (QuestionType.SingleChoice or QuestionType.MultipleChoice))
        {
            throw new ArgumentOutOfRangeException(nameof(type), type, "Only choice questions have options.");
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(points, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(points, MaxPoints);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.Count, MinOptions);

        var correct = options.Count(option => option.IsCorrect);
        if (correct == 0 || (type == QuestionType.SingleChoice && correct != 1))
        {
            throw new ArgumentException("The number of correct options does not fit the question type.", nameof(options));
        }

        var question = new Question(type, text, points, imageUrl);
        question.Options.AddRange(options.Select((option, index) => new AnswerOption(index + 1, option.Text, option.IsCorrect)));
        return question;
    }

    public static Question Open(string text, string? imageUrl = null) => new(QuestionType.Open, text, 0, imageUrl);

    public static Question ReadingText(string text, string? imageUrl = null) => new(QuestionType.ReadingText, text, 0, imageUrl);

    /// <summary>All the points for exactly the correct options, otherwise none.</summary>
    public int Score(IEnumerable<int> selectedOptionIds) =>
        IsScored && Options.Where(option => option.IsCorrect).Select(option => option.Id).ToHashSet().SetEquals(selectedOptionIds)
            ? Points
            : 0;
}
