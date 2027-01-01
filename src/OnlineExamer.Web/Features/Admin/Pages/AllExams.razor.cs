using OnlineExamer.Application.Exams;
using OnlineExamer.Application.Exams.Models;
using OnlineExamer.Web.Components.Ui;

namespace OnlineExamer.Web.Features.Admin.Pages;

public sealed partial class AllExams(IExamAdminService examAdmin)
{
    private IReadOnlyList<ExamSummary>? exams;
    private ExamSummary? selected;
    private bool confirming;
    private string? search;
    private StatusMessage status = null!;

    private IEnumerable<ExamSummary> Filtered => exams!.Where(exam =>
        string.IsNullOrWhiteSpace(search) || exam.SubjectName.Contains(search.Trim(), StringComparison.CurrentCultureIgnoreCase));

    protected override async Task OnInitializedAsync() => exams = await examAdmin.ListAsync();

    private void Ask(ExamSummary exam)
    {
        selected = exam;
        confirming = true;
    }

    private async Task DeleteAsync()
    {
        var result = await examAdmin.DeleteAsync(selected!.Id);
        status.Show(result, $"Изпитът по {selected.SubjectName} - {selected.Label} беше изтрит.");
        exams = await examAdmin.ListAsync();
    }
}
