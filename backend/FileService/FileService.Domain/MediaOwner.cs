using CSharpFunctionalExtensions;
using SharedKernel;

namespace FileService.Domain;

public sealed record MediaOwner
{
    //ef core
    private MediaOwner()
    {
    }
    private static readonly HashSet<string> AllowedContexts = [ "user", "department"];
    public Guid EntityId { get; }
    public string Context { get; }

    private MediaOwner(string context, Guid entityId)
    {
        Context  = context;
        EntityId = entityId;
    }
    
    public static Result<MediaOwner, Error> Create(string context, Guid entityId)
    {
        if (string.IsNullOrWhiteSpace(context) || context.Length > 50)
            return GeneralErrors.ValueIsInvalid(nameof(context));
    
        var normalizedContext = context.Trim().ToLowerInvariant();
    
        if (!AllowedContexts.Contains(normalizedContext))
            return GeneralErrors.ValueIsInvalid(nameof(context));
    
        if (entityId == Guid.Empty)
            return GeneralErrors.ValueIsInvalid(nameof(entityId));
    
        return new MediaOwner(normalizedContext, entityId);
    }
}
