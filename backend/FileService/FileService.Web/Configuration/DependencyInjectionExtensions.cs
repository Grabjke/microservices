using FileService.Core;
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
            .AddCore(configuration);
        
        return services;
    }
}