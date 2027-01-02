namespace OnlineExamer.Application.Exams.Models;

/// <summary>What anyone can see about an exam. It must never say which options are correct.</summary>
public sealed record ExamPreview(
    ExamSummary Exam, int MaxScore, IReadOnlyList<SampleQuestion> Samples, IReadOnlyList<ExamSummary> Others);
