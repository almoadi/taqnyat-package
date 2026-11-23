namespace Taqnyat.AspNetCore.TestKit.Server;

/// <summary>Mutable state of the fake server: scripted responses, captured requests and the "database".</summary>
public sealed class FakeTaqnyatState
{
    private readonly object _gate = new();
    private readonly Dictionary<FakeRoute, Queue<FakeResponse>> _queued = [];
    private readonly Dictionary<FakeRoute, FakeResponse> _sticky = [];
    private readonly List<CapturedRequest> _requests = [];
    private long _nextMessageId = 5_452_899_970;

    /// <summary>The bearer token / <c>apiKey</c> the fake accepts.</summary>
    public string ExpectedToken { get; set; } = "test-token";

    /// <summary>Sender names the fake considers active.</summary>
    public HashSet<string> ActiveSenders { get; } = new(StringComparer.Ordinal) { "Taqnyat" };

    /// <summary>Template names the fake knows.</summary>
    public HashSet<string> Templates { get; } = new(StringComparer.Ordinal) { "Welcome", "Otp-Code" };

    /// <summary>Reported by <c>/account/balance</c>; an OTP send fails with code 4 when it is not positive.</summary>
    public decimal Balance { get; set; } = 2044m;

    /// <summary>The code every OTP session expects.</summary>
    public string OtpCode { get; set; } = "1234";

    /// <summary>Wrong guesses allowed per OTP session before it reports "attempts exhausted".</summary>
    public int OtpMaxAttempts { get; set; } = 3;

    /// <summary>Ids of scheduled messages that can still be cancelled.</summary>
    public HashSet<long> ScheduledIds { get; } = [];

    /// <summary>OTP sessions by request id.</summary>
    public Dictionary<string, OtpSession> OtpSessions { get; } = new(StringComparer.Ordinal);

    public IReadOnlyList<CapturedRequest> Requests
    {
        get
        {
            lock (_gate)
            {
                return [.. _requests];
            }
        }
    }

    /// <summary>Answers the next request to <paramref name="route"/> with <paramref name="response"/> (once).</summary>
    public void Enqueue(FakeRoute route, FakeResponse response)
    {
        lock (_gate)
        {
            if (!_queued.TryGetValue(route, out var queue))
            {
                _queued[route] = queue = new Queue<FakeResponse>();
            }

            queue.Enqueue(response);
        }
    }

    /// <summary>Answers every request to <paramref name="route"/> with <paramref name="response"/> until reset.</summary>
    public void Always(FakeRoute route, FakeResponse response)
    {
        lock (_gate)
        {
            _sticky[route] = response;
        }
    }

    internal FakeResponse? TakeOverride(FakeRoute route)
    {
        lock (_gate)
        {
            if (_queued.TryGetValue(route, out var queue) && queue.Count > 0)
            {
                return queue.Dequeue();
            }

            return _sticky.GetValueOrDefault(route);
        }
    }

    internal void Capture(CapturedRequest request)
    {
        lock (_gate)
        {
            _requests.Add(request);
        }
    }

    internal long NextMessageId() => Interlocked.Increment(ref _nextMessageId);

    /// <summary>Clears scripted responses and captured requests (keeps configuration).</summary>
    public void ClearScripts()
    {
        lock (_gate)
        {
            _queued.Clear();
            _sticky.Clear();
            _requests.Clear();
        }
    }
}

/// <summary>An in-flight OTP verification on the fake server.</summary>
public sealed class OtpSession
{
    public required string Number { get; init; }

    public required string Code { get; init; }

    public int FailedAttempts { get; set; }

    public bool Verified { get; set; }
}
