# Live tests (real Taqnyat API)

These tests call `https://api.taqnyat.sa` for real. They are **skipped** unless you opt in, so a plain
`dotnet test` never touches the network or spends money.

| Tier | Environment variables | What it does | Cost |
|---|---|---|---|
| 1. Read-only | `TAQNYAT_LIVE=1`, `TAQNYAT_TOKEN` | status, balance, senders; invalid token → 401; unknown sender / delete id / OTP key are rejected | free |
| 2. Schedule | + `TAQNYAT_LIVE_SCHEDULE=1`, `TAQNYAT_SENDER`, `TAQNYAT_TEST_RECIPIENT` | schedules an SMS 3 days ahead, then cancels it (the docs' own zero-cost trick); reports which cancel form the API accepts | refunded on cancel |
| 3. Send | + `TAQNYAT_LIVE_SEND=1` | sends a real SMS and a real OTP to your number | **real money** |

```bash
# tier 1
TAQNYAT_LIVE=1 TAQNYAT_TOKEN=xxxx dotnet test tests/Taqnyat.AspNetCore.LiveTests

# tiers 1 + 2
TAQNYAT_LIVE=1 TAQNYAT_TOKEN=xxxx TAQNYAT_LIVE_SCHEDULE=1 TAQNYAT_SENDER=MySender TAQNYAT_TEST_RECIPIENT=05xxxxxxxx \
  dotnet test tests/Taqnyat.AspNetCore.LiveTests --logger "console;verbosity=detailed"
```

Optional: `TAQNYAT_BASE_URL` (another environment), `TAQNYAT_RECORD_DIR` (where recordings go). Any setting can also be
supplied the usual way, e.g. `Taqnyat__Sms__Endpoints__Send=...`.

## Record & replay

Every exchange is written (token and phone numbers sanitised) to `live-recordings/live-*.jsonl` next to the test
binaries. Use them to settle the documentation ambiguities listed in `docs/doc-quirks.md` (OTP JSON shape, OTP body
shape, cancel form, callback payload) and copy the real bodies into `tests/Taqnyat.AspNetCore.TestKit/Fixtures/`.

> The OTP API takes the token **in the request body**, so it cannot be injected by a credential proxy: run the OTP
> tests on a machine where you can pass `TAQNYAT_TOKEN`.
