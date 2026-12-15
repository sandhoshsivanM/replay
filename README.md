# REPLAY

**Break systems before production does.**

REPLAY is an open-source, locally reproducible failure simulation and learning lab for backend developers. Run synthetic workloads, trigger bounded failures, inspect results, apply a mitigation, and compare outcomes. This is an educational sandbox, not a production chaos platform.

## Scenarios

1. **Duplicate financial transactions:** submit the same idempotency key twice and compare unprotected behavior with a key guard. All charges are synthetic ledger entries.
2. **RabbitMQ consumer failure:** publish a synthetic event while failure mode is active. The first failed delivery is requeued; a second failed delivery is dead-lettered to prevent an unbounded redelivery loop. Restore the consumer, inspect queue counters, then replay up to 20 dead-lettered messages.
3. **Database query bottleneck:** run the same prefix lookup over 20,000 generated rows with the PostgreSQL pattern index disabled and enabled. Timings vary by machine and database state; the query planner may choose different plans depending on fixture size and cache state.
4. **Traffic overload:** generate a capped burst (maximum 200 requests) and compare waiting work with immediate rejection above a concurrency limit.

## Requirements

- Docker Engine with Docker Compose v2
- At least 2 CPU cores and 3 GB memory available to Docker (provisional; verify on your machine)

## Start

```sh
git clone <repository-url>
cd replay
docker compose up --build
```

Open [http://localhost:5173](http://localhost:5173). The API is on port 5080; RabbitMQ management is on port 15672 (`replay` / `replay_dev_only`). The API health check is `http://localhost:5080/health`.

To exercise the backend scenarios against the running PostgreSQL and RabbitMQ services, run:

```sh
dotnet test Replay.sln --configuration Release
cd src/Replay.Web
npm ci
npx playwright install chromium
npm run test:e2e
```

These integration and browser tests target the running local stack. GitHub Actions runs both after Compose starts the services. Database and backpressure timings are recorded as local samples; CI asserts behavior and comparable result shape, not that one condition is universally faster. The UI keeps measurements in the current browser session and can export them as JSON.

Reset the data and scenario modes from the **Reset lab** button, or run:

```sh
curl -X POST http://localhost:5080/api/reset
```

Stop services with `docker compose down`. Remove the synthetic database volume as well with `docker compose down -v`.

## Local development

The web app is a Vite React/TypeScript project under `src/Replay.Web`. The ASP.NET Core API project is under `src/Replay.Api`. PostgreSQL and RabbitMQ can be started separately with Compose; run the API with `dotnet run --project src/Replay.Api` and the web app with `npm install && npm run dev` in `src/Replay.Web`.

The API emits OpenTelemetry traces and metrics to its console. SignalR publishes RabbitMQ worker events to connected clients. The development credentials in Compose are intentionally local-only and must never be reused outside this sandbox.

## CI/CD and Render deployment

`.github/workflows/build.yml` runs on pull requests and pushes to `main`. It builds .NET and the frontend, runs the npm security audit, validates Compose syntax, builds the production image, then starts the Compose stack and runs black-box integration coverage for all four scenarios.

The deployment draft is configured to serve the React build and API from one web service, with private RabbitMQ storage and managed PostgreSQL. These are planned resources only; none are provisioned.

**Deployment status: not deployed.** The current Render Blueprint planning attempt returned `need_payment_info` for the web service, RabbitMQ, and PostgreSQL; no cloud resources were created. The earlier planning estimate was about US$20.25/month before taxes or usage beyond included allowances. It is an estimate only, not a quote; verify the current [Render pricing](https://render.com/pricing) before approval. Do not approve a Render sync until its live plan, costs, and security posture have been reviewed.

The [`render.yaml`](render.yaml) is a deployment draft, not evidence of a live service. It must not be exposed as a public multi-user demo yet: the current API has process-wide shared scenario state, and reset/mode controls are unauthenticated. Add and review access controls and isolation before any public deployment. A local Compose run is the supported runnable release for now.

## Safety and limitations

- All example data is synthetic. Never connect this lab to a production broker or database.
- Compose binds published ports to loopback. Keep it local and do not expose it to a public network.
- Compose disables the API request limiter for repeatable local scenario testing; this override is unsafe on a public service. The regular API configuration keeps the limiter enabled.
- Traffic generation has hard request and concurrency limits; the RabbitMQ failure path dead-letters after one redelivery.
- This MVP has no authentication, hosted multi-user mode, payment integration, or production-grade financial semantics.
- Database timings are measurements from the current local environment, not universal benchmark claims.
- Scenario state is process-local and resets when the API restarts. The ledger and query fixture data live in the Compose PostgreSQL volume.
- The comparison history is browser-session-local; use its JSON export to retain run conditions and outcomes. Reset clears that browser's comparison history and the lab data.

## Project stage

The initial planning artifacts are in [`docs/01-understand`](docs/01-understand/). Scenario outcomes, target user fit, and learning efficacy require human review and user validation. See [`AGENTS.md`](AGENTS.md) for project constraints.

For the submission handoff, see [`docs/03-release/RunnableRelease.md`](docs/03-release/RunnableRelease.md), the [demo script](docs/03-release/DemoScript.md), and the [submission checklist](docs/03-release/SubmissionChecklist.md).

## License

MIT. See [LICENSE](LICENSE).
