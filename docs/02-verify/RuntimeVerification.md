# Runtime verification

## Purpose

Exercise the backend against real PostgreSQL and RabbitMQ containers. This is a bounded educational test, not a production-load or chaos test.

## Run locally

Requires Docker Engine with Docker Compose v2, .NET 10, and Node.js 22. Start the complete stack from the repository root:

```sh
docker compose up --build --detach
dotnet test Replay.sln --configuration Release
cd src/Replay.Web
npm ci
npx playwright install chromium
npm run test:e2e
cd ../..
docker compose down --volumes --remove-orphans
```

The Compose profile disables the per-IP API rate limiter for this loopback-only test run so the serial suite can exercise all controls without waiting on the public-demo request budget. The xUnit integration test targets `http://127.0.0.1:5080` by default. Set `REPLAY_API_URL` to use a different local API endpoint. It resets the synthetic database and scenario state at the beginning. It validates:

- two unprotected charges create two ledger entries, while repeated protected key use creates one additional entry;
- the database prefix search returns the same matches with the optional pattern index off and on, and reports timings;
- the overload mode admits all 50 baseline tasks while mitigation rejects excess work at concurrency four;
- RabbitMQ requeues a failed delivery once, dead-letters it, and processes it after recovery replay.

GitHub Actions runs the xUnit integration test on a Docker-enabled runner after bringing up the Compose stack. The same job installs Chromium and runs Playwright through the learner UI. The integration job tears down the stack and removes its temporary database volume even when the test fails.

The workflow also installs Chromium and runs `npm run test:e2e` from `src/Replay.Web`. Playwright checks the learner flow for duplicate charges, RabbitMQ dead-letter recovery, indexed query comparison, and backpressure in the browser against that same local stack.

## What this does not prove

- Playwright verifies the primary scenario interactions, not a full accessibility audit, cross-browser matrix, responsive visual regression suite, or all SignalR timing conditions.
- Timing checks assert that finite measurements are returned; they do not assert that the indexed query or backpressure path is faster. Fixture size, host resources, cache warmth, and query planning affect measurements.
- The in-process scenario state is global to one API process. These checks are serial and do not validate isolated concurrent learners. The disabled limiter applies only to the loopback-bound Compose setup; do not copy that override to a public deployment.
- No public endpoint or production resource is targeted.

## Current environment result

The .NET API and xUnit test project compiled with .NET 10 and zero warnings/errors, and the React production build plus Playwright test discovery passed locally. This workstation has no Docker CLI/Engine, so local Compose execution was unavailable. GitHub Actions run [49523254266](https://github.com/sandhoshsivanM/replay/actions/runs/49523254266) passed xUnit integration against PostgreSQL/RabbitMQ and all four Playwright Chromium flows on commit `19ec4fc`, as well as frontend audit/build, Compose validation, and the production Docker image build.
