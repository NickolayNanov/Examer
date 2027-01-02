namespace OnlineExamer.Domain;

/// <summary>A school subject, such as "Биология". Exams link to it.</summary>
public class Subject
{
    public const int NameMaxLength = 100;

    private Subject()
    {
    }

    public Subject(string name)
        : this(name, SlugGenerator.Create(name))
    {
    }

    public Subject(string name, string slug)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(slug);
        Name = name.Trim();
        Slug = slug;
    }

    public int Id { get; private set; }

    public string Name { get; private set; } = "";

    /// <summary>The name used in addresses, such as "biologia".</summary>
    public string Slug { get; private set; } = "";

    public List<Exam> Exams { get; private set; } = [];
}
