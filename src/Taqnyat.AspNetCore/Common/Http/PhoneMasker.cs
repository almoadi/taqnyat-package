namespace Taqnyat.AspNetCore.Common.Http;

/// <summary>Hides most digits of a phone number so it can be logged or placed in error details safely.</summary>
public static class PhoneMasker
{
    private const char MaskChar = '*';
    private const int VisiblePrefix = 3;
    private const int VisibleSuffix = 2;

    /// <summary>For example <c>966500000000</c> becomes <c>966*******00</c>.</summary>
    public static string Mask(string? phoneNumber)
    {
        if (string.IsNullOrEmpty(phoneNumber))
        {
            return string.Empty;
        }

        if (phoneNumber.Length <= VisiblePrefix + VisibleSuffix)
        {
            return new string(MaskChar, phoneNumber.Length);
        }

        return string.Concat(
            phoneNumber.AsSpan(0, VisiblePrefix),
            new string(MaskChar, phoneNumber.Length - VisiblePrefix - VisibleSuffix),
            phoneNumber.AsSpan(phoneNumber.Length - VisibleSuffix));
    }
}
