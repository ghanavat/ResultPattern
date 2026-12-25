using Ghanavats.ResultPattern.Enums;

namespace Ghanavats.ResultPattern.Helpers;

public static class ResultStatusHelper
{
    /// <summary>True for a successful operation, including a success without a payload.</summary>
    public static bool IsSuccess<T>(this Result<T> result) => result.Status == ResultStatus.Ok;

    /// <summary>True for an operational error. See <see cref="Result{T}.Kind"/> for its classification.</summary>
    public static bool IsError<T>(this Result<T> result) => result.Status == ResultStatus.Error;

    /// <summary>True when input validation failed.</summary>
    public static bool IsInvalid<T>(this Result<T> result) => result.Status == ResultStatus.Invalid;

    /// <summary>True when the requested resource was not found.</summary>
    public static bool IsNotFound<T>(this Result<T> result) => result.Status == ResultStatus.NotFound;
}
