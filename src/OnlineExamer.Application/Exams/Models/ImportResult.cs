namespace OnlineExamer.Application.Exams.Models;

public sealed record ImportResult(
    ImportStatus Status, string SubjectName = "", string Label = "", int QuestionCount = 0, IReadOnlyList<string>? Errors = null)
{
    public static ImportResult Failure(params IReadOnlyList<string> errors) => new(ImportStatus.Failed, Errors: errors);
}
