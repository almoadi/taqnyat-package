namespace Taqnyat.AspNetCore.Sms.Contracts;

/// <summary>What Taqnyat reports after accepting an SMS request.</summary>
/// <param name="MessageId">Taqnyat's id for the message batch.</param>
/// <param name="Cost">The cost charged for the request, when reported.</param>
/// <param name="Currency">The currency of <paramref name="Cost"/>.</param>
/// <param name="TotalCount">Number of recipients counted.</param>
/// <param name="MessageLength">Number of SMS segments per recipient.</param>
/// <param name="Accepted">Recipients Taqnyat accepted.</param>
/// <param name="Rejected">Recipients Taqnyat rejected.</param>
public sealed record SendSmsResult(
    long MessageId,
    decimal? Cost,
    string? Currency,
    int TotalCount,
    int MessageLength,
    IReadOnlyList<string> Accepted,
    IReadOnlyList<string> Rejected);
