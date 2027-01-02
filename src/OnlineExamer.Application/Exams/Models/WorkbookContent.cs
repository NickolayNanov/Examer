namespace OnlineExamer.Application.Exams.Models;

public sealed record WorkbookContent(IReadOnlyList<QuestionDraft> Questions, IReadOnlyList<string> Errors);
