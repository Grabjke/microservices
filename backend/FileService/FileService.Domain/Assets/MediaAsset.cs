namespace FileService.Domain.Assets;

public abstract class MediaAsset
{
    public Guid Id { get; protected set; }
    public MediaData MediaData { get; protected set; } = null!;
    public MediaStatus MediaStatus { get; }
    public AssetType AssetType { get; protected set; }

    public DateTime CreatedAt { get; protected set; } = DateTime.Now;
    public DateTime UpdatedAt { get; protected set; } = DateTime.Now;

    public StorageKey Key { get; protected set; } = null!;
    public MediaOwner Owner { get; protected set; } = null!;
    
    public MediaStatus Status { get; protected set; }

    //ef core
    protected MediaAsset()
    {
    }

    protected MediaAsset(
        Guid id,
        MediaData mediaData,
        MediaStatus mediaStatus,
        AssetType assetType,
        MediaOwner owner,
        StorageKey key)
    {
        Id = id;
        MediaData = mediaData;
        MediaStatus = mediaStatus;
        AssetType = assetType;
        Owner = owner;
        Key = key;
    }
}