using System.Linq.Expressions;
using CSharpFunctionalExtensions;
using FileService.Domain.Assets;
using SharedKernel;

namespace FileService.Core;

public interface IMediaAssetsRepository
{
    Task<Result<Guid, Error>> AddAsync(MediaAsset mediaAsset,CancellationToken cancellationToken);
    
    Task<Result<MediaAsset, Error>> GetBy(
        Expression<Func<MediaAsset, bool>> predicate, 
        CancellationToken cancellationToken);
    
    Task<UnitResult<Error>> SaveAsync(CancellationToken cancellationToken);
}