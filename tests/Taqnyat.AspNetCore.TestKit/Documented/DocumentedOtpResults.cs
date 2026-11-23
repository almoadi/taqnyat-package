namespace Taqnyat.AspNetCore.TestKit.Documented;

/// <summary>The "Results values" table of https://dev.taqnyat.sa/en/doc/verify, transcribed independently of the library.</summary>
public static class DocumentedOtpResults
{
    public static IReadOnlyList<DocumentedError> All { get; } =
    [
        new(0, "Connection failed to Taqnyat server"),
        new(1, "invalid apiKey"),
        new(3, "Mobile number is not specified or incorrect."),
        new(4, "Your balance is not enough."),
        new(5, "Activation code sent successfully."),
        new(6, "Unknown error Please contact technical support, this case holds more than one error such as: Sender name is not authorized or Your balance is 0."),
        new(7, "The activation code has already been sent, you can re-send it in second, Get JSON result form more details"),
        new(8, "You have exceeded the allowed number of attempts, change requestId to verify mobile number."),
        new(10, "Activation process completed successfully."),
        new(11, "Activation code is incorrect."),
        new(12, "Attempts to enter activation code have been exhausted."),
        new(13, "This number is activated."),
        new(19, "Mobile number is already verified"),
    ];

    public static IReadOnlyList<int> Codes { get; } = [.. All.Select(e => e.Code)];
}
