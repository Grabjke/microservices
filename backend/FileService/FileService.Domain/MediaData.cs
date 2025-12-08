using CSharpFunctionalExtensions;
using SharedKernel;

namespace FileService.Domain;

public sealed record MediaData
{
    //ef core
    private MediaData()
    {
    }
    public FileName FileName { get; }
    public ContentType ContentType { get; }
    public long Size { get; }
    public int ExpectedChunksCount { get; }

    private MediaData(FileName fileName, ContentType contentType, long size, int expectedChunksCount)
    {
        FileName = fileName;
        ContentType = contentType;
        Size = size;
        ExpectedChunksCount = expectedChunksCount;
    }
    
    public static Result<MediaData, Error> Create(
        FileName fileName,
        ContentType contentType,
        long size,
        int expectedChunksCount)
    {
        if (size < 0)
            return GeneralErrors.ValueIsInvalid("size");
    
        if (expectedChunksCount < 0)
            return GeneralErrors.ValueIsInvalid("expectedChunksCount");
    
        return new MediaData(fileName, contentType, size, expectedChunksCount);
    }
}