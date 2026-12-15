# REPLAY project instructions

## Project stage
Increment 0 planning is complete. The human approved implementation and creation of a public GitHub repository named `replay` on 2026-12-15. The initial implementation is an educational MVP, not production-ready infrastructure.

## Requirements approval gate
Follow the approved initial scope and record decisions. Do not expand into hosted or production fault injection without separate approval.

## Architecture constraints
- Prefer a simple application boundary; do not introduce microservices without a specific, approved need.
- Keep development and demonstration infrastructure locally reproducible with Docker Compose.
- Use synthetic data only. Never use confidential employer information, production data, secrets, or proprietary incident details.
- Keep failure injection local, bounded, reversible, and explicit. No production targets.
- Record assumptions, trade-offs, and unverified claims in project documentation.

## Security and privacy
- Default to local-only access and least privilege.
- The Compose-only `Replay__DisableRateLimit` override is allowed only because all published ports bind to loopback; never copy it to a hosted environment.
- Any hosted demo must protect scenario endpoints and the SignalR hub. A restricted shared demo is permitted only when its shared state and reset behavior are disclosed; it is not per-learner isolation and must not contain personal or confidential data.
- Bound generated workload, runtime, and resource consumption; provide stop/reset behavior.
- Do not include credentials in source, logs, traces, screenshots, or examples.
- Treat logs and telemetry as potentially sensitive; use synthetic payloads and document retention/reset behavior.
- Reassess security before any hosted or multi-user mode.

## Collaboration and release
- Do not commit or push without explicit approval.
- Do not describe estimates, targets, or hypotheses as measured facts.
- Do not claim benchmark results without reproducible parameters and evidence.
