using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Options;

namespace OnlineExamer.Infrastructure.Images;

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
