# Evidence 007 — Hosted deployment and verification

> **Tool disclosure:** this record covers work done on 2026-12-15 with **Claude Code (Anthropic), model Claude Opus 5.5**, not OpenAI Codex. Reasoning effort was not exposed. It is kept for traceability only. **Do not count it as Codex capability use** or as Codex lifecycle evidence.

**Task:** Deploy REPLAY to the free cloud targets, fix whatever stops it running there, and verify all four scenarios against the live app.

## What was done

1. **Checked the broker credentials.** The CloudAMQP management API accepted them. The instance runs **LavinMQ 2.11.2**, and AMQPS on port 5671 is reachable with TLS 1.3.
2. **Ran the API locally against the real Neon database and broker** (Production mode, no Docker). Startup failed with `42P01: relation "Records" does not exist`.
3. **Root cause:** EF Core `EnsureCreatedAsync()` creates nothing when the database already holds any table. The shared Neon database already had tables, so REPLAY's tables were never created.
4. **Fix (commit `b201151`):** a new `EnsureSchema` helper calls `EnsureCreatedAsync`. If that creates nothing and `public."Records"` is missing, it calls `IRelationalDatabaseCreator.CreateTablesAsync()`. Both callers now use it: startup and `/api/reset`. A local rerun reached `/health` ok, and the broker showed 1 connection plus the `replay.events` and `replay.dead` queues.
5. **Created the Render service** `replay` (`srv-dcgkrcbl550s73fegvug`) through the Render REST API: plan `free`, region singapore, Docker, `main`, health check `/health`, and the four environment variables. The first deploy (`dep-dcgkrcrl550s73feh190`) went live at https://replay-sdxa.onrender.com.
6. **Set the GitHub variable `REPLAY_BASE_URL` and the secret `REPLAY_DEMO_PASSWORD`.** The secret was piped from a file and never printed. With the owner's approval to reset the shared lab, ran `build.yml` with `hosted_smoke=true`.
7. **Probed the live API by hand** for access control and all four scenarios. Results are in [HostedVerification.md](../docs/03-release/HostedVerification.md).

## Verification

- [Run 49564503647](https://github.com/sandhoshsivanM/replay/actions/runs/49564503647): every job passed. Hosted xUnit 1/1, hosted Playwright 4/4, Compose xUnit 1/1, Compose Playwright 4/4.
- Push CI for `b201151`: [run 49562136893](https://github.com/sandhoshsivanM/replay/actions/runs/49562136893) passed.
- Render API: service `free`, 1 instance, no disk. Events show one build and one deploy, with no failures or restarts.

## Failures and corrections

- The `EnsureCreated` schema bug: fixed in `b201151`.
- The first local probe used a demo passphrase under 32 characters, and the app refused to start, which is the intended safeguard. Rerun with a 48-character value.
- Docker (Colima) was installed and then removed at the owner's request for disk space. It was never used to run the stack.

## Human review and limitations

- The CloudAMQP password and a Render API key were pasted into the chat transcript. They must be rotated.
- The Neon and CloudAMQP plan labels were not checked; there was no console access.
- Not verified: cold start, forced broker reconnection, browser console and mobile layout.
