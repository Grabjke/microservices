namespace FileService.Infrastructure.S3;

public record S3Options
{
    public string Endpoint { get; init; } = string.Empty;
    public string AccessKey { get; init; } = string.Empty;
    public string SecretKey { get; init; } = string.Empty;
    public bool WithSsl { get; init; }
    public int DownloadUrlExpirationHours { get; set; } = 24;
    public int UploadUrlExpirationHours { get; set; } = 1;
    public IReadOnlyList<string> RequiredBuckets { get; init; } = [];
    public int MaxConcurrentRequest { get; init; } = 20;
    public long RecommendedChunksSizeBytes { get; init; } = 100 * 1024 * 1024;
    public int MaxChunks { get; init; } = 1000;
}