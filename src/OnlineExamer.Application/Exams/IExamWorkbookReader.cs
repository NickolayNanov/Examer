namespace OnlineExamer.Application.Exams;

public sealed record WorkbookContent(IReadOnlyList<QuestionDraft> Questions, IReadOnlyList<string> Errors);

public interface IExamWorkbookReader
{
    /// <summary>Reads the questions from an Excel file. Each error names the row it is about.</summary>
    WorkbookContent Read(Stream workbook);
}
