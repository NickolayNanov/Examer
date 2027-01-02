using OnlineExamer.Application.Exams.Models;

namespace OnlineExamer.Application.Exams;

public interface IExamWorkbookReader
{
    /// <summary>Reads the questions from an Excel file. Each error names the row it is about.</summary>
    WorkbookContent Read(Stream workbook);
}
