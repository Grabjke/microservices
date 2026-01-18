namespace FileService.Contracts;

public record GetMediaAssetDto(Guid Id, string Status, string AssetType, string? Url);

public record GetMediaAssetsResponse(IReadOnlyList<GetMediaAssetDto> MediaAssets);