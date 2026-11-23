namespace Taqnyat.AspNetCore.LiveTests;

/// <summary>Always-on tests of the recording helpers (they need no network or token).</summary>
public class ResponseSanitizerTests
{
    [Fact]
    public void Redacts_secrets_and_masks_numbers()
    {
        var text = """{"apiKey":"abcd1234secret","numbers":["966500000000"],"accepted":"[966500000001,]","local":"0500000002"}""";

        var clean = ResponseSanitizer.Sanitize(text, ["abcd1234secret"], ["0500000002"]);

        clean.ShouldNotContain("abcd1234secret");
        clean.ShouldContain("<redacted>");
        clean.ShouldNotContain("966500000000");
        clean.ShouldNotContain("966500000001");
        clean.ShouldNotContain("0500000002");
        clean.ShouldContain("966*******00");
    }

    [Fact]
    public void Leaves_message_ids_and_other_numbers_alone()
    {
        var clean = ResponseSanitizer.Sanitize("""{"messageId":5452899970,"cost":0.026}""", ["secret!"], []);

        clean.ShouldBe("""{"messageId":5452899970,"cost":0.026}""");
    }

    [Fact]
    public void Ignores_empty_and_too_short_secrets()
    {
        ResponseSanitizer.Sanitize("a b c", [null, "", "ab"], [null, ""]).ShouldBe("a b c");
    }

    [Fact]
    public void Empty_input_gives_empty_output() => ResponseSanitizer.Sanitize(null, [], []).ShouldBeEmpty();

    [Fact]
    public void Live_tests_are_skipped_when_not_configured()
    {
        // Safety net: a plain `dotnet test` of the solution must never touch the real API.
        if (Environment.GetEnvironmentVariable("TAQNYAT_LIVE") is null)
        {
            LiveSettings.ReadOnlyEnabled.ShouldBeFalse();
            LiveSettings.SendEnabled.ShouldBeFalse();
            LiveSettings.ScheduleEnabled.ShouldBeFalse();
        }
    }
}
