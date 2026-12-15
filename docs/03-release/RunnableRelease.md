# REPLAY runnable release

REPLAY is available in two ways:

1. **Hosted restricted demo:** https://replay-sdxa.onrender.com. Ask the project owner for the access code; it is not published. The free service sleeps when idle, so the first visit can take about a minute. Hosted verification passed in [run 49564503647](https://github.com/sandhoshsivanM/replay/actions/runs/49564503647); see [HostedVerification.md](HostedVerification.md).
2. **Local Docker Compose release:** described below. It uses synthetic records and binds published ports to loopback.

Deployment details: [FreeCloudDeployment.md](FreeCloudDeployment.md).

## Requirements

- Docker Engine and Docker Compose v2
- At least 2 CPU cores and 3 GB memory available to Docker (provisional; confirm on the target machine)
- A browser to open the local dashboard

## Start the lab

```sh
git clone https://github.com/sandhoshsivanM/replay.git
cd replay
cp .env.example .env
# Edit .env and replace all placeholders with independent random local-only values.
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
set -a
. ./.env
set +a
REPLAY_API_URL=http://127.0.0.1:5080 \
dotnet test Replay.sln --configuration Release
```

Run the browser flows from the web project:

```sh
cd src/Replay.Web
npm ci
npx playwright install chromium
REPLAY_WEB_URL=http://localhost:5173 npm run test:e2e
```

At commit `b201151`, the service-backed integration and Chromium tests passed on GitHub's runners in [GitHub Actions run 49564503647](https://github.com/sandhoshsivanM/replay/actions/runs/49564503647), both against Compose and against the hosted demo.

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

Use only synthetic data. Do not connect the lab to production databases, queues, or workloads. Compose ports bind to loopback. Use unique local-only values in `.env`; it is ignored by Git.

Scenario APIs and SignalR require a demo login. In local Compose, the code is the `REPLAY_DEMO_PASSWORD` value in `.env`. The local stack is intended for a single learner. The optional hosted demo also has shared state and is not per-user isolated; see [FreeCloudDeployment.md](FreeCloudDeployment.md). The hosted deployment passed its opt-in GitHub Actions smoke run on 2026-12-15 (run 49564503647).
