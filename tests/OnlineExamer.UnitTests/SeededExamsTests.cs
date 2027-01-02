using OnlineExamer.Application.Exams;
using OnlineExamer.Application.Exams.Models;
using OnlineExamer.Domain;
using OnlineExamer.Infrastructure.Excel;
using OnlineExamer.Tests;

namespace OnlineExamer.UnitTests;

public class SeededExamsTests
{
    [Fact]
    public void Every_exam_file_is_complete()
    {
        Assert.True(ExamFolder.Files.Count > 700);

        var pictures = Path.Combine(AppContext.BaseDirectory, "exam-images");
        var problems = ExamFolder.Files.AsParallel().SelectMany(path =>
        {
            var file = Path.GetFileName(path);
            using var workbook = File.OpenRead(path);
            var content = new ExamWorkbookReader().Read(workbook);
            var missing = content.Questions
                .SelectMany(question => new[] { question.ImageUrl, question.SolutionImageUrl })
                .Where(image => !string.IsNullOrEmpty(image)
                    && !File.Exists(Path.Combine(pictures, image[QuestionDraftValidator.SitePictures.Length..])))
                .Select(image => $"{image} does not exist.");
            var unfair = content.Questions
                .Where(question => question is { Type: QuestionType.Open, Points: > 0 } && !AcceptsOfficialAnswer(question))
                .Select(question => $"{question.AnswerKey} does not accept the official answer.");
            var unusual = content.Questions
                .Where(question => (question.Type == QuestionType.SingleChoice && question.Options.Count is < 2 or > 4)
                    || question.Options.Any(option => option.Text.StartsWith("А)", StringComparison.Ordinal)))
                .Select(question => $"{question.Text} has answers that were read wrongly.");
            string[] name = ExamFileName.TryParse(file, out _, out _, out _) ? [] : ["The name is not valid."];
            return content.Errors.Concat(missing).Concat(unusual).Concat(unfair).Concat(name).Select(problem => $"{file}: {problem}");
        }).ToList();
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Theory]
    [InlineData("Химия_2019.xlsx", new[] { "2", "4", "5", "1" }, 4)]
    [InlineData("Химия_2019.xlsx", new[] { "(2)", "(4)", "(5)", "(1)" }, 4)]
    [InlineData("Химия_2019.xlsx", new[] { "2", "", "", "" }, 1)]
    [InlineData("Химия_2020.xlsx", new[] { "4", "1", "2", "3" }, 4)]
    public void Choosing_four_compounds_gives_a_point_for_each(string file, string[] answers, int points)
    {
        using var workbook = File.OpenRead(ExamFolder.File(file));
        var question = new ExamWorkbookReader().Read(workbook).Questions
            .Single(question => question.Text.Contains("Изберете по едно съединение", StringComparison.Ordinal));
        Assert.Equal(points, AnswerKey.Parse(question.AnswerKey).Score(answers, question.Points));
    }

    /// <summary>A student who writes each accepted answer as it stands in the key gets every point.</summary>
    private static bool AcceptsOfficialAnswer(QuestionDraft question)
    {
        var key = AnswerKey.Parse(question.AnswerKey);
        return !key.CanCheck || key.Score(
            [.. key.Parts.Select(part => string.Join("; ", part.Items.Select(variants => variants[0])))], question.Points) == question.Points;
    }
}
