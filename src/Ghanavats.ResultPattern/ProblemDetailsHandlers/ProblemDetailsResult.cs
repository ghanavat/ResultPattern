using System.Runtime.CompilerServices;
using Ghanavats.ResultPattern.Mapping;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

[assembly: InternalsVisibleTo("Ghanavats.ResultPattern.Tests")]

namespace Ghanavats.ResultPattern.ProblemDetailsHandlers;

internal sealed class ProblemDetailsResult<TProblem>(TProblem value) :
    IResult,
    IStatusCodeHttpResult,
    IContentTypeHttpResult,
    IValueHttpResult,
    IValueHttpResult<TProblem>
    where TProblem : ProblemDetails
{
    public int? StatusCode => Value.Status;
    public string ContentType => "application/problem+json";
    public TProblem Value { get; } = value;
    object IValueHttpResult.Value => Value;

    public Task ExecuteAsync(HttpContext httpContext)
    {
        ProblemDetailsMapping.AddRequestDetails(Value, httpContext);
        httpContext.Response.StatusCode = StatusCode ?? StatusCodes.Status500InternalServerError;

        return httpContext.Response.WriteAsJsonAsync(Value, options: null,
            contentType: ContentType, cancellationToken: httpContext.RequestAborted);
    }
}
