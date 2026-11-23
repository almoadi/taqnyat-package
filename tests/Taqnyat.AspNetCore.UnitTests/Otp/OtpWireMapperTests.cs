using System.Text.Json;

using Taqnyat.AspNetCore.Otp.Configuration;
using Taqnyat.AspNetCore.Otp.Contracts;
using Taqnyat.AspNetCore.Otp.Transport;

namespace Taqnyat.AspNetCore.UnitTests.Otp;

public class OtpWireMapperTests
{
    private static readonly OtpSendCommand Send = new("966500000000", "Taqnyat", OtpLanguage.Arabic, "req-1", "some note");
    private static readonly OtpCheckCommand Check = new("966500000000", "Taqnyat", OtpLanguage.English, "req-1", "6240");

    [Fact]
    public void Send_body_matches_the_documented_sample()
    {
        var json = JsonSerializer.Serialize(OtpWireMapper.ToWire(Send, "TOKEN", new OtpOptions()), OtpJsonContext.Default.OtpWireRequest);

        json.ShouldBe("""{"apiKey":"TOKEN","numbers":["966500000000"],"method":"sms","sender":"Taqnyat","lang":"ar","requestId":"req-1","note":"some note","returnJson":1}""");
    }

    [Fact]
    public void Check_body_adds_the_active_key()
    {
        var json = JsonSerializer.Serialize(OtpWireMapper.ToWire(Check, "TOKEN", new OtpOptions()), OtpJsonContext.Default.OtpWireRequest);

        json.ShouldBe("""{"apiKey":"TOKEN","numbers":["966500000000"],"method":"sms","sender":"Taqnyat","lang":"en","requestId":"req-1","returnJson":1,"activeKey":"6240"}""");
    }

    [Fact]
    public void Array_form_wraps_the_object()
    {
        var wire = OtpWireMapper.ToWire(Send, "TOKEN", new OtpOptions());

        JsonSerializer.Serialize(new[] { wire }, OtpJsonContext.Default.OtpWireRequestArray).ShouldStartWith("[{\"apiKey\":\"TOKEN\"");
    }

    [Fact]
    public void Settings_drive_method_and_return_json()
    {
        var wire = OtpWireMapper.ToWire(Send, "TOKEN", new OtpOptions { Method = "voice", ReturnJson = false });

        wire.Method.ShouldBe("voice");
        wire.ReturnJson.ShouldBeNull();
        JsonSerializer.Serialize(wire, OtpJsonContext.Default.OtpWireRequest).ShouldNotContain("returnJson");
    }

    [Theory]
    [InlineData(OtpLanguage.Arabic, "ar")]
    [InlineData(OtpLanguage.English, "en")]
    public void Maps_languages_to_wire_codes(OtpLanguage language, string expected) =>
        OtpWireMapper.LanguageCode(language).ShouldBe(expected);
}
