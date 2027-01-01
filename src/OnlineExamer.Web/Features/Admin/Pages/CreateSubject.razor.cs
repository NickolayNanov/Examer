using OnlineExamer.Application.Subjects;
using OnlineExamer.Web.Components.Ui;
using OnlineExamer.Web.Features.Admin.Models;

namespace OnlineExamer.Web.Features.Admin.Pages;

public sealed partial class CreateSubject(ISubjectService subjectService)
{
    private SubjectFormModel input = new();
    private bool busy;
    private StatusMessage status = null!;

    private async Task CreateAsync()
    {
        busy = true;
        try
        {
            var result = await subjectService.CreateAsync(input.Name!);
            status.Show(result, $"Предметът „{input.Name!.Trim()}“ беше добавен.");
            if (result.Succeeded)
            {
                input = new();
            }
        }
        finally
        {
            busy = false;
        }
    }
}
