using Taqnyat.AspNetCore.Common.Results;

namespace Taqnyat.AspNetCore.Sms.Contracts;

/// <summary>Sends SMS messages immediately.</summary>
public interface ISmsSender
{
    /// <summary>Sends a plain-text SMS.</summary>
    Task<TaqnyatResult<SendSmsResult>> SendAsync(SendSmsRequest request, CancellationToken cancellationToken = default);

    /// <summary>Sends an SMS rendered from a Taqnyat template.</summary>
    Task<TaqnyatResult<SendSmsResult>> SendTemplateAsync(SendTemplateSmsRequest request, CancellationToken cancellationToken = default);
}
