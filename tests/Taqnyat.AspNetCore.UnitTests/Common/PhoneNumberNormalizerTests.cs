using Taqnyat.AspNetCore.Common.Configuration;
using Taqnyat.AspNetCore.Common.Phone;
using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.TestKit.Support;

namespace Taqnyat.AspNetCore.UnitTests.Common;

public class PhoneNumberNormalizerTests
{
    private static PhoneNumberNormalizer Create(Action<PhoneOptions>? configure = null)
    {
        var options = new TaqnyatOptions();
        configure?.Invoke(options.Phone);
        return new PhoneNumberNormalizer(new TestOptionsMonitor<TaqnyatOptions>(options));
    }

    [Theory]
    [InlineData("966500000000", "966500000000")]        // already in Taqnyat format
    [InlineData("+966500000000", "966500000000")]        // plus sign
    [InlineData("00966500000000", "966500000000")]       // 00 dial prefix
    [InlineData("0500000000", "966500000000")]           // local with trunk prefix
    [InlineData("+966 50 000 0000", "966500000000")]     // separators
    [InlineData("(966) 50-000-0000", "966500000000")]
    [InlineData("  966500000000  ", "966500000000")]
    [InlineData("٠٥٠٠٠٠٠٠٠٠", "966500000000")]          // Arabic-Indic digits
    [InlineData("447700900123", "447700900123")]         // other country, already international
    public void Normalizes_unambiguous_input(string input, string expected)
    {
        var result = Create().Normalize(input);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("96650x000000")]
    [InlineData("966-500-000-000#")]
    [InlineData("12345")]                    // too short
    [InlineData("9665000000000000000")]      // too long
    [InlineData("+0500000000")]              // plus followed by a trunk 0
    [InlineData("++966500000000")]
    [InlineData("966+500000000")]
    public void Rejects_malformed_input(string? input)
    {
        var result = Create().Normalize(input);

        result.IsSuccess.ShouldBeFalse();
        result.Error!.Kind.ShouldBe(TaqnyatErrorKind.InvalidRecipient);
    }

    [Fact]
    public void Never_leaks_the_full_number_in_the_error()
    {
        var result = Create().Normalize("96650abc0000");

        result.Error!.Details["value"].ShouldNotContain("96650abc0000");
        result.Error.Details["value"].ShouldContain("*");
    }

    [Fact]
    public void Uses_configured_country_code_and_trunk_prefix()
    {
        var egypt = Create(p => p.DefaultCountryCode = "20");

        egypt.Normalize("01012345678").Value.ShouldBe("201012345678");
    }

    [Fact]
    public void Empty_trunk_prefix_disables_local_number_completion()
    {
        var strict = Create(p => p.TrunkPrefix = string.Empty);

        // without completion a leading 0 is just an invalid country code
        strict.Normalize("0500000000").IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Honours_configured_digit_limits()
    {
        var narrow = Create(p => { p.MinDigits = 12; p.MaxDigits = 12; });

        narrow.Normalize("966500000000").IsSuccess.ShouldBeTrue();
        narrow.Normalize("96650000000").IsSuccess.ShouldBeFalse();
    }
}
