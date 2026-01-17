using System.Net.Http.Json;
using Amazon.S3;
using FileService.Contracts;
using FileService.Core.HttpCommunication;
using FileService.Domain;
using FileService.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FileService.IntegrationTests.Features;

public class DeleteFileTests : FileServiceTestBase
{
    private readonly IntegrationTestsWebFactory _factory;

    public DeleteFileTests(IntegrationTestsWebFactory factory) : base(factory)
    {
        _factory = factory;
    }
    
    [Fact]
    public async Task Success_delete_file()
    {
        //arrange
        var cancellationToken = new CancellationTokenSource().Token;
        FileInfo fileInfo = new(Path.Combine(AppContext.BaseDirectory, "Resources", TEST_FILE_NAME));
        var startMultipartUploadResponse = await StartMultipartUpload(fileInfo, cancellationToken);
        var patEtags = await UploadChunks(fileInfo, startMultipartUploadResponse, cancellationToken);
        await CompleteMultipartUpload(startMultipartUploadResponse, patEtags, cancellationToken);
        //act
        await DeleteFile(startMultipartUploadResponse.MediaAssetId, cancellationToken);
        
        //assert
        await ExecuteInDbContext(async dbContext =>
        {
            var mediaAsset = await dbContext.MediaAssets
                .FirstOrDefaultAsync(m => m.Id == startMultipartUploadResponse.MediaAssetId, cancellationToken);

            Assert.NotNull(mediaAsset);
            Assert.Equal(MediaStatus.DELETED, mediaAsset.MediaStatus);
            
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
    
    private async Task DeleteFile(
        Guid fileId,
        CancellationToken cancellationToken)
    {
        var deleteResponse = await AppHttpClient.DeleteAsync(
            $"/api/files/{fileId}",
            cancellationToken);
        
        deleteResponse.EnsureSuccessStatusCode();
    
        var result = await deleteResponse.HandleResponseAsync(cancellationToken);
        Assert.True(result.IsSuccess);
    }
    
    private async Task<StartMultipartUploadResponse> StartMultipartUpload(
        FileInfo fileInfo,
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
    
    private async Task<IReadOnlyList<PartETagDto>> UploadChunks(
        FileInfo fileInfo,
        StartMultipartUploadResponse startMultipartResponse,
        CancellationToken cancellationToken)
    {
        await using var stream = fileInfo.OpenRead();
        var parts = new List<PartETagDto>();

        foreach (var chunkUploadUrl in startMultipartResponse.ChunkUploadUrls.OrderBy(c => c.PartNumber))
        {
            var chunk = new byte[startMultipartResponse.ChunkSize];
            var bytesRead = await stream.ReadAsync(
                chunk.AsMemory(
                    0,
                    startMultipartResponse.ChunkSize),
                cancellationToken);
            if (bytesRead == 0)
                break;

            var content = new ByteArrayContent(chunk);

            var response = await HttpClient.PutAsync(chunkUploadUrl.UploadUrl, content, cancellationToken);

            var partsEtagDto = response.Headers.ETag?.Tag.Trim('"');

            parts.Add(new PartETagDto(chunkUploadUrl.PartNumber, partsEtagDto!));
        }

        return parts;
    }

    private async Task CompleteMultipartUpload(
        StartMultipartUploadResponse startMultipartUploadResponse,
        IEnumerable<PartETagDto> patEtags,
        CancellationToken cancellationToken)
    {
        var completeRequest = new CompleteMultipartUploadRequest(
            startMultipartUploadResponse.MediaAssetId,
            startMultipartUploadResponse.UploadId,
            patEtags.ToList());

        await AppHttpClient.PostAsJsonAsync("/api/files/complete-upload", completeRequest, cancellationToken);
    }
}