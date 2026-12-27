namespace Ghanavats.ResultPattern.Tests;

public class MatchTests
{
    [Fact]
    public void Match_ShouldThrowExceptionOnError_AndDoesNotExecuteAnyDelegates_WhenOnErrorPassedNull()
    {
        // Arrange
        var result = Result<string>.Success("SuccessMessage");

        var delegateCallCounter = 0;
        Func<Result<string>, string> trackInvocation = _ =>
        {
            delegateCallCounter++;
            return "Some Message Matched";
        };

        // Act
        Action action = () => result.Match(
            trackInvocation,
            null!,
            trackInvocation,
            trackInvocation);

        //Assert
        var exception = Assert.Throws<ArgumentNullException>(action);
        Assert.Equal("onError", exception.ParamName);
        Assert.Equal(0, delegateCallCounter);
    }

    [Fact]
    public void Match_ShouldThrowExceptionOnSuccess_AndDoesNotExecuteAnyDelegates_WhenOnSuccessPassedNull()
    {
        // Arrange
        var result = Result<string>.Error("ErrorMessage");

        var delegateCallCounter = 0;
        Func<Result<string>, string> trackInvocation = _ =>
        {
            delegateCallCounter++;
            return "Some Message Matched";
        };

        // Act
        Action action = () => result.Match(
            null!,
            trackInvocation,
            trackInvocation,
            trackInvocation);

        //Assert
        var exception = Assert.Throws<ArgumentNullException>(action);
        Assert.Equal("onSuccess", exception.ParamName);
        Assert.Equal(0, delegateCallCounter);
    }

    [Fact]
    public void Match_ShouldThrowExceptionOnNotFound_AndDoesNotExecuteAnyDelegates_WhenOnNotFoundPassedNull()
    {
        // Arrange
        var result = Result<string>.Success("Message Test");

        var delegateCallCounter = 0;
        Func<Result<string>, string> trackInvocation = (_) =>
        {
            delegateCallCounter++;
            return "Some Message Matched";
        };

        // Act
        Action action = () => result.Match(
            trackInvocation,
            trackInvocation,
            trackInvocation,
            null!);

        //Assert
        var exception = Assert.Throws<ArgumentNullException>(action);
        Assert.Equal("onNotFound", exception.ParamName);
        Assert.Equal(0, delegateCallCounter);
    }

    [Fact]
    public void Match_ShouldThrowExceptionOnInvalid_AndDoesNotExecuteAnyDelegates_WhenOnInvalidPassedNull()
    {
        // Arrange
        var result = Result<string>.Success("Message Test");

        var delegateCallCounter = 0;
        Func<Result<string>, string> trackInvocation = _ =>
        {
            delegateCallCounter++;
            return "Some Message Matched";
        };

        // Act
        Action action = () => result.Match(
            trackInvocation,
            trackInvocation,
            null!,
            trackInvocation);

        //Assert
        var exception = Assert.Throws<ArgumentNullException>(action);
        Assert.Equal("onInvalid", exception.ParamName);
        Assert.Equal(0, delegateCallCounter);
    }

    [Fact]
    public void Match_ShouldExecuteCorrectDelegate_WhenResultIsSuccess()
    {
        // Arrange
        var result = Result<int>.Success(123456789);

        var executedDelegates = new List<string>();

        // Act
        var actual = result.Match(
            onSuccess: _ =>
            {
                executedDelegates.Add("onSuccess");
                return "Success Message Matched";
            },
            onError: _ =>
            {
                executedDelegates.Add("onError");
                return "Error Message";
            },
            onInvalid: _ =>
            {
                executedDelegates.Add("onInvalid");
                return "Invalid Message";
            },
            onNotFound: _ =>
            {
                executedDelegates.Add("onNotFound");
                return "NotFound Message";
            });

        //Assert
        Assert.Equal("Success Message Matched", actual);
        Assert.Equal(["onSuccess"], executedDelegates);
    }

    [Fact]
    public void Match_ShouldExecuteCorrectDelegate_WhenResultIsError()
    {
        // Arrange
        var result = Result<string>.Error("Error Message");

        var executedDelegates = new List<string>();

        // Act
        var actual = result.Match(
            onSuccess: _ =>
            {
                executedDelegates.Add("onSuccess");
                return "Success Message";
            },
            onError: _ =>
            {
                executedDelegates.Add("onError");
                return "Error Message Matched";
            },
            onInvalid: _ =>
            {
                executedDelegates.Add("onInvalid");
                return "Invalid Message";
            },
            onNotFound: _ =>
            {
                executedDelegates.Add("onNotFound");
                return "NotFound Message";
            });

        //Assert
        Assert.Equal("Error Message Matched", actual);
        Assert.Equal(["onError"], executedDelegates);
    }

    [Fact]
    public void Match_ShouldExecuteCorrectDelegate_WhenResultIsInvalid()
    {
        // Arrange
        var result = Result<string>.Invalid(new Dictionary<string, string[]>
        {
            {
                "Key", ["Value"]
            }
        });

        var executedDelegates = new List<string>();

        // Act
        var actual = result.Match(
            onSuccess: _ =>
            {
                executedDelegates.Add("onSuccess");
                return "Success Message";
            },
            onError: _ =>
            {
                executedDelegates.Add("onError");
                return "Error Message";
            },
            onInvalid: _ =>
            {
                executedDelegates.Add("onInvalid");
                return "Invalid Message Matched";
            },
            onNotFound: _ =>
            {
                executedDelegates.Add("onNotFound");
                return "NotFound Message";
            });

        //Assert
        Assert.Equal("Invalid Message Matched", actual);
        Assert.Equal(["onInvalid"], executedDelegates);
    }

