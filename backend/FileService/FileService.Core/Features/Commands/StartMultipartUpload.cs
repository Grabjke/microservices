using Core.Abstractions;
using Core.Validation;
using CSharpFunctionalExtensions;
using FileService.Contracts;
using FileService.Core.FilesStorage;
using FileService.Domain;
using FileService.Domain.Assets;
using FluentValidation;
using Framework.EndpointResult;
using Framework.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using SharedKernel;

namespace FileService.Core.Features.Commands;

public sealed class StartMultipartUpload : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/files/multipart-upload", async Task<EndpointResult<StartMultipartUploadResponse>> (
            [FromBody] StartMultipartUploadRequest request,
            [FromServices] StartMultipartUploadHandler handler,
            CancellationToken cancellationToken) => await handler.Handle(request, cancellationToken));
    }
}

public class StartMultipartUploadValidator : AbstractValidator<StartMultipartUploadRequest>
{
    public StartMultipartUploadValidator()
    {
        RuleFor(s => s.FileName)
            .MustBeValueObject(FileName.Create);

        RuleFor(s => s.ContentType)
            .MustBeValueObject(ContentType.Create);

        RuleFor(s => s.AssetType)
            .NotEmpty()
            .WithError(GeneralErrors.ValueIsRequired());

        RuleFor(s => s.Size)
            .NotEmpty()
            .WithError(GeneralErrors.ValueIsRequired());
    }
}

public sealed class StartMultipartUploadHandler : ICommandHandler<StartMultipartUploadResponse, StartMultipartUploadRequest>
{
    private readonly ILogger<StartMultipartUploadHandler> _logger;
    private readonly IS3Provider _s3Provider;
    private readonly IValidator<StartMultipartUploadRequest> _validator;
    private readonly IChunkSizeCalculator _chunkSizeCalculator;
    private readonly IMediaAssetsRepository _mediaAssetsRepository;

    public StartMultipartUploadHandler(
        ILogger<StartMultipartUploadHandler> logger,
        IS3Provider s3Provider,
        IValidator<StartMultipartUploadRequest> validator,
        IChunkSizeCalculator chunkSizeCalculator,
        IMediaAssetsRepository mediaAssetsRepository)
    {
        _logger = logger;
        _s3Provider = s3Provider;
        _validator = validator;
        _chunkSizeCalculator = chunkSizeCalculator;
        _mediaAssetsRepository = mediaAssetsRepository;
    }

    public async Task<Result<StartMultipartUploadResponse, Errors>> Handle(
        StartMultipartUploadRequest command,
        CancellationToken cancellationToken)
    {
        var validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (validationResult.IsValid == false)
        {
            return validationResult.ToErrorList();
        }

        var fileNameResult = FileName.Create(command.FileName).Value;

        var contentTypeResult = ContentType.Create(command.ContentType).Value;

        var chunkCalculationResult = _chunkSizeCalculator.CalculateChunkSize(command.Size);

        var mediaData = MediaData.Create(
            fileNameResult,
            contentTypeResult,
            command.Size,
            chunkCalculationResult.Value.TotalChunks);

        var mediaAssetResult = MediaAsset.CreateForUpload(mediaData.Value, command.AssetType.ToAssetType());

        await _mediaAssetsRepository.AddAsync(mediaAssetResult.Value, cancellationToken);

        var startUploadResult = await _s3Provider.StartMultipartUpload(
            mediaAssetResult.Value.Key,
            mediaAssetResult.Value.MediaData,
            cancellationToken);

        if (startUploadResult.IsFailure)
            return startUploadResult.Error.ToErrors();

        _logger.LogInformation(
            "Media Asset started uploading: {MediaAssetId} with key: {StorageKey}",
            mediaAssetResult.Value.Id,
            mediaAssetResult.Value.Key);

        var chunkUploadUrlsResult = await _s3Provider.GenerateAllChunkUploadUrlsAsync(
            mediaAssetResult.Value.Key,
            startUploadResult.Value,
            chunkCalculationResult.Value.TotalChunks,
            cancellationToken);

        if (chunkUploadUrlsResult.IsFailure)
            return chunkUploadUrlsResult.Error.ToErrors();

        return new StartMultipartUploadResponse(
            mediaAssetResult.Value.Id,
            startUploadResult.Value,
            chunkUploadUrlsResult.Value,
            chunkCalculationResult.Value.ChunkSize);
    }
}