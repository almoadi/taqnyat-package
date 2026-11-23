using System.Net;

using Taqnyat.AspNetCore.TestKit.Support;
using Taqnyat.AspNetCore.Webhooks;

namespace Taqnyat.AspNetCore.UnitTests.Webhooks;

public class CallerFilterTests
{
    private static CallerFilter Create(string ranges) =>
        new(new TestOptionsMonitor<WebhookOptions>(new WebhookOptions { AllowedIpRanges = ranges }));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void No_restriction_allows_everyone_including_unknown_callers(string ranges)
    {
        var filter = Create(ranges);

        filter.IsAllowed(IPAddress.Parse("203.0.113.9")).ShouldBeTrue();
        filter.IsAllowed(null).ShouldBeTrue();
    }

    [Theory]
    [InlineData("203.0.113.0/24", "203.0.113.200", true)]
    [InlineData("203.0.113.0/24", "203.0.114.1", false)]
    [InlineData("198.51.100.7", "198.51.100.7", true)]
    [InlineData("198.51.100.7", "198.51.100.8", false)]
    [InlineData("10.0.0.0/8, 192.168.1.5", "192.168.1.5", true)]
    [InlineData("10.0.0.0/8;192.168.1.5", "10.250.1.1", true)]
    [InlineData("2001:db8::/32", "2001:db8:1::1", true)]
    [InlineData("2001:db8::/32", "2001:dc8::1", false)]
    [InlineData("2001:db8::1", "2001:db8::1", true)]
    public void Matches_addresses_and_ranges(string ranges, string caller, bool allowed) =>
        Create(ranges).IsAllowed(IPAddress.Parse(caller)).ShouldBe(allowed);

    [Fact]
    public void Ipv4_callers_arriving_as_mapped_ipv6_are_recognised() =>
        Create("203.0.113.0/24").IsAllowed(IPAddress.Parse("::ffff:203.0.113.5")).ShouldBeTrue();

    [Fact]
    public void An_unknown_caller_is_denied_when_a_restriction_exists() =>
        Create("203.0.113.0/24").IsAllowed(null).ShouldBeFalse();

    [Theory]
    [InlineData("203.0.113.0/24", true)]
    [InlineData("203.0.113.7", true)]
    [InlineData("::1", true)]
    [InlineData("2001:db8::/32", true)]
    [InlineData("203.0.113.0/33", false)]
    [InlineData("not-an-ip", false)]
    [InlineData("300.1.1.1", false)]
    public void Parses_valid_entries_only(string entry, bool valid) =>
        CallerFilter.TryParse(entry, out _).ShouldBe(valid);

    [Fact]
    public void Splits_on_commas_and_semicolons_and_trims() =>
        CallerFilter.Split(" a , b;c ,, ").ShouldBe(["a", "b", "c"]);
}
