namespace OnlineExamer.Application.Attempts.Models;

/// <param name="Solution">The official answer, unless it is only a picture.</param>
/// <param name="Points">Null while nobody gave points.</param>
public sealed record ReviewedText(
    IReadOnlyList<TextBox> Boxes, string? Solution, string? SolutionImageUrl, int? Points, bool IsSelfAssessed);
