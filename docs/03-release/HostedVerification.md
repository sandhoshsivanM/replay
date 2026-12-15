# REPLAY hosted verification

**Verified on:** 2026-12-15  
**Live URL:** https://replay-sdxa.onrender.com  
**Commit under test:** `b201151` (main)  
**Verification run:** [GitHub Actions run 49564503647](https://github.com/sandhoshsivanM/replay/actions/runs/49564503647). It was started manually with `hosted_smoke=true`, and every job passed: backend, frontend, container, integration and hosted-smoke.

## Hosted infrastructure

| Component | Provider | What was checked | Evidence |
| --- | --- | --- | --- |
| Web and API | Render web service `replay` (`srv-dcgkrcbl550s73fegvug`) | `plan: free`, region singapore, Docker runtime, 1 instance, no disk, health check `/health`, auto-deploy from `main` | Render API service record |
| Database | Neon PostgreSQL (pooled endpoint, ap-southeast-1) | TLS `sslmode=require`, which the app upgrades to Npgsql `VerifyFull` (certificate and hostname checked); schema created; 20,000 seeded rows | API responses report `seededRecords: 20000` |
| Message broker | CloudAMQP, **LavinMQ 2.11.2** (not RabbitMQ) | AMQPS on port 5671 with TLS 1.3 and a valid Let's Encrypt certificate for `*.lmq.cloudamqp.com`; the provider-assigned virtual host; app queues `replay.events` and `replay.dead` declared | Broker management API, `openssl s_client` |

The workspace has three Render services (`replay`, `wealthcare`, `airlinefuel-api`). All three are on the free plan, and the workspace has no Render Postgres databases and no disks. Free instance hours are shared across the workspace.

The Render service was created through the Render REST API with the same settings `render.yaml` declares, not by syncing the Blueprint. The three secrets (`DATABASE_URL`, `Rabbit__Url`, `Replay__DemoPassword`) are set only as Render environment variables.

**Not verified here (no account access):** the plan labels in the Neon console (Free) and the CloudAMQP console (free LavinMQ plan). Check both in the browser; see [FreeCloudDeployment.md](FreeCloudDeployment.md).

## Automated hosted tests (run 49564503647, hosted-smoke job)

| Suite | Result |
| --- | --- |
| xUnit `ScenarioIntegrationTests`: all four scenarios plus the unauthorized-access check, against the live URL | Passed 1/1 |
| Playwright Chromium: duplicate charge | Passed (6s) |
| Playwright Chromium: consumer failure, dead-letter and replay | Passed (4.8s) |
| Playwright Chromium: database index comparison | Passed (4.3s) |
| Playwright Chromium: backpressure | Passed (5.3s) |

The same run also passed the Compose-backed integration job (real PostgreSQL 17 and RabbitMQ 4 on the GitHub runner): xUnit 1/1 and Playwright 4/4.

## Manual API probe against the live service (2026-12-15, after the CI run)

These are single observations against the shared free-tier stack. They are not benchmarks.

**Access control**
- `GET /api/status` without a session: **401**. `POST /events/negotiate` (SignalR) without a session: **401**.
- Login with the wrong password: **401**. Login with the right password: **200**.
- Session cookie: `secure; samesite=strict; httponly`.
- A `text/plain` cross-site-style POST to `/api/session`: **415**. The API accepts JSON bodies only.
- After `DELETE /api/session` (sign-out), `GET /api/status`: **401**.

**Scenario 1: duplicate transactions**
- Unprotected, same key twice: 2 ledger effects.
- Protected, a new key twice: the second request returned `duplicateRequest: true` and created no new effect. The final ledger had 3 rows and 3,750 cents.

**Scenario 2: consumer failure**
- Published 3 messages with the consumer failing: each was redelivered once, then dead-lettered (`messagesRedelivered: 3`, `deadLettersReady: 3`).
- Replay while still failing: **409**, as designed.
- After recovery, replay returned `replayed: 3`. All 3 messages were then processed and acknowledged; both queues ended at 0 and `messagesReplayed` was 3.

**Scenario 3: query bottleneck**
- Search `order-019` over 20,000 rows. Each condition matched 100 rows (the query caps results at 100).
- Without the index: 54.35, 5.89, 6.03 ms. With the index: 55.78, 55.68, 5.08 ms.
- These samples show **no consistent difference**. At this table size, network round-trip and Neon latency dominate, and the planner chooses the plan. No speedup is claimed.

**Scenario 4: traffic overload**
- Bounded synthetic workload of 50 requests at concurrency 4, each simulated as 40 ms of work.
- Backpressure off: 50 accepted, 0 rejected, about 564 ms.
- Backpressure on: 4 accepted, 46 rejected, about 40 ms.
- This simulates in-process admission control. It is not an HTTP load benchmark.

**Reset:** `POST /api/reset` returned `seededRecords: 20000`. The lab was reset again at the end of the probe.

## Not verified

- **Cold-start recovery after Render's idle spin-down.** The service was warm during every check. The first `/health` before the CI run took 2.3 s. Measure a real cold start after at least 15 minutes idle.
- **Neon scale-to-zero cold start.** Not measured.
- **Automatic broker reconnection on the hosted broker.** The client sets `AutomaticRecoveryEnabled` and `TopologyRecoveryEnabled`, and the Compose CI covers recovery, but no hosted broker restart was forced.
- **Browser checks outside the Playwright suite:** browser console errors, mobile layout, JSON export file contents, screenshots. No browser tooling was available on this machine without a large download.
- **LavinMQ compatibility** is shown for the operations above (durable queues, dead-letter arguments, nack/requeue, `BasicGet` replay, publisher persistence) but not for every AMQP feature.
