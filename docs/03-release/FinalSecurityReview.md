# REPLAY final security review

**Date:** 2026-12-15 · **Commit reviewed:** `b201151` · **Scope:** `src/Replay.Api/Program.cs`, `render.yaml`, `Dockerfile`, `.github/workflows/build.yml`, git history, the live Render service.

**Reviewer:** an AI assistant (Claude Code), plus live probes recorded in [HostedVerification.md](HostedVerification.md). This is not an independent human security review or a penetration test.

**System context:** REPLAY is a restricted educational demo. It has one shared lab state and one shared demo passphrase, holds only synthetic data, and has no per-user isolation. It is **not** a production or multi-tenant platform.

## Findings

| # | Severity | Finding | Status |
| --- | --- | --- | --- |
| 1 | **High** | The CloudAMQP connection URL (including its password) and a Render API key were pasted into an AI chat transcript on 2026-12-15. Both still worked when this review was written. | **Open: manual action.** Reset the CloudAMQP password, update `Rabbit__Url` in Render, and revoke the Render API key. |
| 2 | Medium | Anyone with the shared passphrase has full control: they can reset the lab, toggle failure modes, and see or interfere with other runs. | Accepted for the demo and disclosed. Share the passphrase only with judges or trusted participants, and change `Replay__DemoPassword` after judging. |
| 3 | Low | The rate limiter partitions unauthenticated traffic by `RemoteIpAddress`. Forwarded headers are not processed, so behind Render's proxy anonymous clients probably share one bucket, and a flood of login attempts could deny logins for up to one minute. | **Fixed in `68cc13d`:** in Production the app reads `X-Forwarded-For`, trusting only the last hop. |
| 4 | Low | The CORS policy allows credentialed requests from `http://localhost:5173` in Production too. The hosted UI is same-origin and does not need it. | **Fixed in `68cc13d`:** CORS applies outside Production only. Verified live. |
| 5 | Low | Dead-letter replay publishes, then acknowledges, one message at a time. If the app crashes between those two steps, a message can be delivered twice (at-least-once delivery). | Accepted. This matches the lesson being taught and is bounded to 20 messages per action. |
| 6 | Low | Ledger rows grow until someone resets the lab. | Bounded by the rate limits (120 per session and 180 per instance per minute) and by Reset. Neon storage use is negligible at this scale. |
| 8 | Low | Cookie Data Protection keys are kept in memory only, so every restart or cold start signs all users out. | Accepted and documented. Users sign in again. |
| 7 | Info | OpenTelemetry console exporters write request metrics and traces to Render logs. Review found no secrets in them, and connection URLs are not logged. | Acceptable. |

## Controls verified

- **Secrets:** no credential in any tracked file or in git history (pattern scan of `git log --all -p`). `.env` and `.env.local` are git-ignored. `render.yaml` uses `sync: false` for all three secrets. CI generates throwaway passwords and masks them.
- **Authentication:** every `/api/*` route except `/api/session`, plus the `/events` SignalR hub, requires the cookie (live checks returned 401). The passphrase is compared as SHA-256 hashes with `CryptographicOperations.FixedTimeEquals`. Production refuses to start with a passphrase under 32 characters.
- **Cookies:** `HttpOnly; Secure; SameSite=Strict`, 8-hour sliding expiry.
- **CSRF:** SameSite=Strict, plus JSON-only bodies (a `text/plain` POST is rejected with 415).
- **Rate limiting:** chained limits of 180 requests per minute per instance and 120 per minute per session or IP, active in Production. The Compose-only override is never set on Render.
- **Input validation:** idempotency key 1–100 characters; amount clamped to 1–100,000 cents; publish count 1–20; search text truncated to 40 characters; load capped at 200 requests and concurrency 32; replay capped at 20.
- **SQL injection:** queries are LINQ and parameterized. The only raw SQL is constant DDL (create or drop the index).
- **Transport:** Production requires `amqps://` and Npgsql `VerifyFull`, and refuses to start otherwise. Both were verified live.
- **Concurrent idempotency:** a unique index on `IdempotencyKey` plus a `DbUpdateException` fallback, so concurrent duplicate requests can't create two protected effects.
- **Dependencies:** `npm audit` reports 0 vulnerabilities; `dotnet list package --vulnerable --include-transitive` reports none (2026-12-15).
- **Container:** the runtime image runs as the non-root `$APP_UID`.
- **Free-tier cost:** one free Render web service, no Render disks or databases, autoscaling off. The UI does not poll in the background, so idle tabs don't keep the service awake.

## Not covered

No independent human review, no dynamic scanning tool (for example OWASP ZAP), no dependency licence review, and no review of the Neon or CloudAMQP account settings.
