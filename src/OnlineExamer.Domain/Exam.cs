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
    public int MaxScore => Questions.Sum(question => question.Points);

    /// <summary>The year and edition for people, such as "2019 г., август".</summary>
    public static string Label(int year, string edition) => edition.Length == 0 ? $"{year} г." : $"{year} г., {edition}";

    public static bool IsValidYear(int year, DateTime now) => year >= MinYear && year <= now.Year;

    /// <summary>Adds a question at the end and numbers it.</summary>
    public void AddQuestion(Question question)
    {
        question.Number = Questions.Count + 1;
        Questions.Add(question);
    }

    /// <summary>
    /// Brings the exam up to date with a newer version of its file and keeps the answers that students gave. It does
    /// nothing and returns false when the multiple-choice questions are not the same ones.
    /// </summary>
    /// <remarks>The attempts and their written answers must be loaded. An open question that has answers never goes away.</remarks>
    public bool TryUpdate(Exam newer)
    {
        var old = Questions.OrderBy(question => question.Number).ToList();
        var oldChoices = old.Where(question => question.IsChoice).ToList();
        var newChoices = newer.Questions.Where(question => question.IsChoice).ToList();
        var sameLayout = old.Select(question => question.Type).SequenceEqual(newer.Questions.Select(question => question.Type));
        if (oldChoices.Count != newChoices.Count
            || !oldChoices.Zip(newChoices).All(pair => pair.First.FitsAnswersOf(pair.Second))
            || (!sameLayout && Attempts.Any(attempt => attempt.Texts.Count > 0)))
        {
            return false;
        }

        if (sameLayout)
        {
            var complete = Attempts.Where(attempt => attempt.CountsAllQuestions(this)).ToHashSet();
            foreach (var (question, other) in old.Zip(newer.Questions))
            {
                if (question.IsText && (question.Points != other.Points || question.AnswerKey != other.AnswerKey))
                {
                    Attempts.ForEach(attempt => attempt.Regrade(question, other, complete.Contains(attempt)));
                }

                question.CopyFrom(other);
            }

            return true;
        }

        var choices = new Queue<Question>(oldChoices);
        Questions.Clear();
        foreach (var other in newer.Questions.ToList())
        {
            var question = other;
            if (other.IsChoice)
            {
                question = choices.Dequeue();
                question.CopyFrom(other);
            }

            AddQuestion(question);
        }

        return true;
    }
}
