using OnlineExamer.Domain;

namespace OnlineExamer.Application.Attempts.Models;

public sealed record ReviewedQuestion(
    int Id, int? Number, QuestionType Type, string Text, int Points, string? ImageUrl,
    QuestionOutcome Outcome, IReadOnlyList<ReviewedOption> Options, ReviewedText? Written);
