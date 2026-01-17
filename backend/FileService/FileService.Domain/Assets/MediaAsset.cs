using CSharpFunctionalExtensions;
using SharedKernel;

namespace FileService.Domain.Assets;

public abstract class MediaAsset
{
    public Guid Id { get; protected set; }
    public MediaData MediaData { get; protected set; } = null!;
    public MediaStatus MediaStatus { get; protected set; }
    public AssetType AssetType { get; protected set; }
    public DateTime CreatedAt { get; protected set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; protected set; } = DateTime.UtcNow;
    public StorageKey Key { get; protected set; } = null!;

    //ef core
    protected MediaAsset()
    {
    }

    protected MediaAsset(
        Guid id,
        MediaData mediaData,
        MediaStatus mediaStatus,
        AssetType assetType,
        StorageKey key)
    {
        Id = id;
        MediaData = mediaData;
        MediaStatus = mediaStatus;
        AssetType = assetType;
        Key = key;
        CreatedAt = DateTime.UtcNow;
    }

    public static Result<MediaAsset, Error> CreateForUpload(MediaData mediaData, AssetType assetType)
    {
        var assetId = Guid.NewGuid();
        
        switch (assetType)
        {
            case AssetType.VIDEO:
                var videoResult = VideoAsset.CreateForUpload(assetId, mediaData);
                return videoResult.IsFailure ? videoResult.Error : videoResult.Value;
            
            case AssetType.PREVIEW:
                var previewResult = PreviewAsset.CreateForUpload(assetId, mediaData);
                return previewResult.IsFailure ? previewResult.Error : previewResult.Value;
            default:
                throw new ArgumentOutOfRangeException(nameof(assetType), assetType, null);
        }
    }

    public UnitResult<Error> MarkUploaded()
    {
        if (MediaStatus != MediaStatus.UPLOADING)
            return GeneralErrors.Failure();
        
        MediaStatus = MediaStatus.UPLOADED;
        UpdatedAt = DateTime.UtcNow;
        return UnitResult.Success<Error>();
    } 
    
    public void MarkFailed()
    {
        MediaStatus = MediaStatus.FAILED;
        UpdatedAt = DateTime.UtcNow;
    } 
    
    public void MarkDeleted()
    {
        MediaStatus = MediaStatus.DELETED;
        UpdatedAt = DateTime.UtcNow;
    } 
}