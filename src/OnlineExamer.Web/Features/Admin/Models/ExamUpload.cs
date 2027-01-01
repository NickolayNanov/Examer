using OnlineExamer.Application.Exams.Models;

namespace OnlineExamer.Web.Features.Admin.Models;

public sealed class ExamUpload(string fileName)
{
    public string FileName { get; } = fileName;

    public byte[] Content { get; set; } = [];

    public ImportResult? Result { get; set; }
}
