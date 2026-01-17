using CSharpFunctionalExtensions;
using FileService.Core.FilesStorage;
using Microsoft.Extensions.Options;
using SharedKernel;

namespace FileService.Infrastructure.S3;

public class ChunkSizeCalculator : IChunkSizeCalculator
{
    private readonly S3Options _options;

    public ChunkSizeCalculator(IOptions<S3Options> options)
    {
        _options = options.Value;
    }

    public Result<(int ChunkSize, int TotalChunks), Error> CalculateChunkSize(long fileSize)
    {
        if (_options.RecommendedChunksSizeBytes < 0 || _options.MaxChunks < 0)
            return GeneralErrors.ValueIsInvalid("настройки чанков ");

        if (fileSize <= _options.RecommendedChunksSizeBytes)
            return ((int)fileSize, 1);

        var calculatedChunks = (int)Math.Ceiling((double)fileSize / _options.RecommendedChunksSizeBytes);

        var actualChunks = Math.Min(calculatedChunks, _options.MaxChunks);

        var chunkSize = (fileSize + actualChunks - 1) / actualChunks;

        return ((int)chunkSize, actualChunks);
    }
}