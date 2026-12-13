using System.Data.Common;
using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using BuildingBlocks.Application.Behaviors;
using BuildingBlocks.Application.Storage;
using BuildingBlocks.Domain;
using BuildingBlocks.Infrastructure.Caching;
using BuildingBlocks.Infrastructure.Storage;
using BuildingBlocks.Web.Extensions;
using BuildingBlocks.Web.Middleware;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using SkiaSharp;
using Xunit;

namespace ProjectCars.UnitTests;

public sealed class BuildingBlocksTests
{
    public sealed record SampleCommand(string Name, int Value) : IRequest<Result<string>>;
    public sealed record SampleVoidCommand(string Name) : IRequest<Result>;

    private sealed class SampleCommandValidator : AbstractValidator<SampleCommand>
    {
        public SampleCommandValidator()
        {
            RuleFor(x => x.Name).NotEmpty().WithMessage("Name is required.");
            RuleFor(x => x.Value).GreaterThan(0).WithMessage("Value must be positive.");
        }
    }

    private sealed class SampleVoidCommandValidator : AbstractValidator<SampleVoidCommand>
    {
        public SampleVoidCommandValidator()
        {
            RuleFor(x => x.Name).NotEmpty().WithMessage("Name is required.");
        }
    }

    [Fact]
    public async Task ValidationBehavior_ReturnsValidationErrors_ForGenericResult_WithoutCallingNext()
    {
        var behavior = new ValidationBehavior<SampleCommand, Result<string>>([new SampleCommandValidator()]);
        var nextCalled = false;

        var result = await behavior.Handle(
            new SampleCommand("", -5),
            () =>
            {
                nextCalled = true;
                return Task.FromResult(Result.Success("ok"));
            },
            default);

        Assert.False(nextCalled);
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(2, result.Errors.Count);
    }

    [Fact]
    public async Task ValidationBehavior_ReturnsValidationErrors_ForNonGenericResult()
    {
        var behavior = new ValidationBehavior<SampleVoidCommand, Result>([new SampleVoidCommandValidator()]);
        var nextCalled = false;

        var result = await behavior.Handle(
            new SampleVoidCommand(""),
            () =>
            {
                nextCalled = true;
                return Task.FromResult(Result.Success());
            },
            default);

        Assert.False(nextCalled);
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Single(result.Errors);
    }

    [Fact]
    public async Task ValidationBehavior_InvokesNext_WhenRequestIsValid()
    {
        var behavior = new ValidationBehavior<SampleCommand, Result<string>>([new SampleCommandValidator()]);

        var result = await behavior.Handle(
            new SampleCommand("Audi", 42),
            () => Task.FromResult(Result.Success("handled")),
            default);

        Assert.True(result.IsSuccess);
        Assert.Equal("handled", result.Value);
    }

    [Theory]
    [InlineData(ErrorType.Validation, StatusCodes.Status400BadRequest)]
    [InlineData(ErrorType.Unauthorized, StatusCodes.Status401Unauthorized)]
    [InlineData(ErrorType.Forbidden, StatusCodes.Status403Forbidden)]
    [InlineData(ErrorType.NotFound, StatusCodes.Status404NotFound)]
    [InlineData(ErrorType.Conflict, StatusCodes.Status409Conflict)]
    [InlineData(ErrorType.Failure, StatusCodes.Status500InternalServerError)]
    public void ResultExtensions_MapsAllErrorTypesToExpectedHttpStatusCodes(ErrorType errorType, int expectedStatus)
    {
        var error = new Error("Test.Code", "Test error description", errorType);
        var result = Result.Failure(error);

        var httpResult = result.ToHttpResult();

        var problem = Assert.IsType<ProblemHttpResult>(httpResult);
        Assert.Equal(expectedStatus, problem.StatusCode);
        Assert.Equal("Test error description", problem.ProblemDetails.Detail);
        Assert.Equal("Test.Code", problem.ProblemDetails.Extensions["code"]);
    }

    [Fact]
    public void ResultExtensions_MapsSuccessResultsTo204_200_And201()
    {
        var noContent = Result.Success().ToHttpResult();
        Assert.IsType<NoContent>(noContent);

        var ok = Result.Success("payload").ToHttpResult();
        var okResult = Assert.IsType<Ok<string>>(ok);
        Assert.Equal("payload", okResult.Value);

        var created = Result.Success("item-1").ToCreatedHttpResult(v => $"/api/v1/items/{v}");
        var createdResult = Assert.IsType<Created<string>>(created);
        Assert.Equal("/api/v1/items/item-1", createdResult.Location);
        Assert.Equal("item-1", createdResult.Value);
    }

