using CSharpFunctionalExtensions;
using FileService.Contracts;
using FileService.Core.FilesStorage;
using FileService.Domain;
using Framework.EndpointResult;
using Framework.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace FileService.Core.Features.Queries;

public sealed class GetMediaAssetInfo : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet("/files/{mediaAssetId:guid}", async Task<EndpointResult<GetMediaAssetDto?>> (
            [FromRoute] Guid mediaAssetId,
            [FromServices] GetMediaAssetInfoHandler handler,
            CancellationToken token) => await handler.Handle(mediaAssetId, token));
    }
}

public sealed class GetMediaAssetInfoHandler
{
    private readonly IReadDbContext _context;
    private readonly IS3Provider _s3Provider;

    public GetMediaAssetInfoHandler(
        IReadDbContext context,
        IS3Provider  s3Provider)
    {
        _context = context;
        _s3Provider = s3Provider;
    }

    public async Task<Result<GetMediaAssetDto?, Error>> Handle(
        Guid mediaAssetId,
        CancellationToken cancellationToken)
    {
        var mediaAsset = await _context.MediaAssetsQuery
            .FirstOrDefaultAsync(m => m.Id == mediaAssetId, cancellationToken);
        if (mediaAsset is null)
            return Result.Success<GetMediaAssetDto?, Error>(null);
        
        string? url = null;

        if (mediaAsset.MediaStatus == MediaStatus.READY)
        {
            var urlResult = await _s3Provider.GenerateDownloadUrlAsync(mediaAsset.Key);
            if (urlResult.IsFailure)
                return urlResult.Error;
           
            url = urlResult.Value;
        }
        
        var mediaAssetDto = new GetMediaAssetDto(
            mediaAsset.Id,
            mediaAsset.MediaStatus.ToString().ToUpperInvariant(),
            mediaAsset.AssetType.ToString().ToUpperInvariant(),
            url);
        
        return mediaAssetDto;
    }
}