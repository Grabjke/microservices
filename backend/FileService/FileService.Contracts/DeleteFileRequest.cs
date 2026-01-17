using Core.Abstractions;

namespace FileService.Contracts;

public record DeleteFileRequest(Guid MediaAssetId) : ICommand;
