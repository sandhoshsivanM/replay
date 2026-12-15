# REPLAY runnable release

REPLAY is available as a local Docker Compose release. It uses synthetic records and keeps published ports bound to loopback. No public website is currently deployed.

## Requirements

- Docker Engine and Docker Compose v2
- At least 2 CPU cores and 3 GB memory available to Docker (provisional; confirm on the target machine)
- A browser to open the local dashboard

## Start the lab

```sh
git clone https://github.com/sandhoshsivanM/replay.git
cd replay
docker compose up --build -d
```

Wait for the containers to become healthy, then open [http://localhost:5173](http://localhost:5173). The dashboard connects to the API at `http://localhost:5080`; RabbitMQ management is available locally at `http://localhost:15672`.

Run a short health check:

```sh
curl --fail http://localhost:5080/health
```

The API seeds 20,000 synthetic query records. It creates an empty synthetic ledger until the duplicate-charge experiment runs.

## Run verification against the stack

With the Compose stack running, from the repository root:

```sh
dotnet test Replay.sln --configuration Release
```

Run the browser flows from the web project:

```sh
cd src/Replay.Web
npm ci
npx playwright install chromium
npm run test:e2e
```

The same service-backed integration and Chromium tests passed in [GitHub Actions run 49524515371](https://github.com/sandhoshsivanM/replay/actions/runs/49524515371).

## Stop and reset

```sh
docker compose down
```

To remove the local PostgreSQL data volume as well:

```sh
docker compose down --volumes --remove-orphans
```

The dashboard's **Reset lab** button clears the synthetic ledger, scenario modes, and queue messages while preserving the fixed query fixture rows.

## Safety and hosting status

Use only synthetic data. Do not connect the lab to production databases, queues, or workloads. The Compose ports bind to loopback, and the development broker credentials are for local use only.

The current API's scenario controls are unauthenticated and share process-wide state. Treat Compose as a local single-user release. The Render Blueprint is not deployed; there is no public URL. Resolve access controls and learner-state isolation before making a hosted instance public.
