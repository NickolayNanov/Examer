namespace OnlineExamer.Application.Attempts.Models;

/// <summary>An exam as a student solves it. It must never say which options are correct.</summary>
public sealed record OpenAttempt(int Id, string SubjectName, string ExamLabel, IReadOnlyList<OpenQuestion> Questions);
