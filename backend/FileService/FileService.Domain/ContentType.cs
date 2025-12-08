using CSharpFunctionalExtensions;
using SharedKernel;

namespace FileService.Domain;

public sealed record ContentType
{
    // EF Core
    private ContentType() { }
    public string Value { get; }
    public MediaType Category { get; }

    private ContentType(string value, MediaType mediaType)
    {
        Value = value;
        Category = mediaType;
    }

    public static Result<ContentType, Error> Create(string contentType)
    {
        if (string.IsNullOrWhiteSpace(contentType))
            return GeneralErrors.ValueIsInvalid(nameof(contentType));

        MediaType category = contentType switch
        {
            _ when contentType.Contains("video", StringComparison.InvariantCultureIgnoreCase) => MediaType.VIDEO,
            _ when contentType.Contains("image", StringComparison.InvariantCultureIgnoreCase) => MediaType.IMAGE,
            _ when contentType.Contains("audio", StringComparison.InvariantCultureIgnoreCase) => MediaType.AUDIO,
            _ when contentType.Contains("document", StringComparison.InvariantCultureIgnoreCase) => MediaType.DOCUMENT,
            _ when contentType.Contains("video", StringComparison.InvariantCultureIgnoreCase) => MediaType.VIDEO,
            _ => MediaType.UNKNOWN
        };
        
        return new ContentType(contentType, category);
    }
}