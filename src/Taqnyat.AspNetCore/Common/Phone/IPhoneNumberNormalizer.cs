using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Common.Phone;

/// <summary>Converts user-entered numbers into Taqnyat's format: international digits, no <c>00</c> and no <c>+</c>.</summary>
public interface IPhoneNumberNormalizer
{
    /// <summary>
    /// Normalises <paramref name="phoneNumber"/> (for example <c>+966 50 000 0000</c> or <c>0500000000</c> →
    /// <c>966500000000</c>). Ambiguous or malformed input is rejected instead of guessed.
    /// </summary>
    TaqnyatResult<string> Normalize(string? phoneNumber);
}
