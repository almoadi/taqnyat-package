namespace Taqnyat.AspNetCore.Sms.Contracts;

/// <summary>Health of the Taqnyat platform as published by <c>/system/status</c>.</summary>
/// <param name="IsOperational"><see langword="false"/> when Taqnyat reports a problem or maintenance.</param>
/// <param name="Service">The affected service (<c>none</c> when everything is operational).</param>
/// <param name="Description">Taqnyat's description.</param>
public sealed record ServiceStatus(bool IsOperational, string? Service, string Description);