    [Fact]
    public async Task RedisCacheService_FailsOpen_WhenDistributedCacheThrows()
    {
        var distributedCache = Substitute.For<IDistributedCache>();
        distributedCache.GetAsync("k1", Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Redis connection refused"));
        distributedCache.SetAsync("k1", Arg.Any<byte[]>(), Arg.Any<DistributedCacheEntryOptions>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Redis connection refused"));
        distributedCache.RemoveAsync("k1", Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("Redis connection refused"));

        var service = new RedisCacheService(distributedCache, NullLogger<RedisCacheService>.Instance);

        var value = await service.GetAsync<string>("k1");
        Assert.Null(value);

        await service.SetAsync("k1", "value");
        await service.RemoveAsync("k1");
    }

    [Fact]
    public async Task RedisCacheService_RethrowsOperationCanceledException_WhenTokenIsCanceled()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var distributedCache = Substitute.For<IDistributedCache>();
        distributedCache.GetAsync("k1", cts.Token)
            .ThrowsAsync(new OperationCanceledException(cts.Token));

        var service = new RedisCacheService(distributedCache, NullLogger<RedisCacheService>.Instance);

        await Assert.ThrowsAsync<OperationCanceledException>(() => service.GetAsync<string>("k1", cts.Token));
    }

    [Fact]
    public void MinioPublicUrlResolver_ResolvesRelativeKeys_AndPreservesFullUrls()
    {
        var resolver = new MinioPublicUrlResolver(Options.Create(new MinioOptions
        {
            Endpoint = "http://minio:9000",
            PublicUrl = "https://cdn.example.com/",
            BucketName = "projectcars"
        }));

        Assert.Null(resolver.Resolve(null));
        Assert.Null(resolver.Resolve("   "));
        Assert.Equal("https://cdn.example.com/projectcars/cars/abc.jpg", resolver.Resolve("cars/abc.jpg"));
        Assert.Equal("https://cdn.example.com/projectcars/cars/abc.jpg", resolver.Resolve("/cars/abc.jpg"));
        Assert.Equal("http://legacy-host:9000/projectcars/old.jpg", resolver.Resolve("http://legacy-host:9000/projectcars/old.jpg"));

        var fallbackResolver = new MinioPublicUrlResolver(Options.Create(new MinioOptions
        {
            Endpoint = "http://localhost:9000/",
            PublicUrl = "",
            BucketName = "projectcars"
        }));
        Assert.Equal("http://localhost:9000/projectcars/brands/logo.png", fallbackResolver.Resolve("brands/logo.png"));
    }

    [Fact]
    public async Task MinioFileStorageService_RejectsCorruptImageBytes_AndDisposesStream()
    {
        var s3 = Substitute.For<IAmazonS3>();
        var service = CreateStorageService(s3);

        var stream = new TrackingMemoryStream([0x00, 0x01, 0x02, 0x03, 0x04]);
        var upload = new FileUpload(stream, "fake.jpg", "image/jpeg", stream.Length);

        var result = await service.UploadImageAsync(upload, "cars");

        Assert.True(result.IsFailure);
        Assert.Equal("Storage.InvalidImage", result.Error.Code);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.True(stream.IsDisposed);
        await s3.DidNotReceive().PutObjectAsync(Arg.Any<PutObjectRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MinioFileStorageService_RejectsOversizedDimensions_BeforeFullDecode()
    {
        var s3 = Substitute.For<IAmazonS3>();
        var service = CreateStorageService(s3);

        var pngBytes = CreatePngBytes(width: 9000, height: 4);
        var stream = new TrackingMemoryStream(pngBytes);
        var upload = new FileUpload(stream, "bomb.png", "image/png", pngBytes.Length);

        var result = await service.UploadImageAsync(upload, "brands", ImageFormat.Png);

        Assert.True(result.IsFailure);
        Assert.Equal("Storage.ImageDimensionsTooLarge", result.Error.Code);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.True(stream.IsDisposed);
        await s3.DidNotReceive().PutObjectAsync(Arg.Any<PutObjectRequest>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MinioFileStorageService_UploadsRelativeKey_AndDownscalesLargeImage()
    {
        var s3 = Substitute.For<IAmazonS3>();
        byte[]? uploadedBytes = null;
        string? uploadedKey = null;

        s3.PutObjectAsync(Arg.Any<PutObjectRequest>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var req = call.Arg<PutObjectRequest>();
                uploadedKey = req.Key;
                using var ms = new MemoryStream();
                req.InputStream.CopyTo(ms);
                uploadedBytes = ms.ToArray();
                return new PutObjectResponse { HttpStatusCode = HttpStatusCode.OK };
            });

        var service = CreateStorageService(s3);
        var pngBytes = CreatePngBytes(width: 2400, height: 600);
        var stream = new TrackingMemoryStream(pngBytes);
        var upload = new FileUpload(stream, "wide.png", "image/png", pngBytes.Length);

        var result = await service.UploadImageAsync(upload, "cars", ImageFormat.Jpeg, 75);

        Assert.True(result.IsSuccess);
        Assert.StartsWith("cars/", result.Value);
        Assert.EndsWith(".jpg", result.Value);
        Assert.Equal(uploadedKey, result.Value);
        Assert.True(stream.IsDisposed);

        Assert.NotNull(uploadedBytes);
        using var codec = SKCodec.Create(new MemoryStream(uploadedBytes!));
        Assert.NotNull(codec);
        Assert.Equal(2048, codec!.Info.Width);
        Assert.Equal(512, codec.Info.Height);
    }

    [Fact]
    public async Task MinioFileStorageService_DeleteAsync_HandlesRelativeAndFullUrls_AndSwallowsS3Errors()
    {
        var s3 = Substitute.For<IAmazonS3>();
        var service = CreateStorageService(s3);

        await service.DeleteAsync("cars/photo1.jpg");
        await s3.Received(1).DeleteObjectAsync("projectcars", "cars/photo1.jpg", Arg.Any<CancellationToken>());

        await service.DeleteAsync("http://localhost:9000/projectcars/brands/logo.png");
        await s3.Received(1).DeleteObjectAsync("projectcars", "brands/logo.png", Arg.Any<CancellationToken>());

        s3.DeleteObjectAsync("projectcars", "cars/failing.jpg", Arg.Any<CancellationToken>())
            .ThrowsAsync(new AmazonS3Exception("S3 unreachable"));

        // Must not throw
        await service.DeleteAsync("cars/failing.jpg");
    }

    [Fact]
    public async Task GlobalExceptionHandler_MapsBadRequest_PayloadTooLarge_UniqueViolation_AndCancellation()
    {
        var handler = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);

        // 400 BadHttpRequestException
        var badReqCtx = new DefaultHttpContext { Response = { Body = new MemoryStream() } };
        Assert.True(await handler.TryHandleAsync(badReqCtx, new BadHttpRequestException("bad json", 400), default));
        Assert.Equal(StatusCodes.Status400BadRequest, badReqCtx.Response.StatusCode);

        // 413 PayloadTooLarge
        var tooLargeCtx = new DefaultHttpContext { Response = { Body = new MemoryStream() } };
        Assert.True(await handler.TryHandleAsync(tooLargeCtx, new BadHttpRequestException("too big", 413), default));
        Assert.Equal(StatusCodes.Status413PayloadTooLarge, tooLargeCtx.Response.StatusCode);

        // 409 Unique constraint (Postgres 23505)
        var conflictCtx = new DefaultHttpContext { Response = { Body = new MemoryStream() } };
        var wrappedDbEx = new InvalidOperationException("save failed", new FakeDbException("23505"));
        Assert.True(await handler.TryHandleAsync(conflictCtx, wrappedDbEx, default));
        Assert.Equal(StatusCodes.Status409Conflict, conflictCtx.Response.StatusCode);

        // 499 Client cancellation
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var canceledCtx = new DefaultHttpContext { RequestAborted = cts.Token, Response = { Body = new MemoryStream() } };
        Assert.True(await handler.TryHandleAsync(canceledCtx, new OperationCanceledException(cts.Token), default));
        Assert.Equal(499, canceledCtx.Response.StatusCode);
        Assert.Equal(0, canceledCtx.Response.Body.Length);

        // 500 Unexpected error
        var errorCtx = new DefaultHttpContext { Response = { Body = new MemoryStream() } };
        Assert.True(await handler.TryHandleAsync(errorCtx, new InvalidOperationException("boom"), default));
        Assert.Equal(StatusCodes.Status500InternalServerError, errorCtx.Response.StatusCode);
    }

    [Fact]
    public void JwtAuthExtensions_ThrowsOnStartup_WhenSecretKeyTooShort()
    {
        var services = new ServiceCollection();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtOptions:SecretKey"] = "too-short-secret"
            })
            .Build();

        Assert.Throws<InvalidOperationException>(() => services.AddProjectCarsJwtAuth(config));
    }

    private sealed class FakeDbException(string sqlState) : DbException("fake db error")
    {
        public override string? SqlState => sqlState;
    }

    private static MinioFileStorageService CreateStorageService(IAmazonS3 s3) =>
        new(
            s3,
            Options.Create(new MinioOptions
            {
                Endpoint = "http://localhost:9000",
                PublicUrl = "http://localhost:9000",
                BucketName = "projectcars"
            }),
            NullLogger<MinioFileStorageService>.Instance);

    private static byte[] CreatePngBytes(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.CornflowerBlue);
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        return encoded.ToArray();
    }

    private sealed class TrackingMemoryStream(byte[] buffer) : MemoryStream(buffer)
    {
        public bool IsDisposed { get; private set; }

        protected override void Dispose(bool disposing)
        {
            IsDisposed = true;
            base.Dispose(disposing);
        }
    }
}
