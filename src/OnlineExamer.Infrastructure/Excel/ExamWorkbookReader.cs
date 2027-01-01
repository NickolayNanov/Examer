using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using OnlineExamer.Application.Exams;
using OnlineExamer.Application.Exams.Models;
using OnlineExamer.Domain;

namespace OnlineExamer.Infrastructure.Excel;

/// <summary>
/// Reads the first sheet. Row 1 holds headings. The columns are: question, answers 1 to 4, correct answer (for several,
/// "1, 3"), points, single answer (1 or 0), open answer (not used), image address, official answer and its image address.
/// A row with no answers is a reading text when it starts with "ТЕКСТ", otherwise an open question. Its correct answer is
/// written in the format of <see cref="AnswerKey"/>.
/// </summary>
internal sealed partial class ExamWorkbookReader : IExamWorkbookReader
{
    private const int QuestionColumn = 1;
    private const int FirstAnswerColumn = 2;
    private const int LastAnswerColumn = 5;
    private const int CorrectColumn = 6;
    private const int PointsColumn = 7;
    private const int SingleAnswerColumn = 8;
    private const int ImageColumn = 10;
    private const int SolutionColumn = 11;
    private const int SolutionImageColumn = 12;
    private const int MaxRows = 500;
    private const int MaxErrors = 20;

    public WorkbookContent Read(Stream workbook)
    {
        XLWorkbook book;
        try
        {
            book = new XLWorkbook(workbook);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // The library throws many different exceptions for a file that is not a valid workbook.
            return new WorkbookContent([], ["Файлът не е валиден Excel файл (.xlsx)."]);
        }

        using (book)
        {
            return ReadSheet(book.Worksheets.First());
        }
    }

    private static WorkbookContent ReadSheet(IXLWorksheet sheet)
    {
        var questions = new List<QuestionDraft>();
        var errors = new List<string>();
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
        if (lastRow > MaxRows)
        {
            return new WorkbookContent([], [$"Файлът има повече от {MaxRows} реда."]);
        }

        for (var number = 2; number <= lastRow && errors.Count < MaxErrors; number++)
        {
            var row = sheet.Row(number);
            if (row.Cells(QuestionColumn, ImageColumn).All(cell => Text(cell).Length == 0))
            {
                continue;
            }

            var draft = ReadRow(row, out var rowErrors);
            if (rowErrors.Count == 0)
            {
                rowErrors = QuestionDraftValidator.Validate(draft);
            }

            errors.AddRange(rowErrors.Select(error => $"Ред {number}: {error}"));
            questions.Add(draft);
        }

        return new WorkbookContent(questions, errors);
    }

    private static QuestionDraft ReadRow(IXLRow row, out IReadOnlyList<string> errors)
    {
        errors = [];
        var text = QuestionNumber().Replace(Text(row.Cell(QuestionColumn)), "");
        var image = Text(row.Cell(ImageColumn)) is { Length: > 0 } address ? address : null;
        var answers = Enumerable.Range(FirstAnswerColumn, LastAnswerColumn - FirstAnswerColumn + 1)
            .Select(column => AnswerText(Text(row.Cell(column))))
            .ToList();
        if (answers.All(answer => answer.Length == 0))
        {
            var type = text.StartsWith("ТЕКСТ", StringComparison.Ordinal) ? QuestionType.ReadingText : QuestionType.Open;
            if (type == QuestionType.ReadingText)
            {
                return new QuestionDraft(type, text, 0, [], image);
            }

            var openPoints = 0;
            if (Text(row.Cell(PointsColumn)) is { Length: > 0 } value && !TryNumber(value, out openPoints))
            {
                errors = ["Точките трябва да са цяло число."];
            }

            return new QuestionDraft(
                type, text, openPoints, [], image,
                Text(row.Cell(CorrectColumn)), Text(row.Cell(SolutionColumn)), Text(row.Cell(SolutionImageColumn)));
        }

        var problems = new List<string>();
        while (answers[^1].Length == 0)
        {
            answers.RemoveAt(answers.Count - 1);
        }

        var correct = new HashSet<int>();
        foreach (var part in Text(row.Cell(CorrectColumn)).Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries))
        {
            if (!TryNumber(part, out var position) || position < 1 || position > answers.Count)
            {
                problems.Add($"Верният отговор „{part}“ не е номер на отговор.");
            }
            else
            {
                correct.Add(position);
            }
        }

        if (!TryNumber(Text(row.Cell(PointsColumn)), out var points))
        {
            problems.Add("Точките трябва да са цяло число.");
        }

        errors = problems;
        var isMultiple = Text(row.Cell(SingleAnswerColumn)) == "0" || correct.Count > 1;
        return new QuestionDraft(
            isMultiple ? QuestionType.MultipleChoice : QuestionType.SingleChoice,
            text,
            points,
            [.. answers.Select((answer, index) => new OptionDraft(answer, correct.Contains(index + 1)))],
            image);
    }

    private static string AnswerText(string text) => text is [_, ')'] ? text[..1] : AnswerLetter().Replace(text, "");

    private static string Text(IXLCell cell) => cell.Value.ToString(CultureInfo.InvariantCulture).Trim();

    private static bool TryNumber(string text, out int number) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);

    /// <summary>The number that the files repeat in the text. The app numbers the questions itself.</summary>
    [GeneratedRegex(@"^\d{1,3}\.\s+")]
    private static partial Regex QuestionNumber();

    /// <summary>
    /// The letter that the files repeat in each answer, such as "А) ", in Cyrillic or by mistake Latin. The app shows the
    /// letters itself. An answer that is only a letter points to a place in the question, so it is kept.
    /// </summary>
    [GeneratedRegex(@"^[АБВГA]\)\s*(?=\S)")]
    private static partial Regex AnswerLetter();
}
