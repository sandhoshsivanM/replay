# REPLAY

**Break systems before production does.**

- **Live demo:** https://replay-sdxa.onrender.com (restricted: ask the owner for the access code; the first visit after idle can take about a minute)
- **Hosted verification:** [GitHub Actions run 49564503647](https://github.com/sandhoshsivanM/replay/actions/runs/49564503647) passed all four scenarios against the live app ([details](docs/03-release/HostedVerification.md))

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
cp .env.example .env
# Replace the placeholders in .env with independent random local-only values.
docker compose up --build
```

Open [http://localhost:5173](http://localhost:5173). The dashboard asks for the `REPLAY_DEMO_PASSWORD` value from your local `.env`. The API is on port 5080; RabbitMQ management is on port 15672 (username `replay`, password from `REPLAY_LOCAL_RABBIT_PASSWORD` in `.env`). The API health check is `http://localhost:5080/health`.

For the free cloud deployment and how to recreate it, see [FreeCloudDeployment.md](docs/03-release/FreeCloudDeployment.md).

To exercise the backend scenarios against the running PostgreSQL and RabbitMQ services, run:

```sh
dotnet test Replay.sln --configuration Release
cd src/Replay.Web
npm ci
npx playwright install chromium
npm run test:e2e
```

These integration and browser tests target the running local stack. GitHub Actions runs both after Compose starts the services. Database and backpressure timings are recorded as local samples; CI asserts behavior and comparable result shape, not that one condition is universally faster. The UI keeps measurements in the current browser session and can export them as JSON.

Sign in with the `REPLAY_DEMO_PASSWORD` value in `.env`. Reset synthetic data and scenario modes with the **Reset lab** button.

Stop services with `docker compose down`. Remove the synthetic database volume as well with `docker compose down -v`.

## Local development

The web app is a Vite React/TypeScript project under `src/Replay.Web`. The ASP.NET Core API project is under `src/Replay.Api`. PostgreSQL and RabbitMQ can be started separately with Compose; run the API with `dotnet run --project src/Replay.Api` and the web app with `npm install && npm run dev` in `src/Replay.Web`. Configure connection strings and the demo password through environment variables; never store credentials in tracked files.

The API emits OpenTelemetry traces and metrics to its console. SignalR publishes RabbitMQ worker events to connected clients. The development credentials in Compose are intentionally local-only and must never be reused outside this sandbox.

## CI/CD and Render deployment

`.github/workflows/build.yml` runs on pull requests and pushes to `main`. It builds .NET and the frontend, runs the npm security audit, validates Compose syntax, builds the production image, then starts the Compose stack and runs black-box integration and Chromium coverage for all four scenarios. A manual `workflow_dispatch` option runs the suites against a configured hosted demo; it resets its shared lab state.

The app runs as one free Render web service. PostgreSQL is an external Neon free database, and the AMQP broker is an external CloudAMQP free instance (LavinMQ). All three connection secrets are set only in the Render dashboard.

**Deployment status: deployed and verified on 2026-12-15.** The service is at https://replay-sdxa.onrender.com, from commit `b201151`. Hosted xUnit and Playwright suites passed in [run 49564503647](https://github.com/sandhoshsivanM/replay/actions/runs/49564503647). Free-tier limits: the service sleeps after 15 minutes idle and wakes in about a minute; Neon scales to zero; broker and database quotas apply. Do not add payment details or move a resource off its free plan.

The [`render.yaml`](render.yaml) records the service settings. The API requires a restricted demo passphrase for scenario controls and shares state among all authorized users. The demo is for trusted participants, not multi-user isolation or production use.

## Safety and limitations

- All example data is synthetic. Never connect this lab to a production broker or database.
- Compose binds published ports to loopback. Keep it local and do not expose it to a public network.
- Compose disables the API request limiter for repeatable local scenario testing; this override is safe only because published ports bind to loopback. Hosted configuration keeps rate limiting enabled.
- Traffic generation has hard request and concurrency limits; the RabbitMQ failure path dead-letters after one redelivery.
- Hosted access uses a shared demo passphrase; all authorized visitors share the same state. There is no per-user isolation, payment integration, or production-grade financial semantics.
- Database timings are measurements from the current local environment, not universal benchmark claims.
- Scenario state is process-local and resets when the API restarts. The ledger and query fixture data live in the Compose PostgreSQL volume.
- The comparison history is browser-session-local; use its JSON export to retain run conditions and outcomes. Reset clears that browser's comparison history and the lab data.

## Project stage

The initial planning artifacts are in [`docs/01-understand`](docs/01-understand/). Scenario outcomes, target user fit, and learning efficacy require human review and user validation. See [`AGENTS.md`](AGENTS.md) for project constraints.

For the submission handoff, see [`RunnableRelease.md`](docs/03-release/RunnableRelease.md), [`HostedVerification.md`](docs/03-release/HostedVerification.md), [`FinalSecurityReview.md`](docs/03-release/FinalSecurityReview.md), the [demo script](docs/03-release/DemoScript.md), the [submission checklist](docs/03-release/SubmissionChecklist.md), and the [final submission report](docs/03-release/FinalSubmissionReport.md).

## License

MIT. See [LICENSE](LICENSE).
