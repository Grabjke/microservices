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

public class GetChunkUploadUrl : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/files/multipart/url", async Task<EndpointResult<GetChunkUploadUrlResponse?>> (
            [FromBody] GetChunkUploadUrlRequest request,
            [FromServices] GetChunkUploadUrlHandler handler,
            CancellationToken token) => await handler.Handle(request, token));
    }
}

public sealed class GetChunkUploadUrlHandler
{
    private readonly IReadDbContext _context;
    private readonly IS3Provider _s3Provider;

    public GetChunkUploadUrlHandler(
        IReadDbContext context,
        IS3Provider s3Provider)
    {
        _context = context;
        _s3Provider = s3Provider;
    }

    public async Task<Result<GetChunkUploadUrlResponse?, Error>> Handle(
        GetChunkUploadUrlRequest request,
        CancellationToken cancellationToken)
    {
        if (request.PartNumber <= 0)
        {
            return Error.Validation(
                "part.number.less.zero",
                "The part number must be greater than zero");
        }

        var mediaAsset = await _context.MediaAssetsQuery
            .FirstOrDefaultAsync(m => m.Id == request.MediaAssetId, cancellationToken);
        if (mediaAsset is null)
            return Result.Success<GetChunkUploadUrlResponse?, Error>(null);

        var urlResult = await _s3Provider.GenerateChunkUploadUrlAsync(
            mediaAsset.Key,
            request.UploadId,
            request.PartNumber,
            cancellationToken);

        return urlResult.IsFailure
            ? Result.Success<GetChunkUploadUrlResponse?, Error>(null)
            : new GetChunkUploadUrlResponse(urlResult.Value.UploadUrl, urlResult.Value.PartNumber);
    }
}