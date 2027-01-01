namespace OnlineExamer.Domain;

/// <summary>One past exam. There is at most one for each subject and year.</summary>
public class Exam
{
    public const int MinYear = 1990;

    private Exam()
    {
    }

    public Exam(Subject subject, int year, DateTime createdAt)
    {
        Subject = subject;
        SubjectId = subject.Id;
        Year = year;
        CreatedAt = createdAt;
    }

    public int Id { get; private set; }

    public int SubjectId { get; private set; }

    public Subject Subject { get; private set; } = null!;

    public int Year { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public List<Question> Questions { get; private set; } = [];

    public List<Attempt> Attempts { get; private set; } = [];

    /// <summary>The points a perfect attempt gets.</summary>
    public int MaxScore => Questions.Where(question => question.IsScored).Sum(question => question.Points);

    public static bool IsValidYear(int year, DateTime now) => year >= MinYear && year <= now.Year;

    /// <summary>Adds a question at the end and numbers it.</summary>
    public void AddQuestion(Question question)
    {
        question.Number = Questions.Count + 1;
        Questions.Add(question);
    }
}
