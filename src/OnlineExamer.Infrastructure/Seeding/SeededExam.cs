namespace OnlineExamer.Infrastructure.Seeding;

/// <summary>An exam file that was loaded once. It is not loaded again, so exams that an admin deletes don't come back.</summary>
internal sealed class SeededExam
{
    public required string FileName { get; init; }

    /// <summary>Empty for a file that was loaded before the site kept this.</summary>
    public string ContentHash { get; set; } = "";

    /// <summary>The exam from this file. Null after an admin deleted or replaced it.</summary>
    public int? ExamId { get; set; }
}
