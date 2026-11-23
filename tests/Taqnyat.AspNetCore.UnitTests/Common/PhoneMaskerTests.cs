using Taqnyat.AspNetCore.Common.Http;

namespace Taqnyat.AspNetCore.UnitTests.Common;

public class PhoneMaskerTests
{
    [Theory]
    [InlineData("966500000000", "966*******00")]
    [InlineData("12345", "*****")]
    [InlineData("1234567", "123**67")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void Masks_the_middle(string? input, string expected) => PhoneMasker.Mask(input).ShouldBe(expected);
}
