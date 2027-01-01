using OnlineExamer.Domain;

namespace OnlineExamer.Application.Exams.Models;

public sealed record QuestionDraft(
    QuestionType Type, string Text, int Points, IReadOnlyList<OptionDraft> Options, string? ImageUrl = null,
    string? AnswerKey = null, string? Solution = null, string? SolutionImageUrl = null);
