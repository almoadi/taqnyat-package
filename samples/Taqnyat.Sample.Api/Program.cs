using System.Text.Json.Serialization;

using Taqnyat.AspNetCore.DependencyInjection;
using Taqnyat.AspNetCore.Otp.Contracts;
using Taqnyat.AspNetCore.Sms.Contracts;
using Taqnyat.Sample.Api;

var builder = WebApplication.CreateBuilder(args);

// Everything comes from the "Taqnyat" section of appsettings.json / environment variables / user secrets
// (e.g. `dotnet user-secrets set Taqnyat:ApiToken <token>` or the env var Taqnyat__ApiToken).
builder.Services
    .AddTaqnyat(builder.Configuration)
    .AddSms()
    .AddOtp()
    .AddWebhooks<LoggingDeliveryStatusHandler>();

builder.Services.AddHealthChecks().AddTaqnyatCheck();

// Show enums such as SenderDestination by name ("KSA"/"International") instead of by number.
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.MapHealthChecks("/health");
app.MapTaqnyatWebhook(); // POST /taqnyat/callback - answers 404 until Taqnyat:Webhook:Enabled is true

var sms = app.MapGroup("/sms");

sms.MapPost("/", async (SendSmsBody body, ISmsSender sender, CancellationToken ct) =>
    (await sender.SendAsync(new SendSmsRequest { Recipients = body.Recipients, Body = body.Body, Sender = body.Sender }, ct)).ToHttpResult(StatusCodes.Status201Created));

sms.MapPost("/template", async (SendTemplateBody body, ISmsSender sender, CancellationToken ct) =>
    (await sender.SendTemplateAsync(
        new SendTemplateSmsRequest
        {
            Recipients = body.Recipients,
            TemplateName = body.TemplateName,
            Sender = body.Sender,
            CampaignName = body.CampaignName,
            Variables = body.Variables,
        },
        ct)).ToHttpResult(StatusCodes.Status201Created));

sms.MapPost("/schedule", async (ScheduleSmsBody body, ISmsScheduler scheduler, CancellationToken ct) =>
    (await scheduler.ScheduleAsync(
        new ScheduleSmsRequest
        {
            Recipients = body.Recipients,
            Body = body.Body,
            ScheduledAt = body.ScheduledAt,
            Sender = body.Sender,
            DeleteId = body.DeleteId,
        },
        ct)).ToHttpResult(StatusCodes.Status201Created));

sms.MapDelete("/schedule/{deleteId:long}", async (long deleteId, ISmsScheduler scheduler, CancellationToken ct) =>
    (await scheduler.CancelAsync(new CancelScheduledSmsRequest(deleteId), ct)).ToHttpResult());

sms.MapGet("/senders", async (ISenderNameProvider senders, CancellationToken ct) => (await senders.GetSendersAsync(ct)).ToHttpResult());
sms.MapGet("/balance", async (IAccountBalanceProvider balance, CancellationToken ct) => (await balance.GetBalanceAsync(ct)).ToHttpResult());
sms.MapGet("/status", async (IServiceStatusProvider status, CancellationToken ct) => (await status.GetStatusAsync(ct)).ToHttpResult());

var otp = app.MapGroup("/otp");

otp.MapPost("/send", async (SendOtpBody body, IOtpSender sender, CancellationToken ct) =>
{
    OtpLanguage? language = Enum.TryParse<OtpLanguage>(body.Language, ignoreCase: true, out var parsed) ? parsed : null;
    return (await sender.SendAsync(new SendOtpRequest { PhoneNumber = body.PhoneNumber, Language = language, RequestId = body.RequestId }, ct)).ToHttpResult();
});

otp.MapPost("/verify", async (VerifyOtpBody body, IOtpVerifier verifier, CancellationToken ct) =>
    (await verifier.VerifyAsync(new VerifyOtpRequest { PhoneNumber = body.PhoneNumber, RequestId = body.RequestId, Code = body.Code }, ct)).ToHttpResult());

app.Run();
