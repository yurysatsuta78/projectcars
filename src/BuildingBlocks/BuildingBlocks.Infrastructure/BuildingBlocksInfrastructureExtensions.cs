using Amazon.Runtime;
using Amazon.S3;
using BuildingBlocks.Application.Caching;
using BuildingBlocks.Application.Storage;
using BuildingBlocks.Infrastructure.Caching;
using BuildingBlocks.Infrastructure.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BuildingBlocks.Infrastructure;

public static class BuildingBlocksInfrastructureExtensions
{
    public static IServiceCollection AddMinioFileStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<MinioOptions>()
            .Bind(configuration.GetSection(MinioOptions.SectionName))
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.Endpoint) &&
                     !string.IsNullOrWhiteSpace(o.AccessKey) &&
                     !string.IsNullOrWhiteSpace(o.SecretKey) &&
                     !string.IsNullOrWhiteSpace(o.BucketName),
                "Minio:Endpoint, AccessKey, SecretKey, and BucketName must be configured.")
            .ValidateOnStart();

        services.AddSingleton<IAmazonS3>(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<MinioOptions>>().Value;
            var config = new AmazonS3Config
            {
                ServiceURL = opts.Endpoint,
                ForcePathStyle = true
            };
            var credentials = new BasicAWSCredentials(opts.AccessKey, opts.SecretKey);
            return new AmazonS3Client(credentials, config);
        });

        services.AddSingleton<IFileUrlResolver, MinioPublicUrlResolver>();
        services.AddScoped<IFileStorageService, MinioFileStorageService>();
        return services;
    }

    public static IServiceCollection AddRedisCaching(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var redisConnection = configuration.GetConnectionString("Redis")
            ?? throw new InvalidOperationException("ConnectionStrings:Redis is not configured.");

        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnection;
            options.InstanceName = "ProjectCars:";
        });

        services.AddScoped<ICacheService, RedisCacheService>();
        return services;
    }
}
