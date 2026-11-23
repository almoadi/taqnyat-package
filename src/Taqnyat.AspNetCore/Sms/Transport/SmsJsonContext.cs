using System.Text.Json.Serialization;

using Taqnyat.AspNetCore.Sms.Transport.Wire;

namespace Taqnyat.AspNetCore.Sms.Transport;

/// <summary>Source-generated JSON metadata for the SMS wire types (no reflection at run time).</summary>
[JsonSourceGenerationOptions(
    PropertyNameCaseInsensitive = true,
    NumberHandling = JsonNumberHandling.AllowReadingFromString,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(SendMessageWireRequest))]
[JsonSerializable(typeof(TemplateMessageWireRequest))]
[JsonSerializable(typeof(CancelWireRequest))]
[JsonSerializable(typeof(SendMessageWireResponse))]
[JsonSerializable(typeof(BalanceWireResponse))]
[JsonSerializable(typeof(SendersWireResponse))]
[JsonSerializable(typeof(StatusWireResponse))]
[JsonSerializable(typeof(MessageWireResponse))]
[JsonSerializable(typeof(ErrorWireResponse))]
internal sealed partial class SmsJsonContext : JsonSerializerContext;
