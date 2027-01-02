using System.Text.Json;
using Microsoft.AspNetCore.Components;
using OnlineExamer.Web.Infrastructure.Endpoints;

namespace OnlineExamer.Web.Components.Ui;

public sealed partial class PageMeta(IConfiguration configuration, NavigationManager navigation)
{
    private string site = "";
    private string address = "";
    private string structuredData = "";

    [Parameter] public string Title { get; set; } = "";

    [Parameter] public string Description { get; set; } = "";

    /// <summary>The one address of this page, such as "/izpiti/geografia". Other spellings of it point here.</summary>
    [Parameter] public string Path { get; set; } = "/";

    /// <summary>The pages above this one and the page itself, for the path that Google shows in a result.</summary>
    [Parameter] public IReadOnlyList<(string Name, string Path)> Breadcrumbs { get; set; } = [];

    [Parameter] public bool NoIndex { get; set; }

    protected override void OnParametersSet()
    {
        site = SiteAddress.Get(configuration, navigation.BaseUri);
        address = site + Path;
        object data = Breadcrumbs.Count == 0
            ? new Dictionary<string, object>
            {
                ["@context"] = "https://schema.org",
                ["@type"] = "WebSite",
                ["name"] = "Матурник",
                ["url"] = site + "/",
                ["inLanguage"] = "bg",
            }
            : new Dictionary<string, object>
            {
                ["@context"] = "https://schema.org",
                ["@type"] = "BreadcrumbList",
                ["itemListElement"] = Breadcrumbs.Select((crumb, index) => new Dictionary<string, object>
                {
                    ["@type"] = "ListItem",
                    ["position"] = index + 1,
                    ["name"] = crumb.Name,
                    ["item"] = site + crumb.Path,
                }),
            };

        // The serializer escapes "<", so a name can't end the script element early.
        structuredData = $"<script type=\"application/ld+json\">{JsonSerializer.Serialize(data)}</script>";
    }
}
