using System.Text.Json.Serialization;

using Taqnyat.AspNetCore.Otp.Transport.Wire;

namespace Taqnyat.AspNetCore.Otp.Transport;

/// <summary>Source-generated JSON metadata for the OTP wire types.</summary>
[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(OtpWireRequest))]
[JsonSerializable(typeof(OtpWireRequest[]))]
internal sealed partial class OtpJsonContext : JsonSerializerContext;
