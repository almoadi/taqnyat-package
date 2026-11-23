using System.Net;
using System.Net.Sockets;

using Microsoft.Extensions.Options;

namespace Taqnyat.AspNetCore.Webhooks;

/// <summary>Decides whether a caller's IP address may use the webhook (allow-list of addresses and CIDR ranges).</summary>
internal sealed class CallerFilter(IOptionsMonitor<WebhookOptions> options)
{
    public bool IsAllowed(IPAddress? caller)
    {
        var entries = Split(options.CurrentValue.AllowedIpRanges);
        if (entries.Count == 0)
        {
            return true; // no restriction configured
        }

        if (caller is null)
        {
            return false;
        }

        if (caller.IsIPv4MappedToIPv6)
        {
            caller = caller.MapToIPv4();
        }

        return entries.Any(entry => TryParse(entry, out var network) && network.Contains(caller));
    }

    public static IReadOnlyList<string> Split(string? ranges) =>
        string.IsNullOrWhiteSpace(ranges)
            ? []
            : [.. ranges.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];

    public static bool TryParse(string entry, out IPNetwork network)
    {
        if (IPNetwork.TryParse(entry, out network))
        {
            return true;
        }

        // a bare address means exactly that host
        if (IPAddress.TryParse(entry, out var address))
        {
            network = new IPNetwork(address, address.AddressFamily == AddressFamily.InterNetwork ? 32 : 128);
            return true;
        }

        network = default;
        return false;
    }
}
