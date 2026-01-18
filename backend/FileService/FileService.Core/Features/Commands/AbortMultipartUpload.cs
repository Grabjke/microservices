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

public class AbortMultipartUpload : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/files/multipart/abort", async Task<EndpointResult> (
            [FromBody] AbortUploadRequest request,
            [FromServices] AbortMultipartUploadHandler handler,
            CancellationToken token) => await handler.Handle(request, token));
    }
}

public class AbortMultipartUploadValidator : AbstractValidator<AbortUploadRequest>
{
    public AbortMultipartUploadValidator()
    {
        RuleFor(s => s.MediaAssetId)
            .NotEmpty()
            .WithError(GeneralErrors.ValueIsRequired());

        RuleFor(s => s.UploadId)
            .NotEmpty()
            .WithError(GeneralErrors.ValueIsRequired());
    }
}

public sealed class AbortMultipartUploadHandler : ICommandHandler<AbortUploadRequest>
{
    private readonly ILogger<AbortMultipartUploadHandler> _logger;
    private readonly IS3Provider _s3Provider;
    private readonly IValidator<AbortUploadRequest> _validator;
    private readonly IMediaAssetsRepository _mediaAssetsRepository;

    public AbortMultipartUploadHandler(
        ILogger<AbortMultipartUploadHandler> logger,
        IS3Provider s3Provider,
        IValidator<AbortUploadRequest> validator,
        IMediaAssetsRepository mediaAssetsRepository)
    {
        _logger = logger;
        _s3Provider = s3Provider;
        _validator = validator;
        _mediaAssetsRepository = mediaAssetsRepository;
    }

    public async Task<UnitResult<Errors>> Handle(
        AbortUploadRequest command,
        CancellationToken cancellationToken)
    {
        var validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (validationResult.IsValid == false)
        {
            return validationResult.ToErrorList();
        }

        var mediaAssetResult = await _mediaAssetsRepository.GetBy(m => m.Id == command.MediaAssetId, cancellationToken);
        if (mediaAssetResult.IsFailure)
            return mediaAssetResult.Error.ToErrors();

        var abortResult =
            await _s3Provider.AbortMultipartUploadAsync(mediaAssetResult.Value.Key, command.UploadId,
                cancellationToken);
        if (abortResult.IsFailure)
            return abortResult.Error.ToErrors();

        mediaAssetResult.Value.MarkFailed();

        await _mediaAssetsRepository.SaveAsync(cancellationToken);

        _logger.LogInformation("Multipart upload aborted: MediaAssetId={MediaAssetId}, UploadId={UploadId}",
            command.MediaAssetId, command.UploadId);

        return Result.Success<Errors>();
    }
}