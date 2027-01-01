namespace OnlineExamer.Infrastructure.Seeding;

/// <summary>An exam file that was loaded once. It is not loaded again, so exams that an admin deletes don't come back.</summary>
internal sealed class SeededExam
{
    public required string FileName { get; init; }
}
