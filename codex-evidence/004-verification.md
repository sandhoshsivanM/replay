# Codex Evidence 004 — Audit follow-up and verification

- **Task:** Complete the audit's unfinished verification path by adding API scenario integration checks, Playwright learner flows, dead-letter replay, browser-session comparisons, CI execution, and readiness evidence.
- **Actual model:** Codex based on GPT-6, as exposed in session instructions.
- **Reasoning effort:** Not exposed in session metadata; not asserted.
- **Date:** 2026-12-15.

## Decisions

- Use xUnit for API integration coverage and Playwright for the browser flow; both target the already-running Compose stack instead of introducing a second container orchestration layer.
- Test each failure/mitigation behavior with synthetic fixtures and avoid timing-speed thresholds.
- Complete the RabbitMQ learning loop with bounded dead-letter replay (maximum 20 at once) after switching the consumer to healthy mode.
- Keep comparison samples in browser session storage and export JSON so observations and parameters can be retained without claiming a repeatable benchmark or server-side persistence.
- Declare RabbitMQ queues durable to run with the configured broker default policy; expose ready and dead-letter queue counts in the Rabbit scenario.
- Allow credentials for SignalR only from the explicitly configured local web origin so the browser can negotiate its live event stream.
- Keep Render undeployed; its last plan was blocked by payment info, and public multi-user exposure is not safe while controls mutate shared state without authentication.

## Artifacts

- `tests/Replay.Api.Tests/ScenarioIntegrationTests.cs`
- `tests/Replay.Api.Tests/Replay.Api.Tests.csproj`
- `.github/workflows/build.yml`
- `src/Replay.Web/playwright.config.ts` and `src/Replay.Web/tests/e2e/scenarios.spec.ts`
- `src/Replay.Api/Program.cs`
- `src/Replay.Web/src/App.tsx` and `src/Replay.Web/src/style.css`
- `docs/02-verify/RuntimeVerification.md`
- `docs/02-verify/SubmissionReadiness.md`
- `codex-evidence/lifecycle/` and `codex-evidence/README.md`

## Verification actually performed

- `dotnet build Replay.sln --configuration Release -warnaserror` — passed, zero warnings/errors, using workspace-local NuGet caches.
- `npm run build` — passed.
- `dotnet test Replay.sln --configuration Release --no-restore --list-tests` — passed; xUnit integration test compiled and was discovered. The runtime test was not run against services because Docker is unavailable locally.
- `npm run test:e2e -- --list` — passed and discovered four Chromium scenarios. Browser tests were not executed locally because the app stack and browser dependencies are unavailable.
- An earlier temporary Node smoke-test attempt timed out at `/health` because no Docker/API endpoint was available; that temporary test was replaced with the xUnit integration project.
- GitHub Actions run `49521313367` exposed RabbitMQ's rejection of transient non-exclusive queues; the queue declarations were changed to durable.
- GitHub Actions run `49521807544` passed API integration against Compose and the production image build, then exposed timing-safe UI assertion and live RabbitMQ event/queue observations to refine in Playwright. The UI now displays broker queue counts and the browser checks wait on result/state changes; the corrected E2E run is pending.
- GitHub Actions run [49523254266](https://github.com/sandhoshsivanM/replay/actions/runs/49523254266) passed backend build, frontend audit/build, Compose integration against real PostgreSQL/RabbitMQ, all four Playwright Chromium flows, Compose validation, and production Docker image build on commit `19ec4fc`.
- `git diff --check` — run before the final evidence/document updates; no output was reported.

## Limitations and human review

- xUnit scenario runtime and all four Playwright browser flows passed on Docker-enabled GitHub Actions run `49523254266`.
- No visual review, independent security review, or public deployment was completed.
- The eight lifecycle files use a generic proposed mapping because official challenge stage names were not included. A human must validate them against the official rubric.
- Actual model is GPT-6 according to session instructions; reasoning effort is unavailable. No model selection alternatives were tested.
