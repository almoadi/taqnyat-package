using Taqnyat.AspNetCore.Sms.Transport.Errors;
using Taqnyat.AspNetCore.TestKit.Documented;

namespace Taqnyat.AspNetCore.UnitTests.Sms;

/// <summary>Coverage guards: the library must know exactly the codes the documentation lists.</summary>
public class SmsErrorCatalogTests
{
    public static TheoryData<int, string> DocumentedRows()
    {
        var data = new TheoryData<int, string>();
        foreach (var row in DocumentedSmsErrors.All)
        {
            data.Add(row.Code, row.Message);
        }

        return data;
    }

    [Fact]
    public void Every_enum_member_has_a_catalog_entry()
    {
        foreach (var code in Enum.GetValues<SmsErrorCode>())
        {
            SmsErrorCatalog.TryGetByCode((int)code, out var info).ShouldBeTrue($"{code} is missing from the catalog");
            info.Code.ShouldBe(code);
        }
    }

    [Fact]
    public void Catalog_and_enum_have_the_same_size_and_unique_codes()
    {
        SmsErrorCatalog.All.Count.ShouldBe(Enum.GetValues<SmsErrorCode>().Length);
        SmsErrorCatalog.All.Select(e => e.Code).Distinct().Count().ShouldBe(SmsErrorCatalog.All.Count);
    }

    [Fact]
    public void Catalog_knows_exactly_the_documented_codes()
    {
        SmsErrorCatalog.All.Select(e => (int)e.Code).Order().ShouldBe(DocumentedSmsErrors.Codes.Order());
    }

    [Fact]
    public void Expectation_table_covers_exactly_the_documented_codes()
    {
        ExpectedSmsClassification.Codes.Order().ShouldBe(DocumentedSmsErrors.Codes.Order());
    }

    [Fact]
    public void Documented_table_has_the_expected_shape()
    {
        DocumentedSmsErrors.Codes.Count.ShouldBe(26);
        DocumentedSmsErrors.All.Count.ShouldBe(28); // 132 and 136 each list two messages
    }

    [Theory]
    [MemberData(nameof(DocumentedRows))]
    public void Every_documented_message_is_recognised_by_its_text_alone(int code, string message)
    {
        SmsErrorCatalog.TryGetByMessage(message, out var info, out _).ShouldBeTrue($"'{message}' was not recognised");
        ((int)info.Code).ShouldBe(code);
    }

    [Theory]
    [MemberData(nameof(DocumentedRows))]
    public void Every_documented_code_is_classified_as_specified(int code, string message)
    {
        _ = message;
        SmsErrorCatalog.TryGetByCode(code, out var info).ShouldBeTrue();

        info.Kind.ShouldBe(ExpectedSmsClassification.Kind(code));
        info.IsTransient.ShouldBe(ExpectedSmsClassification.IsTransient(code));
    }

    [Fact]
    public void Unknown_codes_and_messages_are_not_found()
    {
        SmsErrorCatalog.TryGetByCode(999, out _).ShouldBeFalse();
        SmsErrorCatalog.TryGetByMessage("something nobody documented", out _, out _).ShouldBeFalse();
    }
}
