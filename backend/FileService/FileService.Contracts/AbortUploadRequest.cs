using Core.Abstractions;

namespace FileService.Contracts;

public record AbortUploadRequest(Guid MediaAssetId, string UploadId) : ICommand;