namespace OnlineExamer.Application.Exams.Models;

public sealed record ExamDraft(int SubjectId, int Year, IReadOnlyList<QuestionDraft> Questions);
