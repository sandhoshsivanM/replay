# Codex Evidence 003 — CI/CD and Render deployment

- **Task:** Extend REPLAY with a complete CI pipeline, Render deployment definition, production web packaging, and deployment review path after the user selected Render.
- **Actual model:** Codex based on GPT-6, as exposed in the session instructions.
- **Reasoning effort:** Not exposed in available session metadata; not asserted.
- **Date:** 2026-12-15.

## Decisions
- Package the React build with the ASP.NET Core web service for Render; serve UI, API, health endpoint, and SignalR from one origin.
- Keep the local Docker Compose developer setup with a separate Vite web container and proxy to the API.
- Use Render Blueprint for one paid web service, private RabbitMQ with a 1 GB persistent disk, and managed PostgreSQL.
- Configure Render auto-deploy from `main` only after GitHub checks pass.
- Use Render-generated RabbitMQ credentials and private environment-variable references; expose no broker/database ports publicly.
- Rate limit public API routes globally to 20 requests per minute per peer IP and retain the 200-request per-run cap.
- Estimated Render service total is about US$20.25/month at pricing reviewed on 2026-12-15; billing approval is required before applying the Blueprint.

## Artifacts
- `.github/workflows/build.yml` — .NET/frontend audit and build, Compose syntax validation, production Docker image build.
- `render.yaml` — Singapore-region Render web service, private RabbitMQ, managed PostgreSQL, generated broker credential, `checksPass` auto deploy.
- `Dockerfile` — production build combines React assets and ASP.NET API.
- `src/Replay.Api/Program.cs` — same-origin static serving, Render PostgreSQL URL parsing, broker port configuration, and bounded request rate.
- `src/Replay.Web/vite.config.ts` and `src/Replay.Web/src/App.tsx` — local dev proxy and relative API requests.
- `README.md` — local setup and Render CI/CD/deployment notes.

## Research
- Render Blueprint, service, database, networking, and disk fields were checked against current Render documentation.
- Render free service constraints and current pricing were checked against official Render documentation and pricing pages; supporting links are in the user-facing README and final response.

## Verification
- `dotnet build Replay.sln --configuration Release` — succeeded with zero warnings/errors after packaging and rate-limit changes.
- `npm ci` — succeeded, npm reported zero vulnerabilities; `npm run build` succeeded.
- Ruby's YAML parser accepted `docker-compose.yml`, `render.yaml`, and `.github/workflows/build.yml`.
- GitHub Actions run `49513388901` — passed frontend audit/build, backend restore/build, Compose config validation, and production Docker image build.
- A Render Blueprint (`exs-dcggvu0473hc73aa6edg`) was created in the user-confirmed `AirLine Project` workspace and its first sync was planned. Planning failed with `need_payment_info` for the web service, RabbitMQ service, and Postgres database. The Blueprint reports `resources: []`; no cloud resources were created or billed.

## Limits and human review
- Docker is not installed in this environment, so container runtime and service-to-service behavior cannot be executed locally. Follow-up integration automation is described in `docs/02-verify/RuntimeVerification.md`; it still needs a passing Docker-enabled CI run after the latest changes.
- The user confirmed the `AirLine Project` workspace for planning. The Render account needs payment information before the resource plan can be generated.
- The public repository and Git remote were subsequently created. GitHub CLI authentication is currently invalid in this environment, so this working-tree update cannot be pushed until credentials are restored.
- Render plan application could incur the estimated ongoing monthly charges. The deployment plan must be reviewed and approved before creation.
- Public demo state is shared across visitors. Rate limiting and synthetic data reduce risk but do not constitute production-grade abuse protection or multi-tenant isolation.
