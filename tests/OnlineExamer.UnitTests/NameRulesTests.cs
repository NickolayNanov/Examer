using OnlineExamer.Application.Exams;
using OnlineExamer.Domain;
using OnlineExamer.Web.Features.Account;

namespace OnlineExamer.UnitTests;

public class NameRulesTests
{
    [Theory]
    [InlineData("Български език", "balgarski-ezik")]
    [InlineData("  Щастие & Йога 2 ", "shtastie-yoga-2")]
    [InlineData("Биологи\u0438\u0306", "biologiy")]
    [InlineData("История и цивилизация", "istoria-i-tsivilizatsia")]
    [InlineData("***", "")]
    public void Slugs_are_latin(string name, string expected) => Assert.Equal(expected, SlugGenerator.Create(name));

    [Theory]
    [InlineData("География_2019.xlsx", "География", 2019, "")]
    [InlineData("География_2019_август, по желание.xlsx", "География", 2019, "август, по желание")]
    [InlineData("Български език_2014.XLSX", "Български език", 2014, "")]
    public void Exam_files_are_named_after_subject_and_year(string fileName, string subject, int year, string edition)
    {
        Assert.True(ExamFileName.TryParse(fileName, out var actualSubject, out var actualYear, out var actualEdition));
        Assert.Equal((subject, year, edition), (actualSubject, actualYear, actualEdition));
    }

    [Theory]
    [InlineData("География.xlsx")]
    [InlineData("_2019.xlsx")]
    [InlineData("География_2019_.xlsx")]
    [InlineData("География_2019.xls")]
    [InlineData("География_две.xlsx")]
    [InlineData("")]
    public void Other_file_names_are_refused(string fileName) => Assert.False(ExamFileName.TryParse(fileName, out _, out _, out _));

    [Theory]
    [InlineData("/izpiti/matematika", "/izpiti/matematika")]
    [InlineData("/", "/")]
    [InlineData(null, "/")]
    [InlineData("", "/")]
    [InlineData("https://evil.example", "/")]
    [InlineData("//evil.example", "/")]
    [InlineData("/\\evil.example", "/")]
    [InlineData("/\t/evil.example", "/")]
    public void Sign_in_never_leads_to_another_site(string? url, string expected) => Assert.Equal(expected, LocalUrl.OrHome(url));
}
