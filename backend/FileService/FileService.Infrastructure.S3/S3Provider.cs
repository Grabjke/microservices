using Amazon.S3;
using Amazon.S3.Model;
using CSharpFunctionalExtensions;
using FileService.Contracts;
using FileService.Core.FilesStorage;
using FileService.Core.Models;
using FileService.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SharedKernel;
using CompleteMultipartUploadRequest = Amazon.S3.Model.CompleteMultipartUploadRequest;

namespace FileService.Infrastructure.S3;

public class S3Provider : IDisposable, IS3Provider
{
    private readonly IAmazonS3 _s3Client;
    private readonly ILogger<S3Provider> _logger;
    private readonly S3Options _options;
    private readonly SemaphoreSlim _requestsSemaphore;

    public S3Provider(IAmazonS3 s3Client, IOptions<S3Options> options, ILogger<S3Provider> logger)
    {
        _s3Client = s3Client;
        _logger = logger;
        _options = options.Value;
        _requestsSemaphore = new SemaphoreSlim(_options.MaxConcurrentRequest);
    }

    public async Task<Result<string, Error>> StartMultipartUpload(
        StorageKey key,
        MediaData mediaData,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new InitiateMultipartUploadRequest()
            {
                BucketName = key.Location,
                Key = key.Value,
                ContentType = mediaData.ContentType.Value
            };
            var result = await _s3Client.InitiateMultipartUploadAsync(request, cancellationToken);

            return result.UploadId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error starting multipart uploading file");
            return S3ErrorMapper.ToError(ex);
        }
    }

    public async Task<Result<IReadOnlyList<ChunkUploadUrl>, Error>> GenerateAllChunkUploadUrlsAsync(
        StorageKey key,
        string uploadId,
        int totalChunks,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var tasks = Enumerable.Range(1, totalChunks).Select(async partNumber =>
            {
                await _requestsSemaphore.WaitAsync(cancellationToken);
                try
                {
                    var request = new GetPreSignedUrlRequest()
                    {
                        BucketName = key.Location,
                        Key = key.Value,
                        Expires = DateTime.UtcNow.AddHours(_options.UploadUrlExpirationHours),
                        Protocol = _options.WithSsl ? Protocol.HTTPS : Protocol.HTTP,
                        Verb = HttpVerb.PUT,
                        UploadId = uploadId,
                        PartNumber = partNumber
                    };

                    var url = await _s3Client.GetPreSignedURLAsync(request);

                    return new ChunkUploadUrl(partNumber, url);
                }
                finally
                {
                    _requestsSemaphore.Release();
                }
            });

            var results = await Task.WhenAll(tasks);

            return results;
        }
        catch (Exception ex)
        {
            return S3ErrorMapper.ToError(ex);
        }
    }

    public async Task<Result<string, Error>> GenerateDownloadUrlAsync(StorageKey key)
    {
        try
        {
            var request = new GetPreSignedUrlRequest
            {
                BucketName = key.Location,
                Key = key.Value,
                Verb = HttpVerb.GET,
                Expires = DateTime.UtcNow.AddHours(_options.DownloadUrlExpirationHours),
                Protocol = _options.WithSsl ? Protocol.HTTPS : Protocol.HTTP
            };

            string? response = await _s3Client.GetPreSignedURLAsync(request);

            return response;
        }
        catch (Exception ex)
        {
            return S3ErrorMapper.ToError(ex);
        }
    }

    public async Task<Result<IReadOnlyList<MediaUrl>, Error>> GenerateDownloadUrlsAsync(
        IEnumerable<StorageKey> keys,CancellationToken cancellationToken)
    {
        try
        {
            var tasks = keys.Select(async key =>
            {
                await _requestsSemaphore.WaitAsync(cancellationToken);
                try
                {
                    var request = new GetPreSignedUrlRequest()
                    {
                        BucketName = key.Location,
                        Key = key.Value,
                        Verb = HttpVerb.GET,
                        Expires = DateTime.UtcNow.AddHours(_options.DownloadUrlExpirationHours),
                        Protocol = _options.WithSsl ? Protocol.HTTPS : Protocol.HTTP
                    };

                    string? response = await _s3Client.GetPreSignedURLAsync(request);

                    return new MediaUrl(key, response);
                }
                finally
                {
                    _requestsSemaphore.Release();
                }
            });
            var results = await Task.WhenAll(tasks);

            return results;
        }
        catch (Exception ex)
        {
            return S3ErrorMapper.ToError(ex);
        }
    }

    public async Task<Result<string, Error>> CompleteMultipartUploadAsync(
        StorageKey key,
        string uploadId,
        IReadOnlyList<PartETagDto> partETags,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new CompleteMultipartUploadRequest()
            {
                BucketName = key.Location,
                Key = key.Value,
                UploadId = uploadId,
                PartETags = partETags.Select(p => new PartETag
                {
                    ETag = p.ETag,
                    PartNumber = p.PartNumber
                }).ToList(),
            };

            var response = await _s3Client.CompleteMultipartUploadAsync(request, cancellationToken);

            return response.Key;
        }
        catch (Exception ex)
        {
            return S3ErrorMapper.ToError(ex);
        }
    }

    public async Task<UnitResult<Error>> AbortMultipartUploadAsync(
        StorageKey key,
        string uploadId, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new AbortMultipartUploadRequest()
            {
                BucketName = key.Location,
                Key = key.Value,
                UploadId = uploadId
            };

            await _s3Client.AbortMultipartUploadAsync(request, cancellationToken);
        
            _logger.LogInformation("Multipart upload aborted: {Key} {UploadId}", key.Value, uploadId);

            return Result.Success<Error>();

        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error aborting multipart upload {Key} {UploadId}", key.Value, uploadId);
            return S3ErrorMapper.ToError(ex);
        }
    }

    public async Task<UnitResult<Error>> DeleteFileAsync(StorageKey key, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new DeleteObjectRequest()
            {
                BucketName = key.Location,
                Key = key.Value
            };

            await _s3Client.DeleteObjectAsync(request, cancellationToken);
        
            _logger.LogInformation("File deleted: {Key}", key.Value);
        
            return Result.Success<Error>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting file {Key}", key.Value);
            return S3ErrorMapper.ToError(ex);
        }
    }

    public async Task<Result<ChunkUploadUrl, Error>> GenerateChunkUploadUrlAsync(
        StorageKey key,
        string uploadId,
        int partNumber,
        CancellationToken cancellationToken)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = key.Location,
            Key = key.Key,
            Verb = HttpVerb.PUT,
            UploadId = uploadId,
            PartNumber = partNumber,
            Expires = DateTime.UtcNow.AddHours(_options.UploadUrlExpirationHours),
            Protocol = _options.WithSsl ? Protocol.HTTPS : Protocol.HTTP,
        };
        
        try
        {
            string? url = await _s3Client.GetPreSignedURLAsync(request);

            return new ChunkUploadUrl(partNumber, url);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate chunk upload url");
            
            return S3ErrorMapper.ToError(ex);
        }
    }


    public void Dispose()
    {
        _requestsSemaphore.Release();
        _requestsSemaphore.Dispose();
    }
}