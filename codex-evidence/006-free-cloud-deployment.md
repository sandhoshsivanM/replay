# Codex evidence 006 — Free cloud deployment preparation

**Task:** Prepare REPLAY for a zero-cost restricted demo on Render Free, Neon Free, and CloudAMQP Little Lemur Free; preserve real PostgreSQL, RabbitMQ, four scenarios, Compose, xUnit, and Playwright verification. Do not provision, commit, or push before the user approves.

**Model:** Codex based on GPT-6, as identified by the runtime. **Reasoning effort:** not exposed in the session. No model comparison was performed.

## Decisions

- Keep one Render Docker Web Service for the API and built React static files. The Blueprint contains no Render database, private service, disk, paid plan, or secret literal. Render dashboard prompts for Neon URI, AMQPS URI, and demo passphrase.
- Parse Neon PostgreSQL URIs, preserve TLS and channel-binding options, and strengthen `sslmode=require` to Npgsql `VerifyFull`; production refuses non-verified TLS. Add EF transient retries and bounded startup retries for database cold starts.
- Use the CloudAMQP AMQPS URI intact, preserving URL-encoded credentials and virtual host. Require `amqps` in Production, enable Rabbit client automatic network/topology recovery, durable queues, and persistent messages.
- Use restricted demo access instead of implementing per-learner lab-state isolation. All authenticated visitors still share one lab state, so docs disclose reset/concurrency effects and forbid real data. Session cookies are HTTP-only, SameSite Strict, Secure in Production, and expire after eight hours.
- Remove periodic health and Rabbit status polling from the UI so an idle open browser tab does not intentionally keep a free Render service active. Health is checked at page/session start, and broker status is read on scenario entry and after a run.
- Keep GitHub Actions' real Compose-backed xUnit and Chromium tests. Generate only ephemeral test credentials in the runner. Add an explicit workflow-dispatch option for hosted verification because it resets the shared hosted database and queues.
- Keep the local Compose topology and require ignored `.env` values instead of committing local passwords.

## Artifacts changed

- `render.yaml`, root `Dockerfile`, `docker-compose.yml`, `.env.example` (existing `.env` ignore retained)
- `src/Replay.Api/Program.cs`, `src/Replay.Api/appsettings.json`
- `src/Replay.Web/src/App.tsx`, `src/Replay.Web/src/style.css`, `src/Replay.Web/tests/e2e/scenarios.spec.ts`
- `tests/Replay.Api.Tests/ScenarioIntegrationTests.cs`, `.github/workflows/build.yml`
- `AGENTS.md`, `README.md`, `docs/03-release/RunnableRelease.md`, `docs/03-release/FreeCloudDeployment.md`
- `codex-evidence/006-free-cloud-deployment.md`, evidence index updated

## Research checked

- Render official free-tier and Blueprint references, read on 2026-12-15: 15-minute idle spin-down, cold starts, ephemeral local filesystem, workspace shared free-hour allowance, and Blueprint `plan: free`/`sync: false` syntax.
- Neon official plan page, last updated 2026-12-11: Free quotas and scale-to-zero.
- CloudAMQP official plan page and connection/TLS documentation: Little Lemur quotas, AMQPS URIs, and .NET URL configuration.
- Npgsql official encryption docs: `Require` encrypts without verifying server identity; `VerifyFull` validates TLS certificate and hostname.

## Verification status

- Inspected the prior Render Blueprint and confirmed it declared paid Render compute, a paid private RabbitMQ service with disk, and a paid Render Postgres resource.
- Static review confirms the revised Blueprint contains only `plan: free` web service and unresolved dashboard secret prompts; there are no cloud resources provisioned by this task.
- Existing integration and Playwright suites were adapted to authenticate; CI retains real Compose services and adds an opt-in hosted test job that runs both suites.
- No local Docker execution, package restore, or dependency install was run. Using dependencies already present in the workspace, `dotnet build tests/Replay.Api.Tests/Replay.Api.Tests.csproj --no-restore --configuration Release` succeeded with 0 warnings/errors; `npm run build` succeeded; Ruby parsed the Render and GitHub Actions YAML; `git diff --check` passed. No test suites were executed locally. The Render CLI was unavailable, so Blueprint validation against Render's schema was not run. GitHub Actions has not run against these unpushed changes.
- No Neon, CloudAMQP, Render, or GitHub settings were changed. No hosted URL exists or is verified. Public smoke tests and four hosted scenario results are pending account setup and a post-push workflow run.
- No commit or push has been made; the user requested approval before those actions.

## Limitations and human review

- The demo password is shared. Authenticated users can interfere with each other's runs and use reset; do not publicly distribute the password.
- Free quota values and terms can change. Provider usage/plan labels must be checked in browser before creating services and periodically afterward. No card/payment details should be entered.
- Run the opt-in hosted workflow only against this dedicated synthetic demo while no learner is using it; it resets data. A successful HTTP health response alone does not prove Neon, RabbitMQ, or all scenarios work.
- Human must create/select accounts and free resources, privately set the three Render environment values, set GitHub repository secret/variable, run hosted smoke tests, manually review all four browser scenarios and usage/cost state, then approve commit/push.
- Reasoning effort and independent security review are unavailable; neither is represented as completed.
