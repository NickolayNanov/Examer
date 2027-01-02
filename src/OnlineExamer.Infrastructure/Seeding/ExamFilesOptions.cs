namespace OnlineExamer.Infrastructure.Seeding;

public sealed class ExamFilesOptions
{
    /// <summary>The folder with the Excel files. Empty means that the exams already in the database are used as they are.</summary>
    public string Path { get; set; } = "";
}
