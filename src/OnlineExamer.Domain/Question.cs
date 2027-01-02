namespace OnlineExamer.Domain;

public class Question
{
    public const int MinOptions = 2;
    public const int MaxPoints = 100;
    public const int MaxOpenPoints = 30;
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
        ImageUrl = Clean(imageUrl);
    }

    public int Id { get; private set; }

    public int ExamId { get; private set; }

    /// <summary>The position in the exam, starting at 1.</summary>
    public int Number { get; internal set; }

    public QuestionType Type { get; private set; }

    public string Text { get; private set; } = "";

    public int Points { get; private set; }

    public string? ImageUrl { get; private set; }

    /// <summary>The accepted answers to an open question, in the format of <see cref="Domain.AnswerKey"/>.</summary>
    public string? AnswerKey { get; private set; }

    /// <summary>The official answer to an open question, for people.</summary>
    public string? Solution { get; private set; }

    public string? SolutionImageUrl { get; private set; }

    public List<AnswerOption> Options { get; private set; } = [];

    public bool IsChoice => Type is QuestionType.SingleChoice or QuestionType.MultipleChoice;

    /// <summary>An open question that is answered on the site. Essays have no points and are written on paper.</summary>
    public bool IsText => Type == QuestionType.Open && Points > 0;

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

    /// <summary>A question to answer on paper, such as an essay.</summary>
    public static Question Open(string text, string? imageUrl = null) => new(QuestionType.Open, text, 0, imageUrl);

    /// <summary>An open question with an official answer. The site or the student gives the points.</summary>
    public static Question Open(
        string text, int points, string? answerKey, string? solution, string? solutionImageUrl = null, string? imageUrl = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(points, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(points, MaxOpenPoints);
        var question = new Question(QuestionType.Open, text, points, imageUrl)
        {
            AnswerKey = Clean(answerKey),
            Solution = Clean(solution),
            SolutionImageUrl = Clean(solutionImageUrl),
        };
        if (question is { Solution: null, SolutionImageUrl: null } && !question.ParseKey().CanCheck)
        {
            throw new ArgumentException("An open question with points needs an official answer.", nameof(solution));
        }

        return question;
    }

    public static Question ReadingText(string text, string? imageUrl = null) => new(QuestionType.ReadingText, text, 0, imageUrl);

    /// <summary>All the points for exactly the correct options, otherwise none.</summary>
    public int Score(IEnumerable<int> selectedOptionIds) =>
        IsChoice && Options.Where(option => option.IsCorrect).Select(option => option.Id).ToHashSet().SetEquals(selectedOptionIds)
            ? Points
            : 0;

    public AnswerKey ParseKey() => Domain.AnswerKey.Parse(AnswerKey);

    /// <summary>Takes over everything from a newer version of the same question, so the answers given to it stay.</summary>
    internal void CopyFrom(Question newer)
    {
        Type = newer.Type;
        Text = newer.Text;
        Points = newer.Points;
        ImageUrl = newer.ImageUrl;
        AnswerKey = newer.AnswerKey;
        Solution = newer.Solution;
        SolutionImageUrl = newer.SolutionImageUrl;
        foreach (var (option, other) in Options.OrderBy(option => option.Position).Zip(newer.Options.OrderBy(option => option.Position)))
        {
            option.CopyFrom(other);
        }
    }

    /// <summary>Whether answers given to this question mean the same for the other one.</summary>
    internal bool FitsAnswersOf(Question other) =>
        Type == other.Type
        && Points == other.Points
        && Options.OrderBy(option => option.Position).Select(option => option.IsCorrect)
            .SequenceEqual(other.Options.OrderBy(option => option.Position).Select(option => option.IsCorrect));

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
