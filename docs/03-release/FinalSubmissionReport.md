# REPLAY final submission report

**Date:** 2026-12-15 · **Status:** Partially ready (see [Blockers](#blockers))

| | |
| --- | --- |
| Repository | https://github.com/sandhoshsivanM/replay |
| Live app | https://replay-sdxa.onrender.com (restricted access code) |
| Verified commit | `68cc13d` (after the independent review; first verified at `b201151`) |
| Hosted verification | [Run 49564503647](https://github.com/sandhoshsivanM/replay/actions/runs/49564503647) (`b201151`) and regression [run 49572510680](https://github.com/sandhoshsivanM/replay/actions/runs/49572510680) (`68cc13d`): all jobs green |
| Evidence pack | [`codex-evidence/`](../../codex-evidence/README.md) |
| Demo video | Not recorded yet |
| Monthly hosting cost | ₹0 expected on the free plans. Render shows plan `free`; the Neon and CloudAMQP plan labels still need checking in the browser |

## Draft answers for the submission form

The form needs a Google sign-in and could not be read automatically, so these answers follow the brief's field list. Match them to the actual form fields when you open it.

**Project name:** REPLAY

**Tagline:** Break systems before production does.

**Problem statement:** Backend developers usually learn failure handling from production incidents, scattered docs or toy examples that hide the operational signals. They know patterns by name (idempotency, retries, indexing, backpressure) but rarely get to watch the failure happen, apply a fix and measure the difference.

**Proposed solution:** REPLAY is a failure-simulation lab running on real infrastructure: PostgreSQL and an AMQP broker. A learner triggers a bounded failure on synthetic data, inspects the result, turns on a mitigation, reruns the same workload and compares the before and after results in the browser. Results can be exported as JSON.

**Target audience:** Mainly backend developers building operational confidence. Also educators and mentors, and junior SRE or platform engineers.

**Originality:** Production chaos tools inject faults into real systems, and tutorials explain patterns in prose. REPLAY sits between them: a safe, resettable lab where each lesson pairs a real failure mode with its mitigation and a measured comparison under identical inputs.

**Technical architecture:** One ASP.NET Core (.NET 10) service serves the compiled React and TypeScript UI and the minimal API from the same origin. EF Core with Npgsql talks to Neon PostgreSQL over TLS verify-full. RabbitMQ.Client talks to a CloudAMQP LavinMQ broker over AMQPS, using durable queues and a dead-letter queue. SignalR pushes broker events to the UI. OpenTelemetry exports traces and metrics. The app is deployed as a Docker image on Render Free. GitHub Actions builds, audits and tests it against Compose services, and on demand against the live deployment.

**Technology stack:** C#, .NET 10, ASP.NET Core minimal APIs, EF Core, Npgsql, RabbitMQ.Client, SignalR, OpenTelemetry, React, TypeScript, Vite, PostgreSQL (Neon), LavinMQ (CloudAMQP), Docker, Docker Compose, Render, GitHub Actions, xUnit, Playwright.

**Key features:**
1. **Duplicate transactions:** shows the ledger effects with and without an idempotency-key guard. The guard is backed by a unique index, so it is safe under concurrent requests.
2. **Consumer failure:** one redelivery, then dead-lettering, then bounded replay (up to 20 messages) after recovery.
3. **Query bottleneck:** a prefix query over 20,000 rows with and without a `text_pattern_ops` index.
4. **Traffic overload:** a bounded burst (at most 200 requests) with queued versus rejected admission.

Every scenario uses the same workload for baseline and mitigation and adds to a session comparison with JSON export. The lab also has a one-click reset, a restricted login and rate limits.

**Engineering challenges:**
- Keeping real infrastructure on free plans.
- Enforcing verified TLS for both the database and the broker.
- Bounding every workload so the shared demo stays safe.
- Making the duplicate-charge guard correct under concurrency.
- Making the dead-letter flow terminate instead of looping.
- A deployment bug found during hosted verification: EF Core `EnsureCreated` skips table creation when the database already has other tables, as Neon's did. Fixed in `b201151` by creating the model's tables explicitly.

**Codex usage:** Fill this in from the evidence records 001–006 and from your own Codex sessions only. Records 007 and 008 cover work done with Claude Code, not Codex, and must not be counted as Codex usage.

**Lifecycle coverage:** See the evidence index. The official page names only "Understand" and "Automate" of the eight stages, so the mapping of the six middle stages is unverified until it is checked against the workshop material.

**Model and reasoning discipline:** Use only what the evidence records state. Records 001–006 identify the model as "Codex based on GPT-6" and record reasoning effort as not exposed. Do not add values that weren't recorded.

**Testing and verification:**
- Every push runs: a .NET build with warnings treated as errors, npm audit (0 vulnerabilities), the frontend build, Compose validation and the Docker image build.
- xUnit integration tests and four Playwright Chromium flows run against real PostgreSQL 17 and RabbitMQ 4 in Compose.
- On demand, the same suites run against the live deployment.
- All passed at `b201151` (run 49564503647).

**Known limitations:**
- **Shared demo:** one shared passphrase and one shared lab state, with no per-user isolation. It is not for production use.
- **Free tier:** the service sleeps after 15 idle minutes, so the first request can take about a minute.
- **Broker:** LavinMQ, not RabbitMQ.
- **Measurements:** hosted query timings are noisy and showed no consistent index speedup at this data size, and the overload scenario is an in-process simulation.
- **Not done yet:** no learner study and no independent human security review.

## Results summary

| Check | Result |
| --- | --- |
| CI on push (`b201151`) | Passed, [run 49562136893](https://github.com/sandhoshsivanM/replay/actions/runs/49562136893) |
| Compose-backed xUnit and Playwright | Passed 1/1 and 4/4 (run 49564503647, integration job) |
| Hosted xUnit and Playwright | Passed 1/1 and 4/4 (run 49564503647, hosted-smoke job) |
| Scenario 1 (hosted) | Unprotected: 2 effects; protected: the duplicate was recognized and added no effect |
| Scenario 2 (hosted) | 3 messages redelivered then dead-lettered; replay blocked while failing (409); 3 replayed and acknowledged; queues back to 0 |
| Scenario 3 (hosted) | Matching counts in both modes (100); timings 5–56 ms, no consistent difference |
| Scenario 4 (hosted) | Off: 50 of 50 accepted, about 564 ms. On: 4 accepted and 46 rejected, about 40 ms |
| Unauthorized access, sign-out | 401 without a session; 401 after sign-out |
| Security findings | 1 High (exposed credentials, owner to rotate), 1 Medium (accepted), 5 Low (2 fixed in `68cc13d`, 3 accepted), 1 Info. See [FinalSecurityReview.md](FinalSecurityReview.md) |

## Independent review (2026-12-15, Claude Code, recorded in [009](../../codex-evidence/009-independent-review.md))

- Fixed 4 Low findings and 1 nit in `68cc13d`:
  - the index state is accurate after a restart;
  - localhost CORS is off in Production;
  - rate limits use the real client IP behind Render;
  - accessibility fixes (`aria-pressed` on toggles, labelled inputs, a live event log);
  - the footer version.
- Accepted 1 new Low: restarts sign users out.
- **Cold start measured:** 23.5 s for the first request after 17 idle minutes, then 0.14 s.
- **Restart recovery verified:** the database and broker reconnect, and the index state is correct.
- Screenshots, browser console checks and a visual mobile or accessibility check were **not** done; no browser tooling was available without a large download.

## Blockers

1. **High:** the CloudAMQP password and a Render API key were exposed in chat and still work. The owner must rotate both.
2. The Neon and CloudAMQP free-plan labels are not yet confirmed in their consoles.
3. The eight lifecycle labels are not confirmed against the official workshop material.
4. The demo video is not recorded, and no screenshots exist.
5. The form fields haven't been reviewed and the form isn't submitted; this needs a signed-in browser and owner approval.
6. No independent Codex review has been done (Codex quota used up); 009 was done with Claude Code.
