namespace OnlineExamer.Domain;

/// <summary>One past exam. There is at most one for each subject, year and edition.</summary>
public class Exam
{
    public const int MinYear = 1990;
    public const int EditionMaxLength = 60;

    private Exam()
    {
    }

    public Exam(Subject subject, int year, string edition, DateTime createdAt)
    {
        Subject = subject;
        SubjectId = subject.Id;
        Year = year;
        Edition = edition.Trim();
        Slug = Edition.Length == 0 ? $"{year}" : $"{year}-{SlugGenerator.Create(Edition)}";
        CreatedAt = createdAt;
    }

    public int Id { get; private set; }

    public int SubjectId { get; private set; }

    public Subject Subject { get; private set; } = null!;

    public int Year { get; private set; }

    /// <summary>Which exam of the year it is, such as "август" or "ниво B2". Empty for the main one in May.</summary>
    public string Edition { get; private set; } = "";

    /// <summary>The year and edition as used in addresses, such as "2019" or "2019-avgust".</summary>
    public string Slug { get; private set; } = "";

    public DateTime CreatedAt { get; private set; }

    public List<Question> Questions { get; private set; } = [];

    public List<Attempt> Attempts { get; private set; } = [];

    /// <summary>The points a perfect attempt gets.</summary>
    public int MaxScore => Questions.Where(question => question.IsScored).Sum(question => question.Points);

    /// <summary>The year and edition for people, such as "2019 г., август".</summary>
    public static string Label(int year, string edition) => edition.Length == 0 ? $"{year} г." : $"{year} г., {edition}";

    public static bool IsValidYear(int year, DateTime now) => year >= MinYear && year <= now.Year;

    /// <summary>Adds a question at the end and numbers it.</summary>
    public void AddQuestion(Question question)
    {
        question.Number = Questions.Count + 1;
        Questions.Add(question);
    }
}
