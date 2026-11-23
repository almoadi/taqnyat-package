using Taqnyat.AspNetCore.TestKit.Server;

// A standalone, Kestrel-hosted fake of api.taqnyat.sa for demos and for exercising the sample/live tests offline.
//   dotnet run --project tests/Taqnyat.AspNetCore.FakeServer -- --urls http://localhost:5099
// Environment: FAKE_TAQNYAT_TOKEN (default "test-token"), FAKE_TAQNYAT_SENDERS (comma separated, default "Taqnyat").
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var state = new FakeTaqnyatState
{
    ExpectedToken = Environment.GetEnvironmentVariable("FAKE_TAQNYAT_TOKEN") ?? "test-token",
};

if (Environment.GetEnvironmentVariable("FAKE_TAQNYAT_SENDERS") is { Length: > 0 } senders)
{
    state.ActiveSenders.Clear();
    foreach (var sender in senders.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
    {
        state.ActiveSenders.Add(sender);
    }
}

FakeTaqnyatEndpoints.UseRequestCapture(app, state);
FakeTaqnyatEndpoints.Map(app, state);

Console.WriteLine($"Fake Taqnyat API: token '{state.ExpectedToken}', senders [{string.Join(", ", state.ActiveSenders)}], OTP code {state.OtpCode}");
app.Run();
