using ClosedXML.Excel;
using OnlineExamer.Application.Exams;
using OnlineExamer.Domain;
using OnlineExamer.Infrastructure.Excel;

namespace OnlineExamer.UnitTests;

public class ExamWorkbookReaderTests
{
    private readonly ExamWorkbookReader reader = new();

    public static TheoryData<string> SeededFiles =>
        [.. typeof(ExamWorkbookReader).Assembly.GetManifestResourceNames().Where(name => name.EndsWith(".xlsx", StringComparison.Ordinal))];

    [Theory]
    [MemberData(nameof(SeededFiles))]
    public void Every_exam_in_the_app_is_read_without_errors(string file)
    {
        using var workbook = typeof(ExamWorkbookReader).Assembly.GetManifestResourceStream(file)!;

        var content = reader.Read(workbook);

        Assert.Empty(content.Errors);
        var scored = content.Questions.Where(question => question.Type == QuestionType.SingleChoice).ToList();
        Assert.Equal(30, scored.Count);
        Assert.Equal(30, scored.Sum(question => question.Points));
        Assert.All(scored, question => Assert.Equal(4, question.Options.Count));
        Assert.DoesNotContain(scored.SelectMany(question => question.Options), option => option.Text.Contains("А)", StringComparison.Ordinal));
    }

    [Fact]
    public void There_are_twelve_exams() => Assert.Equal(12, SeededFiles.Count);

    [Fact]
    public void Each_kind_of_row_becomes_the_right_question()
    {
        var content = Read(
            ["1. Столицата е:", "А) София", "Б) Варна", "", "", 1, 2, 1, 0, ""],
            ["2. Четни са:", "1", "2", "3", "4", "2, 4", 3, 0, 0, "https://example.com/a.png"],
            ["Къде е грешката?", "А)", "Б)", "В", "Г)", 3, 1, 1, 0, ""],
            ["ТЕКСТ 1 ...", "", "", "", "", "", "", "", "", ""],
            ["Напишете есе.", "", "", "", "", "", "", "", "", ""]);

        Assert.Empty(content.Errors);
        Assert.Equal(
            [QuestionType.SingleChoice, QuestionType.MultipleChoice, QuestionType.SingleChoice, QuestionType.ReadingText, QuestionType.Open],
            content.Questions.Select(question => question.Type));
        Assert.Equal("Столицата е:", content.Questions[0].Text);
        Assert.Equal([new("София", true), new("Варна", false)], content.Questions[0].Options);
        Assert.Equal([false, true, false, true], content.Questions[1].Options.Select(option => option.IsCorrect));
        Assert.Equal("https://example.com/a.png", content.Questions[1].ImageUrl);
        Assert.Equal(["А", "Б", "В", "Г"], content.Questions[2].Options.Select(option => option.Text));
    }

    [Fact]
    public void Errors_name_the_row()
    {
        var content = Read(
            ["Добър", "a", "b", "", "", 1, 1, 1, 0, ""],
            ["Грешен номер", "a", "b", "", "", 5, 1, 1, 0, ""],
            ["Без точки", "a", "b", "", "", 1, "много", 1, 0, ""]);

        Assert.Equal(2, content.Errors.Count);
        Assert.StartsWith("Ред 3:", content.Errors[0]);
        Assert.StartsWith("Ред 4:", content.Errors[1]);
    }

    [Fact]
    public void A_file_that_is_not_a_workbook_is_an_error_and_not_a_crash() =>
        Assert.Single(reader.Read(new MemoryStream("not a workbook"u8.ToArray())).Errors);

    private WorkbookContent Read(params object[][] rows)
    {
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet();
        sheet.Cell(1, 1).Value = "Въпрос";
        for (var row = 0; row < rows.Length; row++)
        {
            for (var column = 0; column < rows[row].Length; column++)
            {
                sheet.Cell(row + 2, column + 1).Value = XLCellValue.FromObject(rows[row][column]);
            }
        }

        using var stream = new MemoryStream();
        book.SaveAs(stream);
        stream.Position = 0;
        return reader.Read(stream);
    }
}
