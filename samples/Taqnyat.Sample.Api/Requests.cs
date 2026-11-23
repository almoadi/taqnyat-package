namespace Taqnyat.Sample.Api;

internal sealed record SendSmsBody(string[] Recipients, string Body, string? Sender);

internal sealed record SendTemplateBody(string[] Recipients, string TemplateName, string? Sender, string? CampaignName, Dictionary<string, string>? Variables);

internal sealed record ScheduleSmsBody(string[] Recipients, string Body, DateTimeOffset ScheduledAt, string? Sender, long? DeleteId);

internal sealed record SendOtpBody(string PhoneNumber, string? Language, string? RequestId);

internal sealed record VerifyOtpBody(string PhoneNumber, string RequestId, string Code);