    [Fact]
    public void Match_ShouldExecuteCorrectDelegate_WhenResultIsNotFound()
    {
        // Arrange
        var result = Result<string>.NotFound();

        var executedDelegates = new List<string>();

        // Act
        var actual = result.Match(
            onSuccess: _ =>
            {
                executedDelegates.Add("onSuccess");
                return "Success Message";
            },
            onError: _ =>
            {
                executedDelegates.Add("onError");
                return "Error Message";
            },
            onInvalid: _ =>
            {
                executedDelegates.Add("onInvalid");
                return "Invalid Message";
            },
            onNotFound: _ =>
            {
                executedDelegates.Add("onNotFound");
                return "NotFound Message Matched";
            });

        //Assert
        Assert.Equal("NotFound Message Matched", actual);
        Assert.Equal(["onNotFound"], executedDelegates);
    }

    [Fact]
    public void Match_ShouldExecuteCorrectDelegate_WhenResultIsSuccessWithoutPayload()
    {
        // Arrange
        var result = Result.Success();
        var successWasCalled = false;
        var errorWasCalled = false;
        var invalidWasCalled = false;
        var notFoundWasCalled = false;

        // Act
        var actual = result.Match(
            _ =>
            {
                successWasCalled = true;
                return "Success Message Matched";
            },
            onError: _ =>
            {
                errorWasCalled = true;
                return "Error Message";
            },
            onInvalid: _ =>
            {
                invalidWasCalled = true;
                return "Invalid Message";
            },
            onNotFound: _ =>
            {
                notFoundWasCalled = true;
                return "NotFound Message";
            });

        //Assert
        Assert.Equal("Success Message Matched", actual);
        Assert.True(successWasCalled);
        Assert.False(errorWasCalled);
        Assert.False(invalidWasCalled);
        Assert.False(notFoundWasCalled);
    }

    [Fact]
    public void Match_ShouldExecuteCorrectDelegate_WhenResultIsSuccessWithNullData()
    {
        // Arrange
        var result = Result<decimal?>.Success(null);
        var successWasCalled = false;
        var errorWasCalled = false;
        var invalidWasCalled = false;
        var notFoundWasCalled = false;

        // Act
        var actual = result.Match(
            _ =>
            {
                successWasCalled = true;
                return "Success Message Matched";
            },
            onError: _ =>
            {
                errorWasCalled = true;
                return "Error Message";
            },
            onInvalid: _ =>
            {
                invalidWasCalled = true;
                return "Invalid Message";
            },
            onNotFound: _ =>
            {
                notFoundWasCalled = true;
                return "NotFound Message";
            });

        //Assert
        Assert.Equal("Success Message Matched", actual);
        Assert.True(successWasCalled);
        Assert.False(errorWasCalled);
        Assert.False(invalidWasCalled);
        Assert.False(notFoundWasCalled);
    }

    [Fact]
    public void Match_ShouldExecuteCorrectDelegate_WithOriginalResultInstance()
    {
        // Arrange
        var result = Result<bool>.Success(true);
        var successWasCalled = false;
        var errorWasCalled = false;
        var invalidWasCalled = false;
        var notFoundWasCalled = false;

        // Act
        Result<bool> receivedResult = null!;

        var actual = result.Match(
            onSuccess: successResult =>
            {
                receivedResult = successResult;
                successWasCalled = true;
                return "Success Message Matched";
            },
            onError: _ =>
            {
                errorWasCalled = true;
                return "Error Message";
            },
            onInvalid: _ =>
            {
                invalidWasCalled = true;
                return "Invalid Message";
            },
            onNotFound: _ =>
            {
                notFoundWasCalled = true;
                return "NotFound Message";
            });

        //Assert
        Assert.Equal("Success Message Matched", actual);
        Assert.Same(result, receivedResult);
        Assert.True(successWasCalled);
        Assert.False(errorWasCalled);
        Assert.False(invalidWasCalled);
        Assert.False(notFoundWasCalled);
    }

    [Fact]
    public void Match_ShouldReturnNull_WhenSuccessDelegateReturnsNull()
    {
        // Arrange
        var result = Result<bool>.Success(false);

        // Act
        Result<bool> receivedResult = null!;

        var actual = result.Match<string?>(
            onSuccess: successResult =>
            {
                receivedResult = successResult;
                return null;
            },
            onError: _ => "Error Message",
            onInvalid: _ => "Invalid Message",
            onNotFound: _ => "NotFound Message");

        //Assert
        Assert.Null(actual);
        Assert.Same(result, receivedResult);
    }

    [Fact]
    public void Match_ShouldPropagateException_WhenErrorDelegateThrowsException()
    {
        // Arrange
        var result = Result<bool>.Error("Error Message");
        var expectedException = new InvalidOperationException("Something has gone wrong.");

        // Act
        Action action = () => result.Match<string?>(
            onSuccess: _ => "Success Message",
            onError: _ => throw expectedException,
            onInvalid: _ => "Invalid Message",
            onNotFound: _ => "NotFound Message");

        //Assert
        var actualException = Assert.Throws<InvalidOperationException>(action);
        Assert.Same(expectedException, actualException);
    }
}
