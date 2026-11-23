using Taqnyat.AspNetCore.TestKit.Support;
using Taqnyat.AspNetCore.Webhooks;

namespace Taqnyat.AspNetCore.UnitTests.Webhooks;

public class DeliveryStatusParserTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static DeliveryStatusParser Create(Action<WebhookOptions>? configure = null)
    {
        var options = new WebhookOptions();
        configure?.Invoke(options);
        return new DeliveryStatusParser(new TestOptionsMonitor<WebhookOptions>(options), new FixedTimeProvider(Now));
    }

    [Fact]
    public void Parses_a_json_object_and_keeps_every_field()
    {
        var updates = Create().Parse("""{"messageId":5452899970,"status":"delivered","number":"966500000000","extra":{"a":1},"ok":true,"nothing":null}""", "application/json");

        var update = updates.Single();
        update.MessageId.ShouldBe("5452899970");
        update.Status.ShouldBe("delivered");
        update.Recipient.ShouldBe("966500000000");
        update.ReceivedAt.ShouldBe(Now);
        update.Fields["extra"].ShouldBe("""{"a":1}""");
        update.Fields["ok"].ShouldBe("true");
        update.Fields["nothing"].ShouldBeEmpty();
        update.RawBody.ShouldContain("5452899970");
    }

    [Fact]
    public void Json_is_recognised_without_a_content_type()
    {
        Create().Parse("""{"status":"sent"}""", contentType: null).Single().Status.ShouldBe("sent");
    }

    [Fact]
    public void A_json_array_yields_one_update_per_object()
    {
        var updates = Create().Parse("""[{"msgId":1,"state":"delivered"},{"msgId":2,"state":"failed"},"ignored",7]""", "application/json");

        updates.Select(u => (u.MessageId, u.Status)).ShouldBe([("1", "delivered"), ("2", "failed")]);
    }

    [Fact]
    public void Parses_form_encoded_bodies()
    {
        var update = Create().Parse("messageId=77&status=Delivered+OK&to=%2B966500000000", "application/x-www-form-urlencoded").Single();

        update.MessageId.ShouldBe("77");
        update.Status.ShouldBe("Delivered OK");
        update.Recipient.ShouldBe("+966500000000");
    }

    [Theory]
    [InlineData("MESSAGEID")]
    [InlineData("messageid")]
    [InlineData("messageId")]
    public void Field_names_are_case_insensitive(string name) =>
        Create().Parse($$"""{"{{name}}":"9"}""", "application/json").Single().MessageId.ShouldBe("9");

    [Fact]
    public void Field_names_come_from_settings()
    {
        var parser = Create(o =>
        {
            o.MessageIdProperties = "ref";
            o.StatusProperties = "dlr";
            o.RecipientProperties = "dest";
        });

        var update = parser.Parse("""{"ref":"A1","dlr":"DELIVRD","dest":"966500000000","messageId":"ignored"}""", "application/json").Single();

        update.MessageId.ShouldBe("A1");
        update.Status.ShouldBe("DELIVRD");
        update.Recipient.ShouldBe("966500000000");
    }

    [Theory]
    [InlineData("")]
    [InlineData("just some text")]
    [InlineData("{ not json")]
    [InlineData("42")]
    public void Unrecognised_bodies_still_produce_one_update_with_the_raw_text(string body)
    {
        var update = Create().Parse(body, "text/plain").Single();

        update.RawBody.ShouldBe(body);
        update.MessageId.ShouldBeNull();
        update.Status.ShouldBeNull();
        update.Fields.ShouldBeEmpty();
    }
}
