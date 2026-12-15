# Evidence 009 — Independent review of v1.0.0

> **Tool disclosure:** this review was done on 2026-12-15 with **Claude Code (Anthropic), model Claude Opus 5.5**, not OpenAI Codex. Reasoning effort was not exposed. The owner's Codex quota was used up, so an independent Codex review is **still to do**. **Do not count this record as Codex capability use.**

**Task:** Independently review REPLAY v1.0.0: architecture, security, the four scenarios, accessibility, cold start and broker compatibility. Fix genuine defects, rerun the hosted regression tests, and assess the project against the judging criteria.

**Work from earlier sessions:** records 001–006 (Codex) and 007–008 (Claude Code) are unchanged. This record covers only the work below.

## Review findings and outcomes

| # | Area | Finding | Severity | Outcome |
| --- | --- | --- | --- | --- |
| R1 | Database scenario | The pattern index persists in PostgreSQL, but `LabState.DatabaseIndexEnabled` is in-process and restarts as `false`. After a Render restart or spin-down, `/api/status` and `/api/database/run` reported `indexEnabled: false` while the index existed. The dashboard wasn't affected, because it sets the mode before every run. | Low | **Fixed** in `68cc13d`: startup reads `to_regclass(...)`. Verified live: created the index, restarted the service through the Render API, and `/api/status` then reported `databaseIndexEnabled: true` |
| R2 | CORS | The localhost dev origin was allowed with credentials in Production. | Low | **Fixed** in `68cc13d`: CORS applies outside Production only. Verified live: a preflight from `http://localhost:5173` gets no `Access-Control-*` headers |
| R3 | Rate limiting | Anonymous clients behind Render's proxy shared one limit bucket. | Low | **Fixed** in `68cc13d`: in Production only, the app reads `X-Forwarded-For`, trusting just the last hop that Render's proxy adds |
| R4 | Accessibility | The toggles had no `aria-pressed`, two inputs weren't linked to their labels, the icon buttons had only a `title`, the event log wasn't announced, and the current scenario wasn't marked. | Low | **Fixed** in `68cc13d`. The existing Playwright selectors were kept, and all flows passed |
| R5 | Sessions | Data Protection keys are kept in memory only, so every restart or cold start signs out all users (seen live after the restart). | Low | **Accepted and documented.** Users just sign in again. Persisting keys would add storage for no educational benefit |
| R6 | Footer | It said `v0.1` in release v1.0.0. | Nit | Fixed in `68cc13d` |

**Reviewed with no defect found:**
- **Idempotency:** a unique index plus a `DbUpdateException` fallback make concurrent duplicates safe.
- **Redelivery:** prefetch 1, one requeue, then dead-lettering through queue arguments, so it can't loop forever.
- **Replay:** blocked while the consumer is failing (409), capped at 20, and acknowledged only after republishing. Delivery is at-least-once, as documented.
- **Backpressure:** queued work versus `WaitAsync(0)` rejection, with input bounds.
- **Login:** constant-time password check.
- **Transport and SQL:** TLS enforcement, parameterized LINQ.
- **Dependency audits:** clean on 2026-12-15.

## Verification performed

- **GitHub Actions on push of `68cc13d`:** [run 49567928947](https://github.com/sandhoshsivanM/replay/actions/runs/49567928947) passed: build with warnings as errors, npm audit, Docker image, and Compose-backed xUnit 1/1 and Playwright 4/4.
- **Hosted regression:** [run 49572510680](https://github.com/sandhoshsivanM/replay/actions/runs/49572510680) at `68cc13d` passed every job. Hosted xUnit 1/1 (12 s); hosted Playwright 4/4 (22.3 s); Compose integration passed too.
- **Render cold start:** after 17 minutes with no traffic, the first `/health` took **23.5 s** (HTTP 200) and the next 0.14 s. The hosted regression then ran on the newly woken process, so its broker and database connections were re-established at startup. Render's event API doesn't record sleep and wake, so the spin-down is inferred from that latency.
- **LavinMQ 2.11.2 compatibility:** in the 2026-12-15 runs, all of these worked: durable queues with `x-dead-letter-*` arguments, `BasicQos(1)`, nack with and without requeue, the `Redelivered` flag, `BasicGet`-based replay, persistent publishing, passive declare for counts, and reconnecting after a process restart. Not exercised: a forced broker-side connection drop.
- **Responsive layout:** reviewed in the CSS (breakpoints at 900 px and 600 px; below 600 px the side rail turns into a scrollable top bar and Reset stays in the header). It was **not** checked visually.

## Not done (and not claimed)

- **Screenshots, console-error capture and visual mobile or accessibility checks:** this machine has no browser automation, and installing Chromium (about 150 MB) was ruled out by the owner's storage limit. No screenshots exist.
- **An automated accessibility scan** (for example axe) was not run. Colour contrast was not measured.
- **No independent Codex review.**

## Assessment against the official judging criteria

Weights are from the challenge page. These notes are an assessment, not a score.

| Criterion (weight) | Strengths | Gaps |
| --- | --- | --- |
| Lifecycle coverage and depth (30) | Records exist for every stage; working CI/CD; hosted verification | The six middle stage labels aren't confirmed against the official list; the last stage here is "Reflect" but the official one is "Automate"; records 007–009 aren't Codex |
| Codex capability use and fit (25) | 001–006 show Codex used for planning, build, CI and deployment prep | The later deployment, verification and review were done with another tool, and the evidence says so |
| Model and reasoning-effort discipline (20) | The records honestly state the model and that effort wasn't exposed | No recorded model or effort choices per stage |
| Working result and engineering craft (15) | Live app, real Postgres and AMQP, all tests green against the live site, bounded workloads, TLS enforced | No screenshots or video yet |
| Problem and originality (10) | A clear learning gap and a distinct "safe lab" position | No user validation yet |

## Remaining human actions

Rotate the exposed CloudAMQP password and Render API key. Confirm the free-plan labels in the Neon and CloudAMQP consoles. Confirm the official lifecycle labels. Record the demo video and capture screenshots. Fill in and submit the form. Run a Codex review if the quota allows.
