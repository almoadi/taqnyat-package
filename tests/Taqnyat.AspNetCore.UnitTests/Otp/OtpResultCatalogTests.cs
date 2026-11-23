using Taqnyat.AspNetCore.Otp.Transport.Errors;
using Taqnyat.AspNetCore.TestKit.Documented;

namespace Taqnyat.AspNetCore.UnitTests.Otp;

/// <summary>Coverage guards: the library must know exactly the result codes the documentation lists.</summary>
public class OtpResultCatalogTests
{
    public static TheoryData<int, string> DocumentedRows()
    {
        var data = new TheoryData<int, string>();
        foreach (var row in DocumentedOtpResults.All)
        {
            data.Add(row.Code, row.Message);
        }

        return data;
    }

    [Fact]
    public void Every_enum_member_has_a_catalog_entry()
    {
        foreach (var code in Enum.GetValues<OtpResultCode>())
        {
            OtpResultCatalog.TryGet((int)code, out var info).ShouldBeTrue($"{code} is missing from the catalog");
            info.Code.ShouldBe(code);
        }
    }

    [Fact]
    public void Catalog_knows_exactly_the_documented_codes()
    {
        OtpResultCatalog.All.Select(e => (int)e.Code).Order().ShouldBe(DocumentedOtpResults.Codes.Order());
        Enum.GetValues<OtpResultCode>().Select(c => (int)c).Order().ShouldBe(DocumentedOtpResults.Codes.Order());
    }

    [Fact]
    public void Expectation_tables_cover_exactly_the_documented_codes()
    {
        ExpectedOtpClassification.SendCodes.Order().ShouldBe(DocumentedOtpResults.Codes.Order());
        ExpectedOtpClassification.VerifyCodes.Order().ShouldBe(DocumentedOtpResults.Codes.Order());
    }

    [Theory]
    [MemberData(nameof(DocumentedRows))]
    public void Catalog_texts_match_the_documentation(int code, string message)
    {
        OtpResultCatalog.TryGet(code, out var info).ShouldBeTrue();

        info.Message.ShouldBe(message);
    }

    [Fact]
    public void Unknown_codes_are_not_found() => OtpResultCatalog.TryGet(42, out _).ShouldBeFalse();
}
