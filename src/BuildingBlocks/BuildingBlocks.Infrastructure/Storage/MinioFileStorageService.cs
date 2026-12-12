using Amazon.S3;
using Amazon.S3.Model;
using BuildingBlocks.Application.Storage;
using BuildingBlocks.Domain;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace BuildingBlocks.Infrastructure.Storage;

public sealed class MinioFileStorageService : IFileStorageService
{
    private readonly IAmazonS3 _s3Client;
    private readonly MinioOptions _options;

    public MinioFileStorageService(IAmazonS3 s3Client, IOptions<MinioOptions> options)
    {
        _s3Client = s3Client;
        _options = options.Value;
    }

    public async Task<Result<string>> UploadImageAsync(
        FileUpload file,
        string folder,
        ImageFormat format = ImageFormat.Jpeg,
        int jpegQuality = 75,
        CancellationToken cancellationToken = default)
    {
        using (file)
        {
            var extension = format == ImageFormat.Png ? ".png" : ".jpg";
            var contentType = format == ImageFormat.Png ? "image/png" : "image/jpeg";
            var objectKey = $"{folder.Trim('/')}/{Guid.NewGuid()}{extension}";

            await using var inputBuffer = new MemoryStream();
            await file.Content.CopyToAsync(inputBuffer, cancellationToken);
            inputBuffer.Position = 0;

            using var bitmap = SKBitmap.Decode(inputBuffer);
            if (bitmap is null)
            {
                return Error.Validation("Storage.InvalidImage", "The uploaded file is not a valid or supported image.");
            }

            using var image = SKImage.FromBitmap(bitmap);
            var skFormat = format == ImageFormat.Png ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg;
            using var encoded = image.Encode(skFormat, jpegQuality);
            if (encoded is null)
            {
                return Error.Validation("Storage.EncodingFailed", "Failed to encode the uploaded image.");
            }

            await using var outputStream = new MemoryStream(encoded.ToArray());

            var putRequest = new PutObjectRequest
            {
                BucketName = _options.BucketName,
                Key = objectKey,
                InputStream = outputStream,
                ContentType = contentType
            };

            await _s3Client.PutObjectAsync(putRequest, cancellationToken);

            var baseUrl = string.IsNullOrWhiteSpace(_options.PublicUrl)
                ? _options.Endpoint.TrimEnd('/')
                : _options.PublicUrl.TrimEnd('/');

            return $"{baseUrl}/{_options.BucketName}/{objectKey}";
        }
    }

    public async Task DeleteAsync(string fileUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileUrl))
        {
            return;
        }

        var marker = $"/{_options.BucketName}/";
        var markerIndex = fileUrl.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (markerIndex < 0)
        {
            return;
        }

        var objectKey = fileUrl[(markerIndex + marker.Length)..];
        if (string.IsNullOrWhiteSpace(objectKey))
        {
            return;
        }

        await _s3Client.DeleteObjectAsync(_options.BucketName, objectKey, cancellationToken);
    }
}
