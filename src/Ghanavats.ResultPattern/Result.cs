using System.Text.Json.Serialization;
using FluentValidation.Results;
using Ghanavats.ResultPattern.Enums;
using Ghanavats.ResultPattern.Extensions;

namespace Ghanavats.ResultPattern;

/// <summary>The outcome of an operation that can return a value of type <typeparamref name="T"/>.</summary>
public class Result<T>
{
    /// <summary>
    /// The success payload. Failures and conversions from a non-generic result have the default value of T.
    /// </summary>
    [JsonInclude]
    public T Data { get; init; } = default!;

    /// <summary>The outcome used by the status helpers and HTTP mappers.</summary>
    [JsonIgnore]
    public ResultStatus Status { get; private init; } = ResultStatus.Ok;

    /// <summary>An optional success message. Defaults to an empty string.</summary>
    [JsonInclude]
    public string SuccessMessage { get; protected set; } = string.Empty;

    /// <summary>The classification of an operational error, or null for other outcomes.</summary>
    [JsonIgnore]
    public ErrorKind? Kind { get; protected init; }

    /// <summary>Validation failures grouped by field, or null for other outcomes.</summary>
    [JsonIgnore]
    public IReadOnlyDictionary<string, string[]>? ValidationErrorsByField { get; protected init; }

    /// <summary>Error messages in input order. The first message becomes the HTTP problem detail.</summary>
    [JsonIgnore]
    public IReadOnlyList<string> ErrorMessages { get; internal init; } = [];

    /// <summary>Creates a successful result with a payload.</summary>
    public Result(T data) => Data = data;

    internal Result(ResultStatus status) => Status = status;

    /// <summary>Creates a successful result with the default payload.</summary>
    protected Result() { }

    internal Result(T data, string successMessage) : this(data) => SuccessMessage = successMessage;

    /// <summary>Returns a successful result with a payload.</summary>
    public static Result<T> Success(T data) => new(data);

    /// <summary>Returns a successful result with a payload and a message.</summary>
    public static Result<T> Success(T data, string successMessage) => new(data, successMessage);

    /// <summary>Returns an error. HTTP mappers expose the message to the client.</summary>
    public static Result<T> Error(string errorMessage, ErrorKind errorKind = ErrorKind.Unknown) =>
        new(ResultStatus.Error) { ErrorMessages = [errorMessage], Kind = errorKind };

    /// <summary>Indicates that the requested resource was not found.</summary>
    public static Result<T> NotFound() => new(ResultStatus.NotFound);

    /// <summary>Groups FluentValidation failures by field name.</summary>
    public static Result<T> Invalid(ValidationResult validationResult) =>
        new(ResultStatus.Invalid) { ValidationErrorsByField = validationResult.ToDictionary().AsReadOnly() };

    /// <summary>Captures a copy of the supplied fields and their validation messages.</summary>
    public static Result<T> Invalid(IDictionary<string, string[]> validationErrors) =>
        new(ResultStatus.Invalid) { ValidationErrorsByField = validationErrors.CopyValidationErrors().AsReadOnly() };

    /// <summary>Wraps a payload in a successful result.</summary>
    public static implicit operator Result<T>(T data) => new(data);

    /// <summary>Reads the payload without checking the status. Failures return the default value of T.</summary>
    public static implicit operator T(Result<T> result) => result.Data;

    /// <summary>Preserves the outcome and messages of a non-generic result with the default payload.</summary>
    public static implicit operator Result<T>(Result result) => new(result.Status)
    {
        ErrorMessages = result.ErrorMessages,
        SuccessMessage = result.SuccessMessage,
        Kind = result.Kind,
        ValidationErrorsByField = result.ValidationErrorsByField
    };
}
