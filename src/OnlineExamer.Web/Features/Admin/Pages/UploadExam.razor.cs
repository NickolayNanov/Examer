using Microsoft.AspNetCore.Components.Forms;
using OnlineExamer.Application.Exams;
using OnlineExamer.Application.Exams.Models;
using OnlineExamer.Web.Features.Admin.Models;

namespace OnlineExamer.Web.Features.Admin.Pages;

public sealed partial class UploadExam(IExamAdminService examAdmin)
{
    private const int MaxFiles = 10;
    private const long MaxFileSize = 5 * 1024 * 1024;

    private readonly List<ExamUpload> uploads = [];
    private ExamUpload? selected;
    private string? selectionError;
    private bool confirming;
    private bool busy;

    private async Task SelectAsync(InputFileChangeEventArgs args)
    {
        uploads.Clear();
        selectionError = null;
        if (args.FileCount > MaxFiles)
        {
            selectionError = $"Изберете най-много {MaxFiles} файла наведнъж.";
            return;
        }

        busy = true;
        try
        {
            foreach (var file in args.GetMultipleFiles(MaxFiles))
            {
                var upload = new ExamUpload(file.Name);
                uploads.Add(upload);
#pragma warning disable BL0012 // Shows each file before its upload finishes, in the middle of the loop.
                StateHasChanged();
#pragma warning restore BL0012

                if (file.Size > MaxFileSize)
                {
                    upload.Result = ImportResult.Failure("Файлът е твърде голям.");
                    continue;
                }

                using var content = new MemoryStream();
                await using (var stream = file.OpenReadStream(MaxFileSize))
                {
                    await stream.CopyToAsync(content);
                }

                upload.Content = content.ToArray();
                await ImportAsync(upload, replaceExisting: false);
            }
        }
        finally
        {
            busy = false;
        }
    }

    private void AskToReplace(ExamUpload upload)
    {
        selected = upload;
        confirming = true;
    }

    private Task ReplaceAsync() => ImportAsync(selected!, replaceExisting: true);

    private async Task ImportAsync(ExamUpload upload, bool replaceExisting)
    {
        using var content = new MemoryStream(upload.Content, writable: false);
        upload.Result = await examAdmin.ImportAsync(content, upload.FileName, replaceExisting);
    }
}
