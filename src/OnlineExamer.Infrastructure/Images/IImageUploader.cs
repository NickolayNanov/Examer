namespace OnlineExamer.Infrastructure.Images;

/// <summary>No page uses this yet. Exams link to images by address.</summary>
public interface IImageUploader
{
    Task<Uri> UploadAsync(Stream image, string name, CancellationToken cancellationToken = default);
}
