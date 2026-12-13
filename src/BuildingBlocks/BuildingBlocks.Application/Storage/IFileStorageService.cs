using BuildingBlocks.Domain;

namespace BuildingBlocks.Application.Storage;

public sealed record FileUpload(
    Stream Content,
    string FileName,
    string ContentType,
    long Length) : IDisposable
{
    public void Dispose() => Content.Dispose();
}

public enum ImageFormat
{
    Jpeg = 0,
    Png = 1
}

public static class AllowedImageTypes
{
    public const long MaxImageSizeBytes = 10 * 1024 * 1024;
    public const long MaxLogoSizeBytes = 5 * 1024 * 1024;
    public const int MaxImageDimension = 8192;
    public const long MaxImagePixels = 33_554_432; // 32 MP

    public static readonly IReadOnlySet<string> ContentTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/jpg",
        "image/png",
        "image/webp"
    };

    public static bool IsValid(FileUpload? file, long maxBytes = MaxImageSizeBytes) =>
        file is not null
        && file.Length > 0
        && file.Length <= maxBytes
        && ContentTypes.Contains(file.ContentType);
}

public interface IFileStorageService
{
    Task<Result<string>> UploadImageAsync(
        FileUpload file,
        string folder,
        ImageFormat format = ImageFormat.Jpeg,
        int jpegQuality = 75,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(string fileKeyOrUrl, CancellationToken cancellationToken = default);
}

public interface IFileUrlResolver
{
    string? Resolve(string? fileKeyOrUrl);
}
