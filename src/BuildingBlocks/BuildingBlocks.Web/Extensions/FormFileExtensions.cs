using BuildingBlocks.Application.Storage;
using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.Web.Extensions;

public static class FormFileExtensions
{
    public static FileUpload ToFileUpload(this IFormFile file) =>
        new(file.OpenReadStream(), file.FileName, file.ContentType, file.Length);
}
