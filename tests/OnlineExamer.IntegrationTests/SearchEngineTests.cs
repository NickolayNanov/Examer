using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using OnlineExamer.Application.Exams;
using OnlineExamer.Application.Exams.Models;
using OnlineExamer.Tests;

namespace OnlineExamer.IntegrationTests;

public partial class SearchEngineTests(ExamerApp app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Every_page_in_the_sitemap_is_public_and_describes_itself()
    {
        using var visitor = Browser.Open(app);
        var sitemap = XDocument.Parse(await visitor.GetStringAsync("/sitemap.xml", Cancellation));
        var addresses = sitemap.Descendants().Where(element => element.Name.LocalName == "loc").Select(element => element.Value)
            .Where(address => !address.Contains("yoga", StringComparison.Ordinal)) // Another test creates and deletes this one.
            .ToList();
        Assert.True(addresses.Count > 700);

        // One address in 20 covers every kind of page: there are far more exams than kinds.
        addresses = [.. addresses.Where((address, index) => index < 30 || index % 20 == 0 || address.Contains("angliyski", StringComparison.Ordinal))];

        var titles = new HashSet<string>();
        var descriptions = new HashSet<string>();
        foreach (var address in addresses)
        {
            var response = await visitor.GetAsync(address, Cancellation);
            var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync(Cancellation));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.DoesNotContain("noindex", html);
            Assert.Contains($"<link rel=\"canonical\" href=\"{address}\"", html);
            Assert.Single(Heading().Matches(html));
            Assert.True(titles.Add(Title().Match(html).Groups[1].Value), $"{address} has the title of another page.");
            var description = Description().Match(html).Groups[1].Value;
            Assert.True(descriptions.Add(description), $"{address} has the description of another page.");
            Assert.InRange(description.Length, 50, 170);
            Assert.NotEqual(JsonValueKind.Undefined, JsonDocument.Parse(Data().Match(html).Groups[1].Value).RootElement.ValueKind);
        }
    }

    [Fact]
    public async Task Robots_file_points_to_the_sitemap()
    {
        using var visitor = Browser.Open(app);
        Assert.Contains($"Sitemap: {visitor.BaseAddress}sitemap.xml", await visitor.GetStringAsync("/robots.txt", Cancellation));
    }

    [Theory]
    [InlineData("/Authentication/Login")]
    [InlineData("/Authentication/Register")]
    [InlineData("/izpiti/psihologia")]
    public async Task Pages_with_nothing_to_find_ask_to_be_left_out(string address)
    {
        using var visitor = Browser.Open(app);
        Assert.Contains("content=\"noindex\"", await visitor.GetStringAsync(address, Cancellation));
    }

    [Theory]
    [InlineData("/AllExams/geography/2019", "/izpiti")]
    [InlineData("/SchoolSubjects", "/izpiti")]
    [InlineData("/Contacts", "/kontakti")]
    public async Task Old_addresses_lead_to_the_new_ones(string old, string current)
    {
        using var visitor = Browser.Open(app);
        var response = await visitor.GetAsync(old, Cancellation);
        Assert.Equal((HttpStatusCode.MovedPermanently, current), (response.StatusCode, response.Headers.Location?.OriginalString));
    }

    [Fact]
    public async Task The_public_page_shows_three_questions_and_no_answers()
    {
        var preview = await app.AsAsync<IExamCatalogService, ExamPreview?>(
            null, service => service.FindPreviewAsync("geografia", "2019", Cancellation));
        Assert.Equal((38, 69, 3), (preview!.Exam.QuestionCount, preview.MaxScore, preview.Samples.Count));
        Assert.All(preview.Samples, sample => Assert.Equal(4, sample.Options.Count));
        Assert.DoesNotContain(typeof(SampleQuestion).GetProperties(), property => property.Name.Contains("Correct", StringComparison.Ordinal));
    }

    [GeneratedRegex("<h1[ >]")]
    private static partial Regex Heading();

    [GeneratedRegex("<title>([^<]+)</title>")]
    private static partial Regex Title();

    [GeneratedRegex("<meta name=\"description\" content=\"([^\"]+)\"")]
    private static partial Regex Description();

    [GeneratedRegex("<script type=\"application/ld\\+json\">(.+?)</script>")]
    private static partial Regex Data();
}
