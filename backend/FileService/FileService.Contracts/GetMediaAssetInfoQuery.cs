using Core.Abstractions;

namespace FileService.Contracts;

public record GetMediaAssetInfoQuery(Guid  MediaAssetId) : IQuery;