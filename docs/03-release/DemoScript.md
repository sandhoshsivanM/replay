# REPLAY demo script (3 minutes, hosted)

**App:** https://replay-sdxa.onrender.com · **Repo:** https://github.com/sandhoshsivanM/replay  
**Video status:** not recorded yet.

## Before recording

1. **Wake the service** about 2 minutes before you start. Open `https://replay-sdxa.onrender.com/health` and wait for `{"status":"ok"}`. After 15 idle minutes the free Render service sleeps, and the first request can take about a minute.
2. **Sign in before the recording starts,** so the access code never appears on screen. Then click **Reset lab** (↻).
3. Make sure nobody else is using the demo; all sessions share one lab state.
4. Close tabs showing `.env`, the Render dashboard or any credentials. Hide browser autofill and password pop-ups.
5. Record at 1080p (macOS: **Shift-Command-5 → Record Selected Portion**), and include the microphone if you are narrating.

## Timeline

| Time | Segment | What to show and say |
| --- | --- | --- |
| 00:00–00:20 | Problem and users | "Backend developers usually meet duplicate charges, poison messages, slow queries and overload for the first time in production. REPLAY lets you break these on purpose, safely, with synthetic data." Show the dashboard header. |
| 00:20–00:35 | Architecture | "One ASP.NET Core .NET 10 service serves the React UI and the API. It runs on Render Free and uses Neon PostgreSQL and a CloudAMQP LavinMQ broker over AMQPS. Results stream back through SignalR." |
| 00:35–01:05 | Duplicate transactions | Idempotency guard **off**: submit the same key twice and point at the 2 ledger effects. Guard **on**: repeat, and show that the second request is recognized with no new effect. Show the session comparison. |
| 01:05–01:35 | Consumer failure | Mark the consumer failing and publish. Show that it was redelivered once, then dead-lettered. Restore the consumer, click replay, and show the dead-letter count back at 0 and the message processed. "Replay is capped at 20 messages per action." |
| 01:35–02:00 | Database index | Run the `order-019` prefix query with the index off, then on. Point at the identical match counts and read the two timings aloud **as observed**. "At 20,000 rows on a hosted database, network latency can outweigh the index. That is part of the lesson: measure, don't assume." |
| 02:00–02:25 | Traffic overload | Same burst twice: without backpressure everything is accepted and the work queues up; with it, the excess is rejected immediately. "Rejected work is not completed work. This is a bounded in-process simulation, not an HTTP load test." |
| 02:25–02:45 | Lifecycle and verification | Show the GitHub Actions run with the green `hosted-smoke` job (run 49564503647) and the `codex-evidence/` folder. Describe only the tools you actually used for each stage. |
| 02:45–03:00 | Close | "REPLAY: break systems before production does." Show the repo URL and the live URL on screen. |

## Rules while recording

- Say only the numbers the screen shows. Do not quote speedup percentages.
- Never show the access code, `.env` files, the Render environment page or the CloudAMQP console.
- If you show an exported JSON file, check it first. It holds only synthetic run data.
