using FileService.Infrastructure.Postgres;
using FileService.Web.Configuration;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "File Service", Version = "v1" });
});

builder.Services
    .AddConfiguration(builder.Configuration)
    .AddInfrastructurePostgres(builder.Configuration);

var app = builder.Build();

app.Configure();

app.Run();

public partial class Program;