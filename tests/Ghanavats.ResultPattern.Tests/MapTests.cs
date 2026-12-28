using Ghanavats.ResultPattern.Enums;

namespace Ghanavats.ResultPattern.Tests;

public class MapTests
{
    [Fact]
    public void Map_ShouldReturnNewResult()
    {
        // Arrange
        var result = Result<int>.Success(1);

        // Act
        var actual = result.Map(x => x * 2);

        // Assert
        Assert.NotNull(actual);
        Assert.Equal(2, actual.Data);
        Assert.Equal(ResultStatus.Ok, actual.Status);
        Assert.NotSame(result, actual);
    }

    [Fact]
    public void Map_ShouldSkipTransforming_WhenDataNotProvided()
    {
        // Arrange
        Result<int> result = Result.Success();

        var invocationCounter = 0;
        Func<int, string> trackTransformerInvocation = _ =>
        {
            invocationCounter++;
            const int calc = 123 * 3;
            return calc.ToString();
        };

        // Act
        var actual = result.Map(trackTransformerInvocation);

        // Assert
        Assert.NotNull(actual);
        Assert.Equal(ResultStatus.Ok, actual.Status);
        Assert.Equal(0, invocationCounter);
        Assert.Null(actual.Data);
        Assert.NotSame(result, actual);
    }

    [Fact]
    public void Map_ShouldPerformTransformingAndPreserveDetails_WhenDataProvidedWithSuccessMessage()
    {
        // Arrange
        var result = Result<int>.Success(41, "Calculation done.");

        // Act
        var actual = result.Map(x => x * 3);

        // Assert
        Assert.NotNull(actual);
        Assert.Equal(123, actual.Data);
        Assert.Equal(ResultStatus.Ok, actual.Status);
        Assert.Equal("Calculation done.", actual.SuccessMessage);
    }

    [Fact]
    public void Map_ShouldPerformTransformingAndPreserveDetails_WhenDataProvidedAsZero()
    {
        // Arrange
        var result = Result<int?>.Success(0, "Calculation done.");

        var invocationCounter = 0;
        Func<int?, string?> trackTransformerInvocation = transformer =>
        {
            invocationCounter++;
            var calc = transformer * 30;
            return calc.ToString();
        };
        
        // Act
        var actual = result.Map(trackTransformerInvocation);

        // Assert
        Assert.NotNull(actual);
        Assert.Equal(1, invocationCounter);
        Assert.Equal("0", actual.Data);
        Assert.Equal(ResultStatus.Ok, actual.Status);
        Assert.Equal("Calculation done.", actual.SuccessMessage);
    }

    [Fact]
    public void Map_ShouldNotPerformTransformingAndShouldPreserveErrorDetails_WhenResultIsError()
    {
        // Arrange
        var result = Result<int>.Error("Customer already exists.", ErrorKind.Conflict);

        var invocationCounter = 0;
        Func<int, string?> trackTransformerInvocation = _ =>
        {
            invocationCounter++;
            return string.Empty;
        };
        
        // Act
        var actual = result.Map(trackTransformerInvocation);

        // Assert
        Assert.NotNull(actual);
        Assert.Equal(ResultStatus.Error, actual.Status);
        Assert.Equal(ErrorKind.Conflict, actual.Kind);
        Assert.Equal("Customer already exists.", actual.ErrorMessages[0]);
        Assert.Equal(0, invocationCounter);
    }

    [Fact]
    public void Map_ShouldNotPerformTransformingAndShouldPreserveInvalidDetails_WhenResultIsInvalid()
    {
        // Arrange
        var result = Result<int>.Invalid(new Dictionary<string, string[]>
        {
            {
                "field1", ["error1"]
            },
            {
                "field2", ["error2"]
            }
        });
        
        var invocationCounter = 0;
        Func<int, string> trackTransformerInvocation = _ =>
        {
            invocationCounter++;
            return string.Empty;
        };

        // Act
        var actual = result.Map(trackTransformerInvocation);

        // Assert
        Assert.NotNull(actual);
        Assert.Equal(ResultStatus.Invalid, actual.Status);
        Assert.Equal(new Dictionary<string, string[]>
        {
            {
                "field1", ["error1"]
            },
            {
                "field2", ["error2"]
            }
        }, actual.ValidationErrorsByField);
        Assert.Equal(0, invocationCounter);
    }

