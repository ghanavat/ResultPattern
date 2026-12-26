using FluentValidation.Results;
using Ghanavats.ResultPattern.Aggregate;
using Ghanavats.ResultPattern.Enums;
using Ghanavats.ResultPattern.Extensions;

namespace Ghanavats.ResultPattern;

/// <summary>The outcome of an operation that has no return payload.</summary>
public class Result : Result<Result>
{
    private Result() { }
    
    private Result(ResultStatus status) : base(status) { }

    /// <summary>Returns a successful result without a payload.</summary>
    public static Result Success() => new();

    /// <summary>Returns an error. HTTP mappers expose the message to the client.</summary>
    public new static Result Error(string errorMessage, ErrorKind errorKind = ErrorKind.Unknown) =>
        new(ResultStatus.Error) { ErrorMessages = [errorMessage], Kind = errorKind };

    /// <summary>Groups FluentValidation failures by field name.</summary>
    public new static Result Invalid(ValidationResult validationResult) =>
        new(ResultStatus.Invalid) { ValidationErrorsByField = validationResult.ToDictionary().AsReadOnly() };

    /// <summary>Captures a copy of the supplied fields and their validation messages.</summary>
    public new static Result Invalid(IDictionary<string, string[]> validationErrors) =>
        new(ResultStatus.Invalid) { ValidationErrorsByField = validationErrors.CopyValidationErrors().AsReadOnly() };

    /// <summary>Indicates that the requested resource was not found.</summary>
    public new static Result NotFound() => new(ResultStatus.NotFound);

    /// <summary>Groups errors and validation failures in input order, ignoring successes and missing resources.</summary>
    public static IReadOnlyCollection<AggregateResultsModel> Aggregate(params Result[] results)
        => results.AggregateResults();
}
