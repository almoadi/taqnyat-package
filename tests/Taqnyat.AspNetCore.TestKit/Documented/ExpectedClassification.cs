using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.TestKit.Documented;

/// <summary>
/// The specification of how each documented SMS error code must be classified. Lives in the test kit (not in the
/// library) so that tests compare the library against an independent statement of intent.
/// </summary>
public static class ExpectedSmsClassification
{
    private static readonly Dictionary<int, (TaqnyatErrorKind Kind, bool Transient)> Map = new()
    {
        [2] = (TaqnyatErrorKind.InsufficientBalance, false),
        [3] = (TaqnyatErrorKind.InsufficientBalance, false),
        [6] = (TaqnyatErrorKind.ServiceUnavailable, true),
        [13] = (TaqnyatErrorKind.InvalidSender, false),
        [14] = (TaqnyatErrorKind.InvalidSender, false),
        [15] = (TaqnyatErrorKind.InvalidRecipient, false),
        [16] = (TaqnyatErrorKind.Validation, false),
        [17] = (TaqnyatErrorKind.Validation, false),
        [18] = (TaqnyatErrorKind.AccountRestricted, false),
        [21] = (TaqnyatErrorKind.NoData, false),
        [22] = (TaqnyatErrorKind.Validation, false),
        [24] = (TaqnyatErrorKind.InvalidSender, false),
        [101] = (TaqnyatErrorKind.AccountRestricted, false),
        [102] = (TaqnyatErrorKind.AccountRestricted, false),
        [103] = (TaqnyatErrorKind.AccountRestricted, false),
        [104] = (TaqnyatErrorKind.AccountRestricted, false),
        [130] = (TaqnyatErrorKind.Template, true),
        [131] = (TaqnyatErrorKind.Template, false),
        [132] = (TaqnyatErrorKind.Template, false),
        [133] = (TaqnyatErrorKind.Template, false),
        [134] = (TaqnyatErrorKind.Template, false),
        [135] = (TaqnyatErrorKind.Template, false),
        [136] = (TaqnyatErrorKind.Template, false),
        [137] = (TaqnyatErrorKind.Template, false),
        [138] = (TaqnyatErrorKind.Template, false),
        [139] = (TaqnyatErrorKind.Template, false),
    };

    public static TaqnyatErrorKind Kind(int code) => Map[code].Kind;

    public static bool IsTransient(int code) => Map[code].Transient;

    public static IReadOnlyCollection<int> Codes => Map.Keys;
}
