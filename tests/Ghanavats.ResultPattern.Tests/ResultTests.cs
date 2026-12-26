using FluentValidation.Results;
using Ghanavats.ResultPattern.Enums;
using Ghanavats.ResultPattern.Helpers;
using Shouldly;

namespace Ghanavats.ResultPattern.Tests;

public class ResultTests
{
    [Fact]
    public void Constructor_and_success_factory_preserve_the_payload()
    {
        foreach (var result in new[] { new Result<int>(42), Result<int>.Success(42) })
        {
            result.Data.ShouldBe(42);
            result.IsSuccess().ShouldBeTrue();
            result.Status.ShouldBe(ResultStatus.Ok);
            result.SuccessMessage.ShouldBeEmpty();
            result.ErrorMessages.ShouldBeEmpty();
            result.ValidationErrorsByField.ShouldBeNull();
            result.Kind.ShouldBeNull();
        }
    }

    [Fact]
    public void Success_accepts_an_optional_message()
    {
        var result = Result<string>.Success("Sam", "User found.");

        result.IsSuccess().ShouldBeTrue();
        result.Data.ShouldBe("Sam");
        result.SuccessMessage.ShouldBe("User found.");
    }

    [Fact]
    public void Success_without_data_converts_to_the_default_payload()
    {
        var result = Result.Success();
        Result<string> typed = result;
        Result<int> number = result;

        result.IsSuccess().ShouldBeTrue();
        result.Data.ShouldBeNull();
        typed.IsSuccess().ShouldBeTrue();
        typed.Data.ShouldBeNull();
        typed.SuccessMessage.ShouldBeEmpty();
        typed.ErrorMessages.ShouldBeEmpty();
        number.Data.ShouldBe(0);
    }

    [Fact]
    public void Implicit_conversion_round_trips_the_payload()
    {
        Result<string> result = "Sam";
        string payload = result;

        result.IsSuccess().ShouldBeTrue();
        payload.ShouldBe("Sam");
    }

    [Fact]
    public void Error_defaults_to_unknown_and_exposes_its_message()
    {
        var result = Result<string>.Error("Failed");

        result.IsSuccess().ShouldBeFalse();
        result.IsError().ShouldBeTrue();
        result.Kind.ShouldBe(ErrorKind.Unknown);
        result.ErrorMessages.Single().ShouldBe("Failed");
        result.Data.ShouldBeNull();
    }

    [Fact]
    public void Implicit_conversion_preserves_error_kind_and_message()
    {
        Result<int> result = Result.Error("Already exists", ErrorKind.Conflict);

        result.Status.ShouldBe(ResultStatus.Error);
        result.Kind.ShouldBe(ErrorKind.Conflict);
        result.ErrorMessages.Single().ShouldBe("Already exists");
        result.Data.ShouldBe(0);
    }

    [Fact]
    public void Missing_resources_are_distinct_from_operational_errors()
    {
        Result<string> converted = Result.NotFound();
        foreach (var result in new[] { converted, Result<string>.NotFound() })
        {
            result.IsNotFound().ShouldBeTrue();
            result.IsSuccess().ShouldBeFalse();
            result.IsError().ShouldBeFalse();
            result.Data.ShouldBeNull();
            result.ErrorMessages.ShouldBeEmpty();
        }
    }

    [Fact]
    public void FluentValidation_groups_messages_by_field_in_order()
    {
        var validation = new ValidationResult([
            new ValidationFailure("Email", "Required"),
            new ValidationFailure("Name", "Too long"),
            new ValidationFailure("Email", "Invalid format")
        ]);

        Result<string> converted = Result.Invalid(validation);
        foreach (var result in new[] { converted, Result<string>.Invalid(validation) })
        {
            result.IsInvalid().ShouldBeTrue();
            result.IsSuccess().ShouldBeFalse();
            result.ErrorMessages.ShouldBeEmpty();
            result.Data.ShouldBeNull();
            var fields = result.ValidationErrorsByField.ShouldNotBeNull();
            fields["Email"].ShouldBe(["Required", "Invalid format"]);
            fields["Name"].Single().ShouldBe("Too long");
        }
    }

    [Fact]
    public void Dictionary_validation_copies_the_fields_and_their_messages()
    {
        var errors = new Dictionary<string, string[]> { ["Name"] = ["Required"] };
        var result = Result.Invalid(errors);
        var typed = Result<int>.Invalid(errors);
        Result<int> converted = result;

        errors["Name"][0] = "Changed";
        errors.Clear();

        result.IsInvalid().ShouldBeTrue();
        result.ValidationErrorsByField.ShouldNotBeNull()["Name"].Single().ShouldBe("Required");
        foreach (var value in new[] { typed, converted })
        {
            value.IsInvalid().ShouldBeTrue();
            value.ValidationErrorsByField.ShouldNotBeNull()["Name"].Single().ShouldBe("Required");
        }
    }

    [Fact]
    public void TryGetData_ShouldReturnTrue_WhenSuccessfulDataIsZero()
    {
        // Arrange
        var result = Result<int>.Success(0);

        // Act
        var hasData = result.TryGetData(out var data);

        // Assert
        hasData.ShouldBeTrue();
        data.ShouldBe(0);
    }

    [Fact]
    public void TryGetData_ShouldReturnFalse_WhenSuccessfulDataIsNull()
    {
        // Arrange
        Result<string> result = Result.Success();

        // Act
        var hasData = result.TryGetData(out var data);

        // Assert
        hasData.ShouldBeFalse();
        data.ShouldBeNull();
    }

    [Fact]
    public void TryGetData_ShouldReturnTrue_WhenSuccessfulDataIsStringEmpty()
    {
        // Arrange
        var result = Result<string>.Success(string.Empty);

        // Act
        var hasData = result.TryGetData(out var data);

        // Assert
        hasData.ShouldBeTrue();
        data.ShouldBe(string.Empty);
    }

    [Fact]
    public void TryGetData_ShouldReturnTrue_WhenSuccessfulDataIsBooleanFalse()
    {
        // Arrange
        var result = Result<bool>.Success(false);

        // Act
        var hasData = result.TryGetData(out var data);

        // Assert
        hasData.ShouldBeTrue();
        data.ShouldBe(false);
    }

    [Fact]
    public void TryGetData_ShouldReturnTrue_WhenSuccessfulDataIsEmptyGuid()
    {
        // Arrange
        var result = Result<Guid>.Success(Guid.Empty);

        // Act
        var hasData = result.TryGetData(out var data);

        // Assert
        hasData.ShouldBeTrue();
        data.ShouldBe(Guid.Empty);
    }

    [Fact]
    public void TryGetData_ShouldReturnFalse_WhenSuccessHasNoPayload()
    {
        // Arrange
        Result<int> result = Result.Success();

        // Act
        var hasData = result.TryGetData(out var data);

        // Assert
        hasData.ShouldBeFalse();
        data.ShouldBe(0);
    }

    [Fact]
    public void TryGetData_ShouldReturnFalse_WhenResultIsNotFound()
    {
        // Arrange
        var result = Result<int>.NotFound();

        // Act
        var hasData = result.TryGetData(out var data);

        // Assert
        hasData.ShouldBeFalse();
        data.ShouldBe(0);
    }

    [Fact]
    public void TryGetData_ShouldReturnFalse_WhenResultIsError()
    {
        // Arrange
        var result = Result<string>.Error("Error");

        // Act
        var hasData = result.TryGetData(out var data);

        // Assert
        hasData.ShouldBeFalse();
        data.ShouldBeNull();
    }

    [Fact]
    public void TryGetData_ShouldReturnFalse_WhenResultIsInvalid()
    {
        // Arrange
        var errors = new Dictionary<string, string[]>
        {
            {
                "errorKey", ["error1"]
            }
        };
        var result = Result<int>.Invalid(errors);

        // Act
        var hasData = result.TryGetData(out var data);

        // Assert
        hasData.ShouldBeFalse();
        data.ShouldBe(0);
    }
    
    [Theory]
    [InlineData(null, "SomeNonNullData", true)]
    [InlineData("InitialData", null, false)]
    [InlineData("InitialData", "UpdatedData", true)]
    [InlineData(null, null, false)]
    public void TryGetData_ShouldReflectTheFinalAssignedValue(string? expectedInitialData, 
        string? expectedData, 
        bool expectedHasData)
    {
        // Arrange
        var result = new Result<string?>(expectedInitialData)
        {
            Data = expectedData
        };

        // Act
        var hasData = result.TryGetData(out var data);

        // Assert
        hasData.ShouldBe(expectedHasData);
        data.ShouldBe(expectedData);
    }

    [Fact]
    public void TryGetData_ShouldReturnFalse_WhenSuccessResultHasNullDataForANonNullableType()
    {
        // Arrange
        var result = Result<string>.Success(null!);

        // Act
        var hasData = result.TryGetData(out var data);

        // Assert
        hasData.ShouldBeFalse();
        data.ShouldBeNull();
    }

    [Fact]
    public void TryGetData_ShouldReturnFalse_WhenSuccessResultHasNullDataForANullableType()
    {
        // Arrange
        var result = Result<string?>.Success(null);

        // Act
        var hasData = result.TryGetData(out var data);

        // Assert
        hasData.ShouldBeFalse();
        data.ShouldBeNull();
    }
    
    [Theory]
    [InlineData(0, true)]
    [InlineData(41, true)]
    [InlineData(null, false)]
    public void TryGetData_ShouldReturnCorrectBoolean_WhenSuccessResultWithANullableValueTypeHasData(int? expectedData, bool expectedHasData)
    {
        // Arrange
        var result = Result<int?>.Success(expectedData);

        // Act
        var hasData = result.TryGetData(out var data);

        // Assert
        hasData.ShouldBe(expectedHasData);
        data.ShouldBe(expectedData);
    }
}
