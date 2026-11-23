using Microsoft.Extensions.Options;

using Taqnyat.AspNetCore.Otp.Configuration;

namespace Taqnyat.AspNetCore.Otp.Services;

/// <summary>Default <see cref="IOtpRequestIdGenerator"/>: a GUID in the configured format.</summary>
internal sealed class GuidOtpRequestIdGenerator(IOptionsMonitor<OtpOptions> options) : IOtpRequestIdGenerator
{
    public string NextId() => Guid.NewGuid().ToString(options.CurrentValue.RequestIdFormat);
}
