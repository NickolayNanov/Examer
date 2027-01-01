namespace OnlineExamer.Application.Exams.Models;

public sealed record SampleQuestion(int Id, string Text, string? ImageUrl, IReadOnlyList<string> Options);
