using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using FluentValidation.Results;
using Ghanavats.ResultPattern.Enums;
using Ghanavats.ResultPattern.Extensions;
using Ghanavats.ResultPattern.Helpers;

namespace Ghanavats.ResultPattern;

/// <summary>The outcome of an operation that can return a value of type <typeparamref name="T"/>.</summary>
public class Result<T>
{
    private readonly T _data = default!;
    private readonly bool _hasData;

    /// <summary>
    /// The success payload. Failures and conversions from a non-generic result have the default value of T.
    /// </summary>
    [JsonInclude]
    public T Data
    {
        get => _data;
        init
        {
            _data = value;
            _hasData = value is not null;
        }
    }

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
    public Result(T data)
    {
        Data = data;
    }

    internal Result(ResultStatus status) => Status = status;

    /// <summary>Creates a successful result with the default payload.</summary>
    protected Result()
    {
    }

    internal Result(T data, string successMessage) : this(data)
    {
        SuccessMessage = successMessage;
    }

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

    /// <summary>Attempts to retrieve the result data when the result is successful and contains data.</summary>
    /// <remarks>
    /// A successful operation may have no available data.
    /// A return value of false does not necessarily indicate
    /// that the operation failed.
    /// </remarks>
    /// <param name="data">When this method returns true, contains the result data; otherwise, contains the default value for the data type.</param>
    /// <returns>true if the result is successful and contains data; otherwise, false.</returns>
    public bool TryGetData([NotNullWhen(true)] out T? data)
    {
        if (!this.IsSuccess() || !_hasData)
        {
            data = default;
            return false;
        }

        data = Data;

        return data is not null;
    }

    /// <summary>Executes the delegate that corresponds to the current result status and returns its value.</summary>
    /// <typeparam name="TResult">The type of value returned by the selected delegate.</typeparam>
    /// <param name="onSuccess">The delegate to execute when the result status is successful.</param>
    /// <param name="onError">The delegate to execute when the result status is error.</param>
    /// <param name="onInvalid">The delegate to execute when the result status is invalid.</param>
    /// <param name="onNotFound">The delegate to execute when the result status is not found.</param>
    /// <returns>The value returned by the delegate associated with the current result status.</returns>
    /// <exception cref="ArgumentNullException">Thrown when any delegate parameter is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the current result status is not recognised.</exception>
    public TResult Match<TResult>(Func<Result<T>, TResult> onSuccess,
        Func<Result<T>, TResult> onError,
        Func<Result<T>, TResult> onInvalid,
        Func<Result<T>, TResult> onNotFound)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onError);
        ArgumentNullException.ThrowIfNull(onInvalid);
        ArgumentNullException.ThrowIfNull(onNotFound);

        switch (Status)
        {
            case ResultStatus.Ok:
                return onSuccess(this);
            case ResultStatus.Error:
                return onError(this);
            case ResultStatus.Invalid:
                return onInvalid(this);
            case ResultStatus.NotFound:
                return onNotFound(this);
            default:
                throw new InvalidOperationException();
        }
    }

    /// <summary>Transforms the contained data to a new result type when data is available,
    /// preserving the existing outcome otherwise.</summary>
    /// <typeparam name="TResult">The type of the transformed data.</typeparam>
    /// <param name="transformer">The function used to transform the contained data.</param>
    /// <returns>A new result containing the transformed data when data is available; otherwise, a result with the original status and details preserved.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="transformer"/> is null.</exception>
    public Result<TResult> Map<TResult>(Func<T, TResult> transformer)
    {
        ArgumentNullException.ThrowIfNull(transformer);

        if (!TryGetData(out var data))
        {
            return PreserveOutcome<TResult>(this);
        }

        var result = transformer(data);
        return Result<TResult>.Success(result, SuccessMessage);
    }

    /// <summary>Wraps a payload in a successful result.</summary>
    public static implicit operator Result<T>(T data) => Success(data);

    /// <summary>Reads the payload without checking the status. Failures return the default value of T.</summary>
    public static implicit operator T(Result<T> result) => result.Data;

    /// <summary>Preserves the outcome and messages of a non-generic result with the default payload.</summary>
    public static implicit operator Result<T>(Result result)
    {
        return Result<Result>.PreserveOutcome<T>(result);
    }

    private static Result<TResult> PreserveOutcome<TResult>(Result<T> result)
    {
        return new Result<TResult>(result.Status)
        {
            ErrorMessages = result.ErrorMessages,
            SuccessMessage = result.SuccessMessage,
            Kind = result.Kind,
            ValidationErrorsByField = result.ValidationErrorsByField
        };
    }
}
