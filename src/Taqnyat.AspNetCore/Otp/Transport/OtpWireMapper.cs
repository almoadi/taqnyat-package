using Taqnyat.AspNetCore.Otp.Configuration;
using Taqnyat.AspNetCore.Otp.Contracts;
using Taqnyat.AspNetCore.Otp.Transport.Wire;

namespace Taqnyat.AspNetCore.Otp.Transport;

/// <summary>Pure translation from prepared commands to the wire body.</summary>
internal static class OtpWireMapper
{
    public static OtpWireRequest ToWire(OtpSendCommand command, string token, OtpOptions options) => new()
    {
        ApiKey = token,
        Numbers = [command.PhoneNumber],
        Method = options.Method,
        Sender = command.Sender,
        Language = LanguageCode(command.Language),
        RequestId = command.RequestId,
        Note = command.Note,
        ReturnJson = options.ReturnJson ? 1 : null,
    };

    public static OtpWireRequest ToWire(OtpCheckCommand command, string token, OtpOptions options) => new()
    {
        ApiKey = token,
        Numbers = [command.PhoneNumber],
        Method = options.Method,
        Sender = command.Sender,
        Language = LanguageCode(command.Language),
        RequestId = command.RequestId,
        ReturnJson = options.ReturnJson ? 1 : null,
        ActiveKey = command.Code,
    };

    public static string LanguageCode(OtpLanguage language) => language switch
    {
        OtpLanguage.English => "en",
        _ => "ar",
    };
}
