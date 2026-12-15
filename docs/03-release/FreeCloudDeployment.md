# REPLAY free cloud deployment

This guide deploys a restricted REPLAY demonstration for **$0/month while every provider stays within its free plan and quota**.

## Current deployment (2026-12-15)

| Item | Value |
| --- | --- |
| Live URL | https://replay-sdxa.onrender.com |
| Render | web service `replay`, plan `free`, singapore, Docker, auto-deploy from `main`. Created through the Render API with the settings in `render.yaml` (not a Blueprint sync) |
| Database | Neon PostgreSQL, pooled endpoint in ap-southeast-1, TLS verify-full |
| Broker | CloudAMQP instance running **LavinMQ 2.11.2** (AMQP 0-9-1 compatible, not RabbitMQ), AMQPS with TLS 1.3 |
| Hosted verification | Passed: [run 49564503647](https://github.com/sandhoshsivanM/replay/actions/runs/49564503647). See [HostedVerification.md](HostedVerification.md) |
| Still to confirm in the browser | Neon project plan shows **Free**; CloudAMQP instance plan is the free tier. No payment method on Render, Neon or CloudAMQP |

The steps below record how to recreate the deployment.

## Architecture and limitations

- One Render Free Docker Web Service serves the ASP.NET Core API and compiled React site from the same origin. Its blueprint provisions no database, broker, disk, or worker.
- Neon Free provides PostgreSQL. The app accepts Neon PostgreSQL connection URIs, requires TLS with certificate and hostname validation in production, and preserves channel binding when requested.
- A CloudAMQP free instance provides the AMQP broker. The current instance runs LavinMQ, an AMQP 0-9-1 broker that is compatible with the RabbitMQ .NET client for the operations REPLAY uses (verified in [HostedVerification.md](HostedVerification.md)). A RabbitMQ Little Lemur instance also works. The app accepts the provider's `amqps://` URI, including its supplied virtual host, and enables automatic connection and topology recovery.
- The API protects every scenario endpoint and SignalR hub with an eight-hour, HTTP-only, secure (in production), SameSite=Strict authentication cookie. Set one long random demo passphrase in Render; do not publish it. The UI has a sign-in gate and sign-out button.
- This is **restricted access, not per-learner state isolation**. All authenticated visitors share the same scenario flags, database ledger, broker queues, and reset action. Give the access phrase only to trusted demo participants and avoid concurrent runs. Never store real or confidential data here.
- Render Free services sleep after 15 minutes without inbound traffic and may take about a minute to wake. They have ephemeral local filesystems and can restart. Render documents a shared 750 free instance-hours/workspace/month allowance and bandwidth/build limits; excess usage can suspend builds/services when no payment method is present. The service is a demo, not a production availability target. [Render free service limits](https://render.com/docs/free)
- Neon Free currently lists 100 CU-hours/project/month, 1 GB PostgreSQL storage/project, 5 GB project egress, and scale-to-zero after five idle minutes. If a limit is reached, availability or writes may be affected; review the current plan and usage in Neon before relying on it. [Neon plans](https://neon.com/docs/introduction/plans)
- CloudAMQP Little Lemur currently lists 1 million messages/month, 20 connections, 100 queues, and 10,000 queued messages. REPLAY declares two queues and maintains one broker connection per API process. Stay on Little Lemur and monitor its quota; don't upgrade. [CloudAMQP plans](https://www.cloudamqp.com/plans/)

Provider quotas and free-plan terms change. The limits above were checked on 2026-12-15; the provider pages are authoritative. No measured cost, capacity, latency, or long-term availability is claimed. Do not add a payment method or select a paid plan. If a provider requests billing details to continue, stop and leave deployment incomplete.

## Before you start

You need:

1. A GitHub account that can access `sandhoshsivanM/replay` and its Actions settings.
2. A Render account connected to that GitHub account. Keep the service plan set to **Free**.
3. A Neon account and one **Free** project.
4. A CloudAMQP account and one **Little Lemur (Free)** instance.
5. Browser access to these provider dashboards. Do not paste secret values into GitHub issues, source files, screenshots, or this repository.

The GitHub Actions integration job uses ephemeral PostgreSQL and RabbitMQ containers on GitHub-hosted runners. It does not require Docker on your computer. The hosted smoke job is opt-in because it resets the shared demo database and queues.

## 1. Create Neon PostgreSQL in the browser

1. Sign in to [Neon Console](https://console.neon.tech/).
2. Create a project on the **Free** plan. Choose a project/region near the Render service where the provider offers one; confirm the project shows Free before creating it.
3. Open **Connect** and select the project's default branch, database, and role.
4. Copy the PostgreSQL connection URI. Retain Neon’s `sslmode=require` and `channel_binding=require` query parameters if shown. A typical shape is `postgresql://USER:PASSWORD@HOST/DB?sslmode=require&channel_binding=require` (illustrative only, not a credential). REPLAY maps Neon's `sslmode=require` URL setting to Npgsql `SSL Mode=VerifyFull`, so the TLS certificate and hostname are validated. Npgsql distinguishes `Require` (encrypted without certificate validation) from `VerifyFull` (encrypted and validates the certificate/host). [Npgsql TLS guidance](https://www.npgsql.org/doc/security?tabs=tabid-1).
5. Keep the URI private. Do not create tables manually; the API creates its schema and seeds synthetic query records at startup.

Neon offers pooled and direct endpoints. Start with the endpoint shown by Neon for application connections. If the selected endpoint or pooler rejects an operation, switch to the direct endpoint and rerun the hosted checks; no pooler-specific behavior has been independently verified for this app.

## 2. Create CloudAMQP RabbitMQ in the browser

1. Sign in to [CloudAMQP Console](https://customer.cloudamqp.com/).
2. Create an instance and select **Little Lemur**, confirming the price is **Free / $0** before submitting. No card or paid trial is required for the free plan.
3. Open the instance's details page and copy its AMQP connection URI. Use the **AMQPS** URL, not the management HTTPS URL. Keep the URI's provided user, password, hostname, port, and virtual-host path intact (for example, `amqps://USER:PASSWORD@HOST/VHOST`).
4. Keep that URI private. Little Lemur supplies its user and virtual host; the app declares only `replay.events` and `replay.dead` within that vhost.

CloudAMQP documents AMQPS as TLS and supports connection via the instance URL; REPLAY enables automatic recovery for connections, channels, topology, and consumers. [CloudAMQP .NET connection guide](https://www.cloudamqp.com/docs/dotnet.html), [TLS FAQ](https://www.cloudamqp.com/docs/faq/).

## 3. Deploy the free Render Blueprint

Do this only after the reviewed source changes have been pushed to `main`.

1. Open the [Render dashboard](https://dashboard.render.com/) and choose **New → Blueprint**.
2. Connect GitHub if prompted, then select `sandhoshsivanM/replay` and branch `main`.
3. Review the Blueprint resources before applying. It must show exactly one `replay` **Web Service** with plan **Free**. It must not propose Render PostgreSQL, a private RabbitMQ service, persistent disks, or paid compute.
4. At the environment-variable prompts, enter these values directly in the dashboard:
   - `DATABASE_URL`: the private Neon URI copied above.
   - `Rabbit__Url`: the private CloudAMQP **AMQPS** URI copied above.
   - `Replay__DemoPassword`: a unique random passphrase of at least 32 random characters. Store it in a password manager; do not put it in this repository.
5. Confirm the service still says **Free**, then create/apply the Blueprint. Do not add payment information or accept any paid plan/upgrade prompt. If Render requires billing to proceed, cancel the flow.
6. Wait for the first deploy. The service starts only after PostgreSQL becomes available; startup retries transient database cold starts. Render health check `/health` confirms the app process is serving, not the broker or database.
7. Copy the service's actual HTTPS `onrender.com` URL from its dashboard. Open it and sign in with the passphrase. Do not report deployment success yet; finish the smoke checks below.

The root Dockerfile uses Render's runtime `PORT`; the existing local Compose services remain available. Render Blueprints support `plan: free` and dashboard-only secret prompts via `sync: false`. [Blueprint specification](https://render.com/docs/blueprint-spec.md).

## 4. Configure hosted GitHub Actions verification

1. In GitHub, open `sandhoshsivanM/replay` → **Settings → Secrets and variables → Actions**.
2. Under **Secrets**, create repository secret `REPLAY_DEMO_PASSWORD` with the same passphrase configured on Render.
3. Under **Variables**, create repository variable `REPLAY_BASE_URL` with the Render HTTPS origin only, for example `https://replay.onrender.com` (no trailing slash or path).
4. Open **Actions → CI → Run workflow** on `main`, enable **Run the complete scenario suites against the configured public demo**, and run it when no one else is using the demo.
5. Wait for both the hosted integration test and hosted Chromium browser tests to pass. The integration test denies an unauthenticated reset request, logs in, resets synthetic state, then executes the idempotency, RabbitMQ recovery, database-index, and backpressure scenarios against the actual hosted API. Playwright then signs in through the hosted site and walks all four UI flows.

This workflow dispatch resets the shared hosted ledger and queues. Do not run it during another person's session. The public website, hosted database, broker, and all four deployed scenarios remain **unverified until this Actions run succeeds**. A successful local/CI Compose run is not a hosted deployment check.

## 5. Review the hosted experience

After the hosted Actions workflow passes:

1. Open the HTTPS URL in a private browser window and verify the access-code gate appears.
2. Confirm an unauthenticated request to a scenario control receives HTTP 401 (the hosted integration test checks the reset endpoint).
3. Sign in and manually run all four scenarios. Check RabbitMQ status returns after a cold start; compare the baseline and mitigated results.
4. Confirm **Reset lab** clears only the synthetic demo ledger and the two REPLAY queues.
5. Check Render, Neon, and CloudAMQP plan labels and usage after testing. Keep each on the free tier and leave payment details unset.

## Local Compose compatibility

The project still uses real PostgreSQL and RabbitMQ in Compose. For a future local run, copy `.env.example` to `.env`, replace each placeholder with a different random local-only value, then follow [RunnableRelease.md](RunnableRelease.md). `.env` is ignored by Git. This deployment work does not require local Docker or local dependency installation.

## Operations and recovery notes

- If the Render service sleeps, its next HTTP request or SignalR connection can take about a minute to wake. A browser may need a refresh or sign-in again.
- Neon can scale to zero after five idle minutes. EF Core enables transient retries, and API startup retries schema readiness. If the database is unavailable at boot for all attempts, Render health checks will fail and the API will not serve the lab.
- RabbitMQ uses the CloudAMQP URI's TLS scheme and vhost; the client enables automatic network and topology recovery. Queue messages are persistent and the queues are durable. A request made while the broker is reconnecting can return an error; wait briefly and retry.
- Hosted processes have one shared in-memory scenario state, and free instances can restart. State flags and live counters reset after process restart. The ledger and queues live in the external services; use **Reset lab** before a demo.
- Rotate `Replay__DemoPassword` in Render and `REPLAY_DEMO_PASSWORD` in GitHub together. Restart/redeploy the service and rerun the hosted verification.
- Never connect production systems, real payment providers, employer data, or confidential incidents. The financial scenario writes synthetic ledger rows only; it does not charge money.
