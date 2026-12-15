# Codex Evidence 002 — Build the REPLAY MVP

- **Task:** Proceed from Increment 0 with the user's explicit approval to build the project and publish a new public GitHub repository named `replay`.
- **Actual model:** Codex based on GPT-6, as exposed in session instructions.
- **Reasoning effort:** Not exposed in available session metadata; not asserted.
- **Date:** 2026-12-15.

## Decisions
- Single ASP.NET Core API and React/TypeScript client, with PostgreSQL and RabbitMQ managed by local Docker Compose.
- Keep the app local-only with loopback-bound ports, synthetic fixtures, and bounded workloads.
- Make idempotency concurrency-safe with a unique database key; let the baseline visibly write duplicate effects.
- Bound RabbitMQ failure to one requeue before dead-lettering to avoid a retry loop.
- Compare one PostgreSQL prefix lookup before and after creating a `text_pattern_ops` index; report local elapsed time without claiming a universal speedup.
- Cap overload exercises at 200 generated requests and 32 concurrent operations.
- Emit ASP.NET Core traces/metrics with OpenTelemetry console exporters; use SignalR for live worker events.

## Artifacts
- `AGENTS.md`, `README.md`, `LICENSE`, `Replay.sln`, `Dockerfile`, `docker-compose.yml`, `.dockerignore`, `.gitignore`
- `src/Replay.Api/` — .NET 10 API, EF Core/PostgreSQL, RabbitMQ worker, SignalR hub, OpenTelemetry instrumentation.
- `src/Replay.Web/` — Vite, React, TypeScript scenario console and responsive styling.
- `.github/workflows/build.yml` — backend and frontend build workflow.
- `codex-evidence/001-understand.md` and `docs/01-understand/` retained as planning record.

## Verification performed
- `dotnet build Replay.sln --configuration Release` — succeeded, zero warnings and zero errors.
- `npm ci` — completed; npm reported zero vulnerabilities in its audit.
- `npm run build` — succeeded.
- `dotnet list ... package --vulnerable --include-transitive` — no vulnerable packages reported for current NuGet sources after dependency updates.
- Ruby YAML parser accepted `docker-compose.yml` syntax.

## Limitations at initial build
- Docker Engine was not installed in the initial build environment, so API-to-PostgreSQL/RabbitMQ integration and the end-to-end UI flow were not verified at that point. Follow-up automation and current verification status are recorded in `codex-evidence/lifecycle/05-verify.md` and `docs/02-verify/RuntimeVerification.md`.
- No automated scenario tests or browser walkthrough were run at that point. Follow-up black-box integration tests were added later; browser walkthrough remains open.
- The DB timing result depends on local database size, planner choices, and cache state; it is not a benchmark claim.
- This MVP has no authentication, hosted mode, payment processing, multi-user isolation, or production safety controls.
- At the time of this initial build record, GitHub authentication was not available. The user subsequently created/published the public repository; current authentication and update status are recorded in the release evidence.

## Human review required
- Confirm the scenario wording and that RabbitMQ requeue/dead-letter behavior teaches the desired recovery lesson.
- Review the local security defaults and Compose resource limits on a Docker-equipped machine.
- Walk through each scenario and validate outcomes before presenting this as ready for learners.
- Review the current source and CI changes before accepting a release update.
