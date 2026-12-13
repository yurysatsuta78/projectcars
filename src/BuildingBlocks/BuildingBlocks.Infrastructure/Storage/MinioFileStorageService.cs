using Amazon.S3;
using Amazon.S3.Model;
using BuildingBlocks.Application.Storage;
using BuildingBlocks.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SkiaSharp;

namespace BuildingBlocks.Infrastructure.Storage;

public sealed class MinioPublicUrlResolver(IOptions<MinioOptions> options) : IFileUrlResolver
{
    private readonly MinioOptions _options = options.Value;

    public string? Resolve(string? fileKeyOrUrl)
    {
        if (string.IsNullOrWhiteSpace(fileKeyOrUrl))
        {
            return null;
        }

        if (fileKeyOrUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            fileKeyOrUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return fileKeyOrUrl;
        }

        var baseUrl = string.IsNullOrWhiteSpace(_options.PublicUrl)
            ? _options.Endpoint.TrimEnd('/')
            : _options.PublicUrl.TrimEnd('/');

        return $"{baseUrl}/{_options.BucketName}/{fileKeyOrUrl.TrimStart('/')}";
    }
}

public sealed class MinioFileStorageService(
    IAmazonS3 s3Client,
    IOptions<MinioOptions> options,
    ILogger<MinioFileStorageService> logger) : IFileStorageService
{
    private const int MaxStoredDimension = 2048;
    private readonly MinioOptions _options = options.Value;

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

            using var skData = SKData.Create(inputBuffer);
            if (skData is null || skData.IsEmpty)
            {
                return Error.Validation("Storage.InvalidImage", "The uploaded file is not a valid or supported image.");
            }

            using var codec = SKCodec.Create(skData);
            if (codec is null)
            {
                return Error.Validation("Storage.InvalidImage", "The uploaded file is not a valid or supported image.");
            }

            var info = codec.Info;
            if (info.Width <= 0 || info.Height <= 0 ||
                info.Width > AllowedImageTypes.MaxImageDimension ||
                info.Height > AllowedImageTypes.MaxImageDimension ||
                (long)info.Width * info.Height > AllowedImageTypes.MaxImagePixels)
            {
                return Error.Validation(
                    "Storage.ImageDimensionsTooLarge",
                    $"Image dimensions must not exceed {AllowedImageTypes.MaxImageDimension}px per side or 32 megapixels.");
            }

            using var decoded = SKBitmap.Decode(codec);
            if (decoded is null)
            {
                return Error.Validation("Storage.InvalidImage", "The uploaded file could not be decoded as an image.");
            }

            using var resized = ResizeIfNeeded(decoded);
            var targetBitmap = resized ?? decoded;

            using var image = SKImage.FromBitmap(targetBitmap);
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

            await s3Client.PutObjectAsync(putRequest, cancellationToken);
            return objectKey;
        }
    }

    public async Task DeleteAsync(string fileKeyOrUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileKeyOrUrl))
        {
            return;
        }

        var objectKey = ExtractObjectKey(fileKeyOrUrl);
        if (string.IsNullOrWhiteSpace(objectKey))
        {
            return;
        }

        try
        {
            await s3Client.DeleteObjectAsync(_options.BucketName, objectKey, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to delete object {ObjectKey} from bucket {Bucket}.", objectKey, _options.BucketName);
        }
    }

    private string ExtractObjectKey(string fileKeyOrUrl)
    {
        if (!fileKeyOrUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !fileKeyOrUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return fileKeyOrUrl.TrimStart('/');
        }

        var marker = $"/{_options.BucketName}/";
        var markerIndex = fileKeyOrUrl.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        return markerIndex >= 0 ? fileKeyOrUrl[(markerIndex + marker.Length)..] : string.Empty;
    }

    private static SKBitmap? ResizeIfNeeded(SKBitmap source)
    {
        if (source.Width <= MaxStoredDimension && source.Height <= MaxStoredDimension)
        {
            return null;
        }

        var scale = Math.Min((double)MaxStoredDimension / source.Width, (double)MaxStoredDimension / source.Height);
        var newWidth = Math.Max(1, (int)Math.Round(source.Width * scale));
        var newHeight = Math.Max(1, (int)Math.Round(source.Height * scale));

        return source.Resize(new SKImageInfo(newWidth, newHeight), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
    }
}
