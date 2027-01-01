using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Exams;
using OnlineExamer.Application.Exams.Models;

namespace OnlineExamer.Web.Features.Exams.Pages;

public sealed partial class ExamPage(IExamCatalogService examCatalog, NavigationManager navigation)
{
    private ExamPreview? preview;

    [Parameter] public string Subject { get; set; } = "";

    [Parameter] public string Slug { get; set; } = "";

    protected override async Task OnParametersSetAsync()
    {
        preview = await examCatalog.FindPreviewAsync(Subject, Slug);
        if (preview is null)
        {
            navigation.NotFound();
        }
    }
}
