using CSharpFunctionalExtensions;
using FileService.Contracts;
using FileService.Core.FilesStorage;
using Framework.EndpointResult;
using Framework.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace FileService.Core.Features.Queries;

public class GetDownloadUrl : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/files/url", async Task<EndpointResult<GetDownloadUrlResponse?>> (
            Guid mediaAssetId,
            [FromServices] GetDownloadUrlHandler handler,
            CancellationToken token) => await handler.Handle(mediaAssetId, token));
    }
}

public sealed class GetDownloadUrlHandler
{
    private readonly IReadDbContext _context;
    private readonly IS3Provider _s3Provider;

    public GetDownloadUrlHandler(
        IReadDbContext context,
        IS3Provider s3Provider)
    {
        _context = context;
        _s3Provider = s3Provider;
    }

    public async Task<Result<GetDownloadUrlResponse?, Error>> Handle(
        Guid mediaAssetId,
        CancellationToken cancellationToken)
    {
        var mediaAsset = await _context.MediaAssetsQuery
            .FirstOrDefaultAsync(m => m.Id == mediaAssetId, cancellationToken);
        if (mediaAsset is null)
            return Result.Success<GetDownloadUrlResponse?, Error>(null);

        var urlResult = await _s3Provider.GenerateDownloadUrlAsync(mediaAsset.Key);
        
        return urlResult.IsFailure 
            ? Result.Success<GetDownloadUrlResponse?, Error>(null) 
            : new GetDownloadUrlResponse(urlResult.Value);
    }
}