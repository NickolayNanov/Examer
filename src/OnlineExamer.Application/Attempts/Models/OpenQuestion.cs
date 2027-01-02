using OnlineExamer.Domain;

namespace OnlineExamer.Application.Attempts.Models;

/// <param name="Number">The number shown to the student, or null for a reading text.</param>
public sealed record OpenQuestion(
    int Id, int? Number, QuestionType Type, string Text, int Points, string? ImageUrl,
    IReadOnlyList<OpenOption> Options, IReadOnlyList<int> SelectedOptionIds,
    IReadOnlyList<TextBox> Boxes);
