using OnlineExamer.Domain;

namespace OnlineExamer.Infrastructure.Seeding;

/// <summary>An exam that was just read from its file.</summary>
/// <param name="IsKnown">The file was loaded into this database before.</param>
/// <param name="IsLinked">The database already knew which exam came from this file.</param>
internal sealed record LoadedExam(SeededExam Seeded, Exam Exam, bool IsKnown, bool IsLinked);
