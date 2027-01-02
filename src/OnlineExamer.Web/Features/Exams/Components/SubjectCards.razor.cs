using OnlineExamer.Application.Subjects;
using OnlineExamer.Application.Subjects.Models;

namespace OnlineExamer.Web.Features.Exams.Components;

public sealed partial class SubjectCards(ISubjectService subjectService)
{
    private IReadOnlyList<SubjectSummary> subjects = [];

    protected override async Task OnInitializedAsync() =>
        subjects = [.. (await subjectService.ListAsync()).Where(subject => subject.ExamCount > 0)];
}
