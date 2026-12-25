using Ghanavats.ResultPattern.Helpers;
using Ghanavats.ResultPattern.Mapping;
using Microsoft.AspNetCore.Http;

namespace Ghanavats.ResultPattern.ProblemDetailsHandlers;

public static class ProblemDetailsTypeBuilder
{
    /// <summary>Maps a failure to a Minimal API response with a custom problem type.</summary>
    public static IResult WithProblemType(this Result result, string type)
        => result.WithProblemType<Result>(type);

    /// <summary>Maps a failure to a Minimal API response with a custom problem type.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The result is successful.</exception>
    public static IResult WithProblemType<T>(this Result<T> result, string type)
    {
        ArgumentNullException.ThrowIfNull(result);
        
        return result.IsSuccess()
            ? throw new ArgumentOutOfRangeException(nameof(result), "Only failures have a problem type.")
            : result.ToResult(options => options.WithType(type));
    }
}
