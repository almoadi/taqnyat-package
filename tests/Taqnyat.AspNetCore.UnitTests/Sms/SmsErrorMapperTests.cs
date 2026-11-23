using System.Net;

using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Sms.Configuration;
using Taqnyat.AspNetCore.Sms.Transport.Errors;
using Taqnyat.AspNetCore.Sms.Transport.Wire;
using Taqnyat.AspNetCore.TestKit.Documented;
using Taqnyat.AspNetCore.TestKit.Support;

namespace Taqnyat.AspNetCore.UnitTests.Sms;

public class SmsErrorMapperTests
{
    private static SmsErrorMapper Create(Action<SmsOptions>? configure = null)
    {
        var options = new SmsOptions();
        configure?.Invoke(options);
        return new SmsErrorMapper(new TestOptionsMonitor<SmsOptions>(options));
    }

    public static TheoryData<int, string, bool> DocumentedRows()
    {
        var data = new TheoryData<int, string, bool>();
        foreach (var row in DocumentedSmsErrors.All)
        {
            data.Add(row.Code, row.Message, true);
            data.Add(row.Code, row.Message, false);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(DocumentedRows))]
    public void Maps_every_documented_error_with_or_without_the_error_code_field(int code, string message, bool includeCode)
    {
        var envelope = new ErrorWireResponse { StatusCode = 400, Message = message, ErrorCode = includeCode ? code : null };

        var error = Create().Map(HttpStatusCode.BadRequest, envelope);

        error.VendorCode.ShouldBe(code);
        error.Kind.ShouldBe(ExpectedSmsClassification.Kind(code));
        error.IsTransient.ShouldBe(ExpectedSmsClassification.IsTransient(code));
        error.HttpStatusCode.ShouldBe(400);
        error.Message.ShouldBe(message);
    }

    [Fact]
    public void Known_code_wins_even_when_the_message_is_localised_or_missing()
    {
        var error = Create().Map(HttpStatusCode.BadRequest, new ErrorWireResponse { ErrorCode = 14, Message = "اسم المرسل غير مفعل" });
        error.VendorCode.ShouldBe(14);
        error.Kind.ShouldBe(TaqnyatErrorKind.InvalidSender);
        error.Message.ShouldBe("اسم المرسل غير مفعل");

        var noText = Create().Map(HttpStatusCode.BadRequest, new ErrorWireResponse { ErrorCode = 14 });
        noText.Message.ShouldBe("Sender Name not active");
    }

    [Fact]
    public void Unknown_code_on_a_400_is_reported_as_unknown_but_keeps_the_raw_code_and_text()
    {
        var error = Create().Map(HttpStatusCode.BadRequest, new ErrorWireResponse { ErrorCode = 999, Message = "brand new error" });

        error.Kind.ShouldBe(TaqnyatErrorKind.Unknown);
        error.VendorCode.ShouldBe(999);
        error.Message.ShouldBe("brand new error");
    }

    [Fact]
    public void Unrecognised_message_without_a_code_on_a_400_is_a_validation_error()
    {
        var error = Create().Map(HttpStatusCode.BadRequest, new ErrorWireResponse { Message = "some new complaint" });

        error.Kind.ShouldBe(TaqnyatErrorKind.Validation);
        error.VendorCode.ShouldBeNull();
        error.Message.ShouldBe("some new complaint");
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, TaqnyatErrorKind.Authentication)]
    [InlineData(HttpStatusCode.MethodNotAllowed, TaqnyatErrorKind.MethodNotAllowed)]
    [InlineData(HttpStatusCode.UnprocessableEntity, TaqnyatErrorKind.Validation)]
    [InlineData(HttpStatusCode.TooManyRequests, TaqnyatErrorKind.RateLimited)]
    [InlineData(HttpStatusCode.BadGateway, TaqnyatErrorKind.ServiceUnavailable)]
    public void Non_400_statuses_fall_back_to_the_http_mapping(HttpStatusCode status, TaqnyatErrorKind kind)
    {
        var error = Create().Map(status, envelope: null);

        error.Kind.ShouldBe(kind);
        error.HttpStatusCode.ShouldBe((int)status);
    }

    [Fact]
    public void Uses_the_vendor_text_of_a_documented_401()
    {
        var error = Create().Map(HttpStatusCode.Unauthorized, new ErrorWireResponse { StatusCode = 401, Message = "invalid credentials information" });

        error.Message.ShouldBe("invalid credentials information");
    }

    [Fact]
    public void Configured_message_overrides_replace_the_vendor_text()
    {
        var mapper = Create(o => o.ErrorMessages[14] = "Sender is inactive");

        var error = mapper.Map(HttpStatusCode.BadRequest, new ErrorWireResponse { ErrorCode = 14, Message = "Sender Name not active" });

        error.Message.ShouldBe("Sender is inactive");
        error.Kind.ShouldBe(TaqnyatErrorKind.InvalidSender);
    }

    [Theory]
    [InlineData(135, "Missing variable: code", "variableName", "code")]
    [InlineData(134, "Variables count does not match template. Expected: 3", "count", "3")]
    [InlineData(137, "Variable otp exceeds maximum length: 6", "variableName", "otp")]
    [InlineData(137, "Variable otp exceeds maximum length: 6", "maxLength", "6")]
    [InlineData(138, "Invalid type for variable amount. Expected: number", "type", "number")]
    [InlineData(136, "Invalid characters or spaces in variable: name", "variableName", "name")]
    [InlineData(132, "Undefined type for variable: city", "variableName", "city")]
    public void Extracts_template_details_from_the_message(int code, string message, string key, string expected)
    {
        var error = Create().Map(HttpStatusCode.BadRequest, new ErrorWireResponse { ErrorCode = code, Message = message });

        error.Details[key].ShouldBe(expected);
    }
}
