using Framework.Endpoints;
using Framework.Middlewares;

namespace FileService.Web.Configuration;

public static class AppExtensions
{
    public static IApplicationBuilder Configure(this WebApplication app)
    {
        app.UseExceptionMiddleware();

        app.MapOpenApi();

        app.UseSwagger();
        app.UseSwaggerUI(options => { options.SwaggerEndpoint("/openapi/v1.json", "File Service V1"); });

        RouteGroupBuilder apiGroup = app.MapGroup("/api/lessons").WithOpenApi();
        app.MapEndpoints(apiGroup);

        return app;
    }
}