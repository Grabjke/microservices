using FileService.Infrastructure.Postgres;
using FileService.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace FileService.IntegrationTests;

public class FileServiceTestBase : IClassFixture<IntegrationTestsWebFactory>, IAsyncLifetime
{
    protected const string TEST_FILE_NAME = "test-file.mp4";
    protected FileServiceTestBase(IntegrationTestsWebFactory factory)
    {
        AppHttpClient = factory.CreateClient();
        HttpClient = new HttpClient();
        Services = factory.Services;
    }

    private IServiceProvider Services { get; init; }
    protected HttpClient HttpClient { get; init; }
    protected HttpClient AppHttpClient { get; init; }

    public Task InitializeAsync() => Task.CompletedTask;
    
    public Task DisposeAsync() => Task.CompletedTask;
    
    protected async Task ExecuteInDbContext(Func<FileServiceDbContext, Task> action)
    {
        await using var scope = Services.CreateAsyncScope();
        
        var dbContext = scope.ServiceProvider.GetRequiredService<FileServiceDbContext>();
        
        await action(dbContext);
    }
}