using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Options;

namespace OnlineExamer.Infrastructure.Images;

public sealed class CloudinaryOptions
{
    public string CloudName { get; set; } = "";

    public string CloudinaryApiKey { get; set; } = "";

    public string CloudinaryApiSecret { get; set; } = "";
}

/// <summary>No page uses this yet. Exams link to images by address.</summary>
public interface IImageUploader
{
    Task<Uri> UploadAsync(Stream image, string name, CancellationToken cancellationToken = default);
}

internal sealed class CloudinaryImageUploader(IOptions<CloudinaryOptions> options) : IImageUploader
{
    private readonly Cloudinary cloudinary = new(
        new Account(options.Value.CloudName, options.Value.CloudinaryApiKey, options.Value.CloudinaryApiSecret));

    public async Task<Uri> UploadAsync(Stream image, string name, CancellationToken cancellationToken = default)
    {
        var result = await cloudinary.UploadAsync(
            new ImageUploadParams { File = new FileDescription(name, image) }, cancellationToken);
        return result.Error is null
            ? result.SecureUrl
            : throw new InvalidOperationException($"Cloudinary refused the image: {result.Error.Message}");
    }
}
