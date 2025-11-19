using Microsoft.AspNetCore.Http;
using SharedKernel;

namespace Framework.Endpoints;

public static class ResultResponse
{
    public static IResult Ok()
    {
        var envelope = Envelope.Ok();
        return Results.Ok(envelope);
    }

    public static IResult Ok<T>(T? value)
    {
        var envelope = Envelope<T>.Ok(value);
        return Results.Ok(envelope);
    }

    public static IResult BadRequest<T>(Errors errors)
    {
        var envelope = Envelope<T>.Error(errors);
        return Results.BadRequest(envelope);
    }

    public static IResult BadRequest(Errors errors)
    {
        var envelope = Envelope.Error(errors);
        return Results.BadRequest(envelope);
    }

    public static IResult NotFound<T>(Errors errors)
    {
        var envelope = Envelope<T>.Error(errors);
        return Results.NotFound(envelope);
    }

    public static IResult NotFound(Errors errors)
    {
        var envelope = Envelope.Error(errors);
        return Results.NotFound(envelope);
    }
}