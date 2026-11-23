using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.UnitTests.Common;

public class TaqnyatResultTests
{
    private static readonly TaqnyatError SampleError = new(TaqnyatErrorKind.InvalidSender, "Sender Name not active");

    [Fact]
    public void Success_exposes_value_and_no_error()
    {
        var result = TaqnyatResult<int>.Success(7);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(7);
        result.Error.ShouldBeNull();
    }

    [Fact]
    public void Failure_exposes_error_and_no_value()
    {
        var result = TaqnyatResult<string>.Failure(SampleError);

        result.IsSuccess.ShouldBeFalse();
        result.Value.ShouldBeNull();
        result.Error.ShouldBeSameAs(SampleError);
    }

    [Fact]
    public void Map_transforms_success_and_passes_failure_through()
    {
        TaqnyatResult<int>.Success(2).Map(v => v * 10).Value.ShouldBe(20);

        var mapped = TaqnyatResult<int>.Failure(SampleError).Map(v => v * 10);
        mapped.IsSuccess.ShouldBeFalse();
        mapped.Error.ShouldBeSameAs(SampleError);
    }

    [Fact]
    public void Match_invokes_the_branch_that_applies()
    {
        TaqnyatResult<int>.Success(3).Match(v => $"ok {v}", e => "bad").ShouldBe("ok 3");
        TaqnyatResult<int>.Failure(SampleError).Match(v => "ok", e => e.Message).ShouldBe("Sender Name not active");
    }

    [Fact]
    public void Success_rejects_null()
    {
        Should.Throw<ArgumentNullException>(() => TaqnyatResult<string>.Success(null!));
    }

    [Fact]
    public void Error_details_default_to_empty()
    {
        SampleError.Details.ShouldBeEmpty();
    }
}
