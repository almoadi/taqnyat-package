namespace Taqnyat.AspNetCore.Sms.Contracts;

/// <summary>Where a sender name may deliver to.</summary>
public enum SenderDestination
{
    /// <summary>A destination value this client does not know; see <see cref="SenderInfo.DestinationName"/>.</summary>
    Other = 0,

    /// <summary>Saudi Arabia (<c>KSA</c>).</summary>
    Ksa,

    /// <summary>International destinations.</summary>
    International,
}

/// <summary>A sender name registered on the Taqnyat account.</summary>
/// <param name="Name">The sender name exactly as registered (case sensitive).</param>
/// <param name="Status">The raw status text (documented value: <c>active</c>).</param>
/// <param name="Destination">Parsed destination scope.</param>
/// <param name="DestinationName">The raw destination text reported by Taqnyat.</param>
public sealed record SenderInfo(string Name, string Status, SenderDestination Destination, string DestinationName)
{
    /// <summary>Whether <see cref="Status"/> is <c>active</c>.</summary>
    public bool IsActive => string.Equals(Status, "active", StringComparison.OrdinalIgnoreCase);
}
