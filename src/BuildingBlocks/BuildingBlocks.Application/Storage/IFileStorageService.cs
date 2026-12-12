namespace BuildingBlocks.Application.Storage;

public sealed record FileUpload(
    Stream Content,
    string FileName,
    string ContentType,
    long Length);

public enum ImageFormat
{
    Jpeg = 0,
    Png = 1
}

public interface IFileStorageService
{
    Task<string> UploadImageAsync(
        FileUpload file,
        string folder,
        ImageFormat format = ImageFormat.Jpeg,
        int jpegQuality = 75,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(string fileUrl, CancellationToken cancellationToken = default);
}
