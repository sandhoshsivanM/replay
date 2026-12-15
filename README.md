# REPLAY

**Break systems before production does.**

REPLAY is an open-source, locally reproducible failure simulation and learning lab for backend developers. Run synthetic workloads, trigger bounded failures, inspect results, apply a mitigation, and compare outcomes. This is an educational sandbox, not a production chaos platform.

## Scenarios

1. **Duplicate financial transactions:** submit the same idempotency key twice and compare unprotected behavior with a key guard. All charges are synthetic ledger entries.
2. **RabbitMQ consumer failure:** publish a synthetic event while failure mode is active. The first failed delivery is requeued; a second failed delivery is dead-lettered to prevent an unbounded redelivery loop. Restore the consumer and publish another event to observe recovery.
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

Reset the data and scenario modes from the **Reset lab** button, or run:

```sh
curl -X POST http://localhost:5080/api/reset
```

Stop services with `docker compose down`. Remove the synthetic database volume as well with `docker compose down -v`.

## Local development

The web app is a Vite React/TypeScript project under `src/Replay.Web`. The ASP.NET Core API project is under `src/Replay.Api`. PostgreSQL and RabbitMQ can be started separately with Compose; run the API with `dotnet run --project src/Replay.Api` and the web app with `npm install && npm run dev` in `src/Replay.Web`.

The API emits OpenTelemetry traces and metrics to its console. SignalR publishes RabbitMQ worker events to connected clients. The development credentials in Compose are intentionally local-only and must never be reused outside this sandbox.

## CI/CD and Render deployment

`.github/workflows/build.yml` runs on pull requests and pushes to `main`. It restores and builds .NET, installs the frontend from its lockfile and runs the npm security audit, validates Compose syntax, and builds the production image. The repository's [`render.yaml`](render.yaml) defines the Render Blueprint. After the Blueprint is connected to this GitHub repository, Render deploys the `main` branch only after GitHub checks pass.

The Render web service serves the React build and API from the same origin. Render also provisions private RabbitMQ with a persistent disk and a managed PostgreSQL database. The RabbitMQ management port is not exposed publicly. Render generates the broker password and passes it privately to the API.

**Estimated Render infrastructure cost (researched 2026-12-15): about US$20.25/month** before taxes or usage beyond included allowances: $7 for the always-on web service, $7 for RabbitMQ private compute, $6 for PostgreSQL, and about $0.25 for a 1 GB RabbitMQ disk. Pricing can change; see [Render pricing](https://render.com/pricing). Render's free web service sleeps when idle and its free Postgres database expires after 30 days, so the Blueprint uses paid plans for a persistent demo.

To provision it, connect the GitHub repository to Render and create a Blueprint from `render.yaml`. Review the planned resources and bill before approving the first sync. After deployment, open the Render web service URL; `/health` is the service health check. The public demo uses synthetic, shared state and is rate limited to 20 requests per minute per client IP. Do not enter personal or confidential data. This setup is for a demonstration, not production financial processing or a hardened multi-tenant service.

## Safety and limitations

- All example data is synthetic. Never connect this lab to a production broker or database.
- Compose binds published ports to loopback. Keep it local and do not expose it to a public network.
- Traffic generation has hard request and concurrency limits; the RabbitMQ failure path dead-letters after one redelivery.
- This MVP has no authentication, hosted multi-user mode, payment integration, or production-grade financial semantics.
- Database timings are measurements from the current local environment, not universal benchmark claims.
- Scenario state is process-local and resets when the API restarts. The ledger and query fixture data live in the Compose PostgreSQL volume.

## Project stage

The initial planning artifacts are in [`docs/01-understand`](docs/01-understand/). Scenario outcomes, target user fit, and learning efficacy require human review and user validation. See [`AGENTS.md`](AGENTS.md) for project constraints.

## License

MIT. See [LICENSE](LICENSE).
