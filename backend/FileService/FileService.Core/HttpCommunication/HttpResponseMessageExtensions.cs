using System.Net.Http.Json;
using CSharpFunctionalExtensions;
using SharedKernel;

namespace FileService.Core.HttpCommunication;

public static class HttpResponseMessageExtensions
{
    public static async Task<Result<TResponse, Error>> HandleResponseAsync<TResponse>(
        this HttpResponseMessage response,
        CancellationToken cancellationToken = default)
        where TResponse : class
    {
        try
        {
            var startMultipartResponse = await response.Content
                .ReadFromJsonAsync<Envelope<TResponse>>(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return startMultipartResponse?.Errors?.FirstOrDefault()
                       ?? Error.Failure(code: "http.error", message: "Unknown error");
            }

            if (startMultipartResponse is null)
            {
                return Error.Failure(code: "http.error", message: "Unknown error");
            }

            if (startMultipartResponse.Errors is not null)
            {
                return startMultipartResponse.Errors?.FirstOrDefault()
                       ?? Error.Failure(code: "http.error", message: "Unknown error");
            }

            if (startMultipartResponse.Result is null)
            {
                return Error.Failure(code: "http.error", message: "Unknown error");
            }

            return startMultipartResponse.Result;
        }
        catch (Exception e)
        {
            return Error.Failure("http.error", $"Error while reading response: {e.Message}");
        }
    }

    public static async Task<UnitResult<Error>> HandleResponseAsync(
        this HttpResponseMessage response,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var startMultipartResponse = await response.Content
                .ReadFromJsonAsync<Envelope>(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return startMultipartResponse?.ErrorList?.FirstOrDefault()
                       ?? Error.Failure(code: "http.error", message: "Unknown error");
            }

            if (startMultipartResponse is null)
            {
                return Error.Failure(code: "http.error", message: "Unknown error");
            }

            if (startMultipartResponse.ErrorList is not null)
            {
                return startMultipartResponse.ErrorList?.FirstOrDefault()
                       ?? Error.Failure(code: "http.error", message: "Unknown error");
            }
            

            return UnitResult.Success<Error>();
        }
        catch (Exception e)
        {
            return Error.Failure("http.error", $"Error while reading response: {e.Message}");
        }
    }
}
