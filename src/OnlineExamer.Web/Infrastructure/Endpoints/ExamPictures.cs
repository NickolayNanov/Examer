using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;
using OnlineExamer.Application.Exams;

namespace OnlineExamer.Web.Infrastructure.Endpoints;

internal static class ExamPictures
{
    /// <summary>
    /// The thousands of pictures of the past exams. They are outside wwwroot, because the build would compress and list
    /// each one of them every time.
    /// </summary>
    public static void MapExamPictures(this WebApplication app)
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "exam-images");
        if (!Directory.Exists(folder))
        {
            return;
        }

        var types = new FileExtensionContentTypeProvider();
        var files = new PhysicalFileProvider(folder);
        app.MapGet(QuestionDraftValidator.SitePictures + "{exam}/{file}", (string exam, string file, HttpResponse response) =>
        {
            var picture = files.GetFileInfo($"{exam}/{file}");
            if (!picture.Exists || picture.PhysicalPath is null || !types.TryGetContentType(file, out var type))
            {
                return Results.NotFound();
            }

            response.Headers.CacheControl = "public, max-age=2592000";
            return Results.File(picture.PhysicalPath, type, lastModified: picture.LastModified);
        });
    }
}
