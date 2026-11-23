namespace Taqnyat.AspNetCore.Sms.Contracts;

/// <summary>Taqnyat account status and remaining balance.</summary>
/// <param name="Balance">Remaining balance.</param>
/// <param name="Currency">Currency of <paramref name="Balance"/> (for example <c>SAR</c>).</param>
/// <param name="AccountStatus">The raw status text reported by Taqnyat (documented value: <c>active</c>).</param>
/// <param name="ExpiryDate">The account expiry date, when reported and parseable.</param>
public sealed record AccountBalance(decimal Balance, string Currency, string AccountStatus, DateOnly? ExpiryDate)
{
    /// <summary>Whether <see cref="AccountStatus"/> is <c>active</c>.</summary>
    public bool IsActive => string.Equals(AccountStatus, "active", StringComparison.OrdinalIgnoreCase);
}
