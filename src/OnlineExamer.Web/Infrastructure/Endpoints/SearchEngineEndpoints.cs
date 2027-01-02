using System.Xml.Linq;
using OnlineExamer.Application.Exams;

namespace OnlineExamer.Web.Infrastructure.Endpoints;

internal static class SearchEngineEndpoints
{
    private static readonly XNamespace Sitemap = "http://www.sitemaps.org/schemas/sitemap/0.9";

    public static void MapSearchEngines(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/robots.txt", (HttpRequest request, IConfiguration configuration) => $"""
            User-agent: *
            Disallow: /Admin
            Disallow: /izpiti/*/*/reshi

            Sitemap: {Site(request, configuration)}/sitemap.xml

            """);

        // Always built from the database, so a new exam is in it at once.
        endpoints.MapGet("/sitemap.xml", async (
            HttpRequest request, IConfiguration configuration, IExamCatalogService catalog, CancellationToken cancellationToken) =>
        {
            var exams = await catalog.ListAsync(cancellationToken);
            var pages = new List<(string Path, DateTime? Changed)> 
            {
                ("/", null), ("/izpiti", null), ("/kontakti", null), ("/poveritelnost", null),
            };
            foreach (var subject in exams.GroupBy(exam => exam.SubjectSlug))
            {
                pages.Add(($"/izpiti/{subject.Key}", subject.Max(exam => exam.CreatedAt)));
                pages.AddRange(subject.Select(exam => ($"/izpiti/{exam.SubjectSlug}/{exam.Slug}", (DateTime?)exam.CreatedAt)));
            }

            var site = Site(request, configuration);
            var document = new XElement(Sitemap + "urlset", pages.Select(page => new XElement(
                Sitemap + "url",
                new XElement(Sitemap + "loc", site + page.Path),
                page.Changed is { } changed ? new XElement(Sitemap + "lastmod", $"{changed:yyyy-MM-dd}") : null)));
            return Results.Text($"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n{document}", "application/xml");
        });

        // Addresses from before the site had Bulgarian ones.
        foreach (var (old, current) in new[]
        {
            ("/AllExams/{**rest}", "/izpiti"), ("/SchoolSubjects", "/izpiti"), ("/Contacts", "/kontakti"),
        })
        {
            endpoints.MapGet(old, () => Results.LocalRedirect(current, permanent: true));
        }
    }

    private static string Site(HttpRequest request, IConfiguration configuration) =>
        SiteAddress.Get(configuration, $"{request.Scheme}://{request.Host}");
}
