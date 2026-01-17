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

public class DeleteFile : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete("/files/{mediaAssetId:guid}", async Task<EndpointResult<Guid>> (
            [FromRoute] Guid mediaAssetId,
            [FromServices] DeleteFileHandler handler,
            CancellationToken token) => await handler.Handle(new DeleteFileRequest(mediaAssetId), token));
    }
}

public class DeleteFileValidator : AbstractValidator<DeleteFileRequest>
{
    public DeleteFileValidator()
    {
        RuleFor(s => s.MediaAssetId)
            .NotEmpty()
            .WithError(GeneralErrors.ValueIsRequired());
    }
}

public sealed class DeleteFileHandler : ICommandHandler<Guid, DeleteFileRequest>
{
    private readonly ILogger<DeleteFileHandler> _logger;
    private readonly IS3Provider _s3Provider;
    private readonly IValidator<DeleteFileRequest> _validator;
    private readonly IMediaAssetsRepository _mediaAssetsRepository;

    public DeleteFileHandler(
        ILogger<DeleteFileHandler> logger,
        IS3Provider s3Provider,
        IValidator<DeleteFileRequest> validator,
        IMediaAssetsRepository mediaAssetsRepository)
    {
        _logger = logger;
        _s3Provider = s3Provider;
        _validator = validator;
        _mediaAssetsRepository = mediaAssetsRepository;
    }

    public async Task<Result<Guid, Errors>> Handle(
        DeleteFileRequest command,
        CancellationToken cancellationToken)
    {
        var validationResult = await _validator.ValidateAsync(command, cancellationToken);
        if (validationResult.IsValid == false)
        {
            return validationResult.ToErrorList();
        }

        var mediAssetResult = await _mediaAssetsRepository.GetBy(m => m.Id == command.MediaAssetId, cancellationToken);
        if (mediAssetResult.IsFailure)
            return mediAssetResult.Error.ToErrors();

        mediAssetResult.Value.MarkDeleted();

        var saveResult = await _mediaAssetsRepository.SaveAsync(cancellationToken);
        if (saveResult.IsFailure)
            return saveResult.Error.ToErrors();

        var deleteResult = await _s3Provider.DeleteFileAsync(mediAssetResult.Value.Key, cancellationToken);
        if (deleteResult.IsFailure)
            return deleteResult.Error.ToErrors();
        
        _logger.LogInformation("Deleted file {Id}", mediAssetResult.Value.Id);

        return mediAssetResult.Value.Id;
    }
}