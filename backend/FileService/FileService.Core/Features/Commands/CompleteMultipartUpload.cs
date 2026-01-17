using Core.Abstractions;
using Core.Validation;
using CSharpFunctionalExtensions;
using FileService.Contracts;
using FileService.Core.FilesStorage;
using FluentValidation;
using Framework.EndpointResult;
using Framework.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using SharedKernel;

namespace FileService.Core.Features.Commands;

public sealed class CompleteMultipartUpload : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/files/complete-upload", async Task<EndpointResult> (
            [FromBody] CompleteMultipartUploadRequest request,
            [FromServices] CompleteMultipartUploadHandler handler,
            CancellationToken token) => await handler.Handle(request, token));
    }
}

public class CompleteMultipartUploadValidator : AbstractValidator<CompleteMultipartUploadRequest>
{
    public CompleteMultipartUploadValidator()
    {
        RuleFor(s => s.MediaAssetId)
            .NotEmpty()
            .WithError(GeneralErrors.ValueIsRequired());

        RuleFor(s => s.UploadId)
            .NotEmpty()
            .WithError(GeneralErrors.ValueIsRequired());

        RuleFor(s => s.PartETags)
            .NotEmpty()
            .WithError(GeneralErrors.ValueIsRequired());
    }
}

public sealed class CompleteMultipartUploadHandler : ICommandHandler<CompleteMultipartUploadRequest>
{
    private readonly ILogger<CompleteMultipartUploadHandler> _logger;
    private readonly IS3Provider _s3Provider;
    private readonly IValidator<CompleteMultipartUploadRequest> _validator;
    private readonly IMediaAssetsRepository _mediaAssetsRepository;

    public CompleteMultipartUploadHandler(
        ILogger<CompleteMultipartUploadHandler> logger,
        IS3Provider s3Provider,
        IValidator<CompleteMultipartUploadRequest> validator,
        IMediaAssetsRepository mediaAssetsRepository)
    {
        _logger = logger;
        _s3Provider = s3Provider;
        _validator = validator;
        _mediaAssetsRepository = mediaAssetsRepository;
    }

    public async Task<UnitResult<Errors>> Handle(
        CompleteMultipartUploadRequest command,
        CancellationToken cancellationToken)
    {
        var validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (validationResult.IsValid == false)
        {
            return validationResult.ToErrorList();
        }

        var (_, isFailure, mediaAsset, error) = await _mediaAssetsRepository
            .GetBy(x => x.Id == command.MediaAssetId, cancellationToken);

        if (isFailure)
            return error.ToErrors();

        if (mediaAsset.MediaData.ExpectedChunksCount != command.PartETags.Count)
            return GeneralErrors.Failure("Количество eTags не соответствует количеству чанков").ToErrors();

        var completeResult = await _s3Provider.CompleteMultipartUploadAsync(
            mediaAsset.Key,
            command.UploadId,
            command.PartETags,
            cancellationToken);

        if (completeResult.IsFailure)
        {
            mediaAsset.MarkFailed();
            await _mediaAssetsRepository.SaveAsync(cancellationToken);
            return completeResult.Error.ToErrors();
        }

        var markResult = mediaAsset.MarkUploaded();
        if (markResult.IsFailure)
            return markResult.Error.ToErrors();

        var saveResult = await _mediaAssetsRepository.SaveAsync(cancellationToken);
        if(saveResult.IsFailure)
            return saveResult.Error.ToErrors();

        _logger.LogInformation("File uploaded successfully - MediaAssetId:{MediaAssetId}", mediaAsset.Id);
        
        return UnitResult.Success<Errors>();
    }
}