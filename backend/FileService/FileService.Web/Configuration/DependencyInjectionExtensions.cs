using FileService.Core;
using FileService.Infrastructure.Postgres;
using FileService.Infrastructure.S3;
using Framework.Endpoints;
using Framework.Logging;

namespace FileService.Web.Configuration;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddConfiguration(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddEndpoints(typeof(DependencyInjectionCoreExtensions).Assembly);

        services
            .AddInfrastructurePostgres(configuration)
            .AddS3(configuration)
            .AddCore(configuration);
        
        return services;
    }
}