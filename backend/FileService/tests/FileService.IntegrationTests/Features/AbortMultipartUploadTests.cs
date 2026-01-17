using System.Net.Http.Json;
using Amazon.S3;
using FileService.Contracts;
using FileService.Core.HttpCommunication;
using FileService.Domain;
using FileService.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FileService.IntegrationTests.Features;

public class AbortMultipartUploadTests : FileServiceTestBase
{
    private readonly IntegrationTestsWebFactory _factory;

    public AbortMultipartUploadTests(IntegrationTestsWebFactory factory) : base(factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Success_abort_upload()
    {
        //arrange
        var cancellationToken = new CancellationTokenSource().Token;
        FileInfo fileInfo = new(Path.Combine(AppContext.BaseDirectory, "Resources", TEST_FILE_NAME));
        var startMultipartUploadResponse = await StartMultipartUpload(fileInfo, cancellationToken);
        var request = new AbortUploadRequest(
            startMultipartUploadResponse.MediaAssetId,
            startMultipartUploadResponse.UploadId);
        
        //act
        await AbortUpload(request, cancellationToken);
        
        //assert
        await ExecuteInDbContext(async dbContext =>
        {
            var mediaAsset = await dbContext.MediaAssets
                .FirstOrDefaultAsync(m => m.Id == startMultipartUploadResponse.MediaAssetId, cancellationToken);

            Assert.NotNull(mediaAsset);
            Assert.Equal(MediaStatus.FAILED, mediaAsset.MediaStatus);
            
            var s3Client = _factory.Services.GetRequiredService<IAmazonS3>();
            
            var exceptionThrown = false;
            try
            {
                await s3Client.GetObjectAsync(
                    mediaAsset.Key.Location,
                    mediaAsset.Key.Value,
                    cancellationToken);
            }
            catch (AmazonS3Exception ex) when (ex.ErrorCode == "NoSuchKey")
            {
                exceptionThrown = true;
            }
    
            Assert.True(exceptionThrown);
        });
    }

    private async Task<StartMultipartUploadResponse> StartMultipartUpload(FileInfo fileInfo,
        CancellationToken cancellationToken)
    {
        var request = new StartMultipartUploadRequest(
            fileInfo.Name,
            "video",
            "video/mp4",
            fileInfo.Length);

        var startMultipartResponse = await AppHttpClient.PostAsJsonAsync(
            "/api/files/multipart-upload",
            request,
            cancellationToken);
        var startMultipartResult = await startMultipartResponse
            .HandleResponseAsync<StartMultipartUploadResponse>(cancellationToken);

        Assert.True(startMultipartResult.IsSuccess);
        Assert.NotNull(startMultipartResult.Value.UploadId);

        await ExecuteInDbContext(async dbContext =>
        {
            var mediaAsset = await dbContext.MediaAssets
                .FirstOrDefaultAsync(m => m.Id == startMultipartResult.Value.MediaAssetId, cancellationToken);

            Assert.NotNull(mediaAsset);
            Assert.Equal(MediaStatus.UPLOADING, mediaAsset.MediaStatus);
        });

        return startMultipartResult.Value;
    }
    
    private async Task AbortUpload(
        AbortUploadRequest request,
        CancellationToken cancellationToken)
    {
        var abortResponse = await AppHttpClient.PostAsJsonAsync(
            "/api/files/multipart/abort",
            request,
            cancellationToken);
        
        var abortResult = await abortResponse
            .HandleResponseAsync(cancellationToken);

        Assert.True(abortResult.IsSuccess);
    }
}