    [Fact]
    public void Map_ShouldNotPerformTransformingAndShouldPreserveNotFoundDetails_WhenResultIsNotFound()
    {
        // Arrange
        var result = Result<int>.NotFound();

        var invocationCounter = 0;
        Func<int, string> trackTransformerInvocation = _ =>
        {
            invocationCounter++;
            return string.Empty;
        };
        
        // Act
        var actual = result.Map(trackTransformerInvocation);

        // Assert
        Assert.NotNull(actual);
        Assert.Equal(ResultStatus.NotFound, actual.Status);
        Assert.Equal(0, invocationCounter);
    }

    [Theory]
    [InlineData(null, 0, null, 0, false)]
    [InlineData("", 1, "", 0, true)]
    public void Map_ShouldNotPerformTransformingAndShouldPreserveSuccessDetails_WhenChainedMapUsed_AndOneReturnsNull(
        string? expectedTransformerReturn,
        int expectedTransformerInvocationCount,
        string? expectedFirstTransformerData,
        int? expectedSecondTransformerData,
        bool expectedDataAvailability)
    {
        // Arrange/Act
        var original = Result<int>.Success(42, "Customer retrieved.");
        var first = original.Map<string?>(_ => expectedTransformerReturn);

        var invocationCounter = 0;
        Func<string?, int> trackTransformerInvocation = _ =>
        {
            invocationCounter++;
            return 0;
        };

        var second = first.Map(trackTransformerInvocation);

        // Assert
        Assert.NotNull(first);
        Assert.NotNull(second);

        Assert.Equal(ResultStatus.Ok, first.Status);
        Assert.Equal(ResultStatus.Ok, second.Status);

        Assert.Equal("Customer retrieved.", first.SuccessMessage);
        Assert.Equal("Customer retrieved.", second.SuccessMessage);

        Assert.Equal(expectedFirstTransformerData, first.Data);
        Assert.Equal(expectedSecondTransformerData, second.Data);

        Assert.Equal(expectedTransformerInvocationCount, invocationCounter);
        
        Assert.Equal(expectedDataAvailability, second.TryGetData(out _));
    }

    [Fact]
    public void Map_ShouldPropagateOriginalException_WhenTransformerThrows()
    {
        // Arrange
        var result = Result<int>.Success(42, "Customer retrieved.");
        var expectedException = new InvalidOperationException();
        
        // Act
        Action act = () => result.Map<string>(_ => throw expectedException);

        // Assert
        var actualException = Assert.Throws<InvalidOperationException>(act);
        Assert.Same(expectedException, actualException);
    }
    
    [Fact]
    public void Map_ShouldPreserveSuccess_WhenTransformerReturnsNull()
    {
        // Arrange
        var expectedValidationResult = new Dictionary<string, string[]>
        {
            {
                "property", ["issue"]
            }
        };
            
        var result = Result<int>.Invalid(expectedValidationResult);
        
        // Act
        var actual = result.Map<string?>(_ => null);

        // Assert
        Assert.NotNull(actual);
        Assert.Null(actual.Data);
        Assert.Equal(ResultStatus.Invalid, actual.Status);
        Assert.Equal(expectedValidationResult, actual.ValidationErrorsByField);
    }
    
    [Fact]
    public void Map_ShouldThrowArgumentNullException_WhenTransformerIsNull()
    {
        // Arrange
        var result = Result<int>.Success(12, "Customer retrieved.");
        
        // Act
        Action action = () => result.Map<string>(null!);

        // Assert
        var actualException = Assert.Throws<ArgumentNullException>(action);
        Assert.Equal("transformer", actualException.ParamName);
    }
}
