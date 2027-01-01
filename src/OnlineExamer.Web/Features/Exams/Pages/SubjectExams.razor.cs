using Microsoft.AspNetCore.Components;
using OnlineExamer.Application.Exams;
using OnlineExamer.Application.Exams.Models;
using OnlineExamer.Application.Subjects;
using OnlineExamer.Application.Subjects.Models;

namespace OnlineExamer.Web.Features.Exams.Pages;

public sealed partial class SubjectExams(
    ISubjectService subjectService, IExamCatalogService examCatalog, NavigationManager navigation)
{
    private SubjectSummary? subject;
    private IReadOnlyList<ExamSummary> exams = [];
    private string browserTitle = "";
    private string years = "";

    [Parameter] public string Subject { get; set; } = "";

    protected override async Task OnParametersSetAsync()
    {
        subject = await subjectService.FindAsync(Subject);
        if (subject is null)
        {
            navigation.NotFound();
            return;
        }

        exams = await examCatalog.ListBySubjectAsync(Subject);
        years = exams switch
        {
            [] => "",
            _ when exams[0].Year == exams[^1].Year => $"{exams[0].Year}",
            _ => $"{exams[^1].Year}-{exams[0].Year}",
        };
        browserTitle = $"Матури по {ExamText.InSentence(subject.Name)} {years} - тестове с отговори".Replace("  ", " ");
    }
}
