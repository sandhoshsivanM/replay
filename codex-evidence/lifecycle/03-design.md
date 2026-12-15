# Lifecycle evidence 03 — Design

- **Task:** Choose an application boundary and local infrastructure for the learning lab.
- **Actual model:** Codex based on GPT-6, as exposed in the session instructions.
- **Reasoning effort:** Not exposed in session metadata; not asserted.
- **Status:** Implemented design is recorded; no alternate model evaluation was performed.
- **Artifacts:** `codex-evidence/002-build.md`, `docker-compose.yml`, `src/Replay.Api/`, `src/Replay.Web/`.
- **Decisions:** One ASP.NET Core API and React client with PostgreSQL and RabbitMQ in Compose; no unnecessary service split.
- **Limitations:** Scenario state is process-wide. Public multi-user operation is not a supported design.
- **Human review:** Review resource bounds, data lifecycle, and the intended teaching behavior for each injected fault.
