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

public sealed class GetMediaAssets : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/files/batch", async Task<EndpointResult<GetMediaAssetsResponse>> (
            [FromBody] GetMediaAssetsRequest request,
            [FromServices] GetMediaAssetsHandler handler,
            CancellationToken token) => await handler.Handle(request, token));
    }
}

public sealed class GetMediaAssetsHandler
{
    private readonly IReadDbContext _context;
    private readonly IS3Provider _s3Provider;

    public GetMediaAssetsHandler(
        IReadDbContext context,
        IS3Provider  s3Provider)
    {
        _context = context;
        _s3Provider = s3Provider;
    }

    public async Task<Result<GetMediaAssetsResponse, Error>> Handle(
        GetMediaAssetsRequest request,
        CancellationToken cancellationToken)
    {
        if (request.MediaAssetIds.Any())
            return new GetMediaAssetsResponse([]);

        var mediaAssets = await _context.MediaAssetsQuery
            .Where(x => request.MediaAssetIds.Contains(x.Id) && x.MediaStatus != MediaStatus.DELETED)
            .ToListAsync(cancellationToken);
        
        var readyMediaAssets = mediaAssets.Where(x => x.MediaStatus == MediaStatus.READY).ToList();

        var keys = readyMediaAssets.Select(m => m.Key);
        
        var urlsResult = await _s3Provider.GenerateDownloadUrlsAsync(keys, cancellationToken);
        if(urlsResult.IsFailure)
            return urlsResult.Error;

        var urlsDict =  urlsResult.Value.ToDictionary(u=>u.Key,u =>u.PresignedUrl);
        
        var results = new List<GetMediaAssetDto>();

        foreach (var mediaAsset in mediaAssets)
        {
            string? downloadUrl = null;

            if (urlsDict.TryGetValue(mediaAsset.Key, out var url))
            {
                downloadUrl = url;
            }
            
            var mediaAssetDto = new GetMediaAssetDto(
                mediaAsset.Id,
                mediaAsset.MediaStatus.ToString().ToLowerInvariant(),
                mediaAsset.AssetType.ToString().ToLowerInvariant(),
                downloadUrl);
            
            results.Add(mediaAssetDto);
        }
        
        return new GetMediaAssetsResponse(results);
    }
}