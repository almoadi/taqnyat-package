using System.Text.Json;

using Taqnyat.AspNetCore.Common.Results;
using Taqnyat.AspNetCore.Sms.Configuration;
using Taqnyat.AspNetCore.Sms.Contracts;
using Taqnyat.AspNetCore.Sms.Transport;
using Taqnyat.AspNetCore.Sms.Transport.Wire;

namespace Taqnyat.AspNetCore.UnitTests.Sms;

public class SmsWireMapperTests
{
    private static readonly SmsOptions Defaults = new();

    private static T Read<T>(string json, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> info) =>
        JsonSerializer.Deserialize(json, info)!;

    [Fact]
    public void Maps_the_documented_send_response()
    {
        var wire = Read(
            """{"statusCode":201,"messageId":5452899970,"cost":0.026,"currency":"SAR","totalCount":1,"msgLength":1,"accepted":"[966500000000,]","rejected":"[]"}""",
            SmsJsonContext.Default.SendMessageWireResponse);

        var result = SmsWireMapper.ToSendResult(wire).Value!;

        result.MessageId.ShouldBe(5452899970);
        result.Cost.ShouldBe(0.026m);
        result.Currency.ShouldBe("SAR");
        result.TotalCount.ShouldBe(1);
        result.MessageLength.ShouldBe(1);
        result.Accepted.ShouldBe(["966500000000"]);
        result.Rejected.ShouldBeEmpty();
    }

    [Fact]
    public void Scheduled_responses_report_the_cost_as_balance()
    {
        var wire = Read(
            """{"statusCode":201,"messageId":5453165288,"balance":0.026,"currency":"SAR","totalCount":1,"msgLength":1,"accepted":"[966000000000,]","rejected":"[]"}""",
            SmsJsonContext.Default.SendMessageWireResponse);

        SmsWireMapper.ToSendResult(wire).Value!.Cost.ShouldBe(0.026m);
    }

    [Fact]
    public void Numbers_sent_as_strings_are_accepted()
    {
        var wire = Read(
            """{"messageId":"77","cost":"0.5","totalCount":"2","msgLength":"1","accepted":["966500000000","966500000001"],"rejected":["966500000002"]}""",
            SmsJsonContext.Default.SendMessageWireResponse);

        var result = SmsWireMapper.ToSendResult(wire).Value!;

        result.MessageId.ShouldBe(77);
        result.Cost.ShouldBe(0.5m);
        result.Accepted.Count.ShouldBe(2);
        result.Rejected.ShouldBe(["966500000002"]);
    }

    [Fact]
    public void A_success_without_a_message_id_is_an_invalid_response()
    {
        var result = SmsWireMapper.ToSendResult(new SendMessageWireResponse { StatusCode = 201 });

        result.IsSuccess.ShouldBeFalse();
        result.Error.Kind.ShouldBe(TaqnyatErrorKind.InvalidResponse);
    }

    [Fact]
    public void Maps_the_documented_balance_response()
    {
        var wire = Read(
            """{"statusCode":200,"accountStatus":"active","accountExpiryDate":"23-08-2021","balance":"2044.000","currency":"SAR"}""",
            SmsJsonContext.Default.BalanceWireResponse);

        var balance = SmsWireMapper.ToBalance(wire, Defaults).Value!;

        balance.Balance.ShouldBe(2044m);
        balance.Currency.ShouldBe("SAR");
        balance.IsActive.ShouldBeTrue();
        balance.ExpiryDate.ShouldBe(new DateOnly(2021, 8, 23));
    }

    [Fact]
    public void Unparseable_expiry_date_is_just_unknown()
    {
        var wire = new BalanceWireResponse { Balance = 1m, AccountExpiryDate = "next year" };

        SmsWireMapper.ToBalance(wire, Defaults).Value!.ExpiryDate.ShouldBeNull();
    }

    [Fact]
    public void Expiry_format_comes_from_options()
    {
        var wire = new BalanceWireResponse { Balance = 1m, AccountExpiryDate = "2021/08/23" };

        SmsWireMapper.ToBalance(wire, new SmsOptions { ExpiryDateFormat = "yyyy/MM/dd" }).Value!.ExpiryDate
            .ShouldBe(new DateOnly(2021, 8, 23));
    }

    [Fact]
    public void A_balance_response_without_a_balance_is_invalid()
    {
        SmsWireMapper.ToBalance(new BalanceWireResponse(), Defaults).Error!.Kind.ShouldBe(TaqnyatErrorKind.InvalidResponse);
    }

    [Fact]
    public void Maps_senders_and_destinations()
    {
        var wire = Read(
            """{"statusCode":201,"senders":[{"senderName":"A","status":"active","destination":"KSA"},{"senderName":"B","status":"active","destination":"international"},{"senderName":"C","status":"suspended","destination":"mars"},{"senderName":"","status":"active","destination":"KSA"}]}""",
            SmsJsonContext.Default.SendersWireResponse);

        var senders = SmsWireMapper.ToSenders(wire);

        senders.Count.ShouldBe(3); // the unnamed one is dropped
        senders[0].Destination.ShouldBe(SenderDestination.Ksa);
        senders[1].Destination.ShouldBe(SenderDestination.International);
        senders[2].Destination.ShouldBe(SenderDestination.Other);
        senders[2].DestinationName.ShouldBe("mars");
        senders[2].IsActive.ShouldBeFalse();
        senders[0].IsActive.ShouldBeTrue();
    }

    [Fact]
    public void No_senders_array_is_an_empty_list() =>
        SmsWireMapper.ToSenders(new SendersWireResponse()).ShouldBeEmpty();

    [Fact]
    public void Maps_service_status()
    {
        var wire = Read(
            """{"statusCode":400,"status":{"service":"SMS","description":"Service is down for maintenance"}}""",
            SmsJsonContext.Default.StatusWireResponse);

        var status = SmsWireMapper.ToStatus(isOperational: false, wire).Value!;

        status.IsOperational.ShouldBeFalse();
        status.Service.ShouldBe("SMS");
        status.Description.ShouldBe("Service is down for maintenance");
    }

    [Fact]
    public void Status_without_a_status_object_is_invalid() =>
        SmsWireMapper.ToStatus(true, new StatusWireResponse()).Error!.Kind.ShouldBe(TaqnyatErrorKind.InvalidResponse);

    [Fact]
    public void Schedules_are_converted_to_the_configured_zone_and_format()
    {
        // 12:00 UTC is 15:00 in Riyadh (UTC+3, no daylight saving).
        var text = SmsWireMapper.FormatSchedule(new DateTimeOffset(2030, 6, 1, 12, 0, 0, TimeSpan.Zero), Defaults);

        text.ShouldBe("2030-06-01T15:00");
    }

    [Fact]
    public void Schedule_offsets_are_respected()
    {
        var text = SmsWireMapper.FormatSchedule(new DateTimeOffset(2030, 6, 1, 15, 0, 0, TimeSpan.FromHours(3)), Defaults);

        text.ShouldBe("2030-06-01T15:00");
    }

    [Fact]
    public void Schedule_zone_and_format_come_from_options()
    {
        var options = new SmsOptions { ScheduleTimeZone = "UTC", ScheduleDateTimeFormat = "yyyy/MM/dd HH:mm:ss" };

        SmsWireMapper.FormatSchedule(new DateTimeOffset(2030, 6, 1, 12, 5, 9, TimeSpan.Zero), options)
            .ShouldBe("2030/06/01 12:05:09");
    }

    [Fact]
    public void Schedule_request_carries_the_delete_id()
    {
        var request = new ScheduleSmsRequest
        {
            Recipients = ["966500000000"],
            Body = "later",
            Sender = "Taqnyat",
            ScheduledAt = new DateTimeOffset(2030, 6, 1, 12, 0, 0, TimeSpan.Zero),
        };

        var wire = SmsWireMapper.ToWire(request, 42, Defaults);

        wire.DeleteId.ShouldBe(42);
        wire.ScheduledDatetime.ShouldBe("2030-06-01T15:00");
        wire.Body.ShouldBe("later");
    }

    [Fact]
    public void Serialises_the_documented_request_shapes()
    {
        var plain = JsonSerializer.Serialize(
            SmsWireMapper.ToWire(new SendSmsRequest { Recipients = ["966500000000"], Body = "hi", Sender = "S" }),
            SmsJsonContext.Default.SendMessageWireRequest);
        plain.ShouldBe("""{"recipients":["966500000000"],"body":"hi","sender":"S"}""");

        var template = JsonSerializer.Serialize(
            SmsWireMapper.ToWire(new SendTemplateSmsRequest
            {
                Recipients = ["966500000000"],
                TemplateName = "T",
                Sender = "S",
                CampaignName = "C",
                Variables = new Dictionary<string, string> { ["code"] = "1234" },
            }),
            SmsJsonContext.Default.TemplateMessageWireRequest);
        template.ShouldBe("""{"recipients":["966500000000"],"templateName":"T","sender":"S","campaignName":"C","variables":{"code":"1234"}}""");

        JsonSerializer.Serialize(new CancelWireRequest { DeleteId = 100 }, SmsJsonContext.Default.CancelWireRequest)
            .ShouldBe("""{"deleteId":100}""");
    }
}
