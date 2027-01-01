using OnlineExamer.Application.Exams;
using OnlineExamer.Domain;
using OnlineExamer.Infrastructure.Excel;
using OnlineExamer.Infrastructure.Seeding;

namespace OnlineExamer.UnitTests;

public class SeededExamsTests
{
    [Fact]
    public void Every_exam_file_is_complete()
    {
        var assembly = typeof(DatabaseInitializer).Assembly;
        var files = assembly.GetManifestResourceNames().Where(name => name.EndsWith(".xlsx", StringComparison.Ordinal)).ToList();
        Assert.True(files.Count > 700);

        var pictures = Path.Combine(AppContext.BaseDirectory, "exam-images");
        var problems = files.AsParallel().SelectMany(file =>
        {
            using var workbook = assembly.GetManifestResourceStream(file)!;
            var content = new ExamWorkbookReader().Read(workbook);
            var missing = content.Questions
                .Where(question => question.ImageUrl is not null
                    && !File.Exists(Path.Combine(pictures, question.ImageUrl[QuestionDraftValidator.SitePictures.Length..])))
                .Select(question => $"{question.ImageUrl} does not exist.");
            var unusual = content.Questions
                .Where(question => (question.Type == QuestionType.SingleChoice && question.Options.Count is < 2 or > 4)
                    || question.Options.Any(option => option.Text.StartsWith("А)", StringComparison.Ordinal)))
                .Select(question => $"{question.Text} has answers that were read wrongly.");
            string[] name = ExamFileName.TryParse(file, out _, out _, out _) ? [] : ["The name is not valid."];
            return content.Errors.Concat(missing).Concat(unusual).Concat(name).Select(problem => $"{file}: {problem}");
        }).ToList();
        Assert.Empty(problems);
    }
}
