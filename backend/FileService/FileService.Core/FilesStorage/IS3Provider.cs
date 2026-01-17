using CSharpFunctionalExtensions;
using FileService.Contracts;
using FileService.Core.Models;
using FileService.Domain;
using SharedKernel;

namespace FileService.Core.FilesStorage;

public interface IS3Provider
{
    Task<Result<string, Error>> StartMultipartUpload(
        StorageKey key,
        MediaData mediaData,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<ChunkUploadUrl>, Error>> GenerateAllChunkUploadUrlsAsync(
        StorageKey key,
        string uploadId,
        int totalChunks,
        CancellationToken cancellationToken = default);

    Task<Result<string, Error>> GenerateDownloadUrlAsync(StorageKey key);
    
    Task<Result<IReadOnlyList<MediaUrl>, Error>> GenerateDownloadUrlsAsync(IEnumerable<StorageKey> keys, CancellationToken cancellationToken);

    Task<Result<string, Error>> CompleteMultipartUploadAsync(
        StorageKey key,
        string uploadId,
        IReadOnlyList<PartETagDto> partETags,
        CancellationToken cancellationToken = default);
    
    Task<UnitResult<Error>> AbortMultipartUploadAsync(
        StorageKey key,
        string uploadId,
        CancellationToken cancellationToken = default);
    
    Task<UnitResult<Error>> DeleteFileAsync(
        StorageKey key,
        CancellationToken cancellationToken = default);
    
    public Task<Result<ChunkUploadUrl, Error>> GenerateChunkUploadUrlAsync(
        StorageKey key,
        string uploadId,
        int partNumber,
        CancellationToken cancellationToken);

    void Dispose();
}