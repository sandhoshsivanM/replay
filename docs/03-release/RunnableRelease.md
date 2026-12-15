# REPLAY runnable release

REPLAY is available as a local Docker Compose release. It uses synthetic records and keeps published ports bound to loopback. No public website is currently deployed.

For the restricted external-service deployment, see [FreeCloudDeployment.md](FreeCloudDeployment.md). The free cloud target is not deployed or verified by this local guide.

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

Before the free-cloud preparation changes, the service-backed integration and Chromium tests passed in [GitHub Actions run 49524515371](https://github.com/sandhoshsivanM/replay/actions/runs/49524515371). Re-run GitHub Actions after these changes before treating this version as verified.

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

Scenario APIs and SignalR require a demo login. In local Compose, the code is the `REPLAY_DEMO_PASSWORD` value in `.env`. The local stack is intended for a single learner. The optional hosted demo also has shared state and is not per-user isolated; see [FreeCloudDeployment.md](FreeCloudDeployment.md). No hosted deployment is considered verified until its opt-in GitHub Actions smoke run passes.
