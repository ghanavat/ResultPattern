using FluentValidation.Results;
using Ghanavats.ResultPattern.Enums;
using Shouldly;

namespace Ghanavats.ResultPattern.Tests.AggregateTests;

public class AggregateExtensionsTests
{
    [Fact]
    public void Aggregate_keeps_duplicate_messages_and_repeated_fields_in_order()
    {
        var groups = Result.Aggregate(
            Result.Invalid(new ValidationResult([new ValidationFailure("Email", "Required")])),
            Result.Error("First failure"),
            Result.Invalid(new Dictionary<string, string[]> { ["Email"] = ["Too long", "Invalid format"] }),
            Result.Error("Second failure"),
            Result.Error("First failure")).ToArray();

        groups.Length.ShouldBe(2);

        var invalid = groups[0];
        invalid.Status.ShouldBe(ResultStatus.Invalid);
        invalid.Messages.ShouldBeEmpty();
        var fields = invalid.ValidationErrorsPair.ToArray();
        fields.Length.ShouldBe(2);
        fields[0].Key.ShouldBe("Email");
        fields[0].Value.ShouldBe(new[] { "Required" });
        fields[1].Key.ShouldBe("Email");
        fields[1].Value.ShouldBe(new[] { "Too long", "Invalid format" });

        var errors = groups[1];
        errors.Status.ShouldBe(ResultStatus.Error);
        errors.Messages.ToArray().ShouldBe(new string?[] { "First failure", "Second failure", "First failure" });
        errors.ValidationErrorsPair.ShouldBeEmpty();
    }

    [Fact]
    public void Aggregate_returns_no_groups_for_empty_or_ignored_inputs()
    {
        Result.Aggregate().ShouldBeEmpty();
        Result.Aggregate(Result.Success(), Result.NotFound()).ShouldBeEmpty();
    }

    [Fact]
    public void Aggregate_ignores_success_and_not_found_before_errors()
    {
        var group = Result.Aggregate(Result.Success(), Result.NotFound(), Result.Error("Failure")).Single();

        group.Status.ShouldBe(ResultStatus.Error);
        group.Messages.Single().ShouldBe("Failure");
    }

    [Fact]
    public void Aggregate_preserves_groups_when_ignored_results_follow_failures()
    {
        var groups = Result.Aggregate(
            Result.Error("Failure"),
            Result.Success(),
            Result.Invalid(new Dictionary<string, string[]> { ["Name"] = ["Required"] }),
            Result.NotFound());

        groups.Select(group => group.Status).ToArray().ShouldBe(new[] { ResultStatus.Error, ResultStatus.Invalid });
    }

    [Fact]
    public void Aggregate_preserves_errors_after_repeated_ignored_results()
    {
        var group = Result.Aggregate(
            Result.Success(), Result.Success(), Result.NotFound(), Result.NotFound(), Result.Error("Failure")).Single();

        group.Status.ShouldBe(ResultStatus.Error);
        group.Messages.Single().ShouldBe("Failure");
    }
}
