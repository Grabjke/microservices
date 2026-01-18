using Amazon;
using Amazon.Extensions.NETCore.Setup;
using Amazon.Runtime;
using Amazon.S3;
using FileService.Core;
using FileService.Core.FilesStorage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace FileService.Infrastructure.S3;

public static class DependencyInjectionS3Extensions
{
    public static IServiceCollection AddS3(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<S3Options>(configuration.GetSection(nameof(S3Options)));
    
        services.AddSingleton<IAmazonS3>(sp =>
        {
            var options = sp.GetService<IOptions<S3Options>>()?.Value 
                          ?? throw new InvalidOperationException("S3Options not found");
        
            var config = new AmazonS3Config
            {
                ServiceURL = options.Endpoint,
                UseHttp = !options.WithSsl,
                ForcePathStyle = true,
            };

            return new AmazonS3Client(options.AccessKey, options.SecretKey, config);
        });
    
        services.AddScoped<IS3Provider, S3Provider>();
        services.AddHostedService<S3BucketInitializationService>();
        services.AddTransient<IChunkSizeCalculator, ChunkSizeCalculator>();
    
        return services;
    }
}