using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Common.Validation;

namespace Taqnyat.AspNetCore.UnitTests.Common;

public class ValidationErrorsTests
{
    [Fact]
    public void Starts_empty_and_succeeds()
    {
        var errors = new ValidationErrors();

        errors.Any.ShouldBeFalse();
        errors.ToOptionsResult().Succeeded.ShouldBeTrue();
    }

    [Fact]
    public void Require_adds_only_when_the_rule_fails()
    {
        var errors = new ValidationErrors().Require(true, "a", "fine").Require(false, "b", "broken");

        errors.Any.ShouldBeTrue();
        errors.ToError().Details.Keys.ShouldBe(["b"]);
    }

    [Fact]
    public void Error_has_validation_kind_and_joined_message()
    {
        var error = new ValidationErrors().Add("body", "is required").Add("sender", "is missing").ToError();

        error.Kind.ShouldBe(TaqnyatErrorKind.Validation);
        error.Message.ShouldBe("body: is required sender: is missing");
        error.Details["body"].ShouldBe("is required");
    }

    [Fact]
    public void Duplicate_fields_do_not_overwrite_each_other()
    {
        var error = new ValidationErrors().Add("recipients", "first").Add("recipients", "second").ToError();

        error.Details.Count.ShouldBe(2);
    }
}
