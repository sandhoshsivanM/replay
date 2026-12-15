# REPLAY — 30-Day Feasibility Report

**Assessment:** Conditional. A narrow educational MVP is plausible in 30 days for an experienced, focused team; delivery of all four polished scenarios is high risk without known staffing, time allocation, and platform coverage. This is an estimate, not a commitment or benchmark.

## Scope scenarios

| Scenario | Core learning loop | Main implementation/validation uncertainty |
|---|---|---|
| Duplicate financial transactions | Retry/duplicate request, observe duplicate effects, introduce idempotency, compare ledger invariants and request outcomes. | Correct transactional boundary and idempotency-key semantics; synthetic-only data; avoid implying a full payment system. |
| RabbitMQ consumer failure/recovery | Stop/fail consumer, observe unacked/requeued or dead-letter behavior, restore consumer, inspect delivery and duplication. | Broker topology, retry policy, poison messages, ordering, and explaining at-least-once delivery. |
| Query bottleneck/indexing | Seed synthetic dataset, execute known slow query, inspect duration/plan, add an appropriate index, compare. | Results depend on machine, data size, PostgreSQL planner, warm/cold cache; avoid universal latency claims. |
| Overload/backpressure | Generate bounded traffic, observe queue/latency/rejections, apply concurrency/queue limits or load shedding, compare. | Resource safety and repeatability; workload tooling and thresholds must be conservative. |

## 30-day plan (proposed)

- **Days 1–4:** Validate audience and scope; decide scenario order; define learning outcomes, measurements, safety constraints, and acceptance criteria.
- **Days 5–8:** Architecture and interaction design; establish Compose topology and telemetry conventions; review threat model and resource limits.
- **Days 9–18:** Implement a thin end-to-end slice for one scenario, including reset, fault toggle, telemetry, and comparison. Keep app boundary simple.
- **Days 19–24:** Add remaining scenarios only if the slice is stable; prioritize scenario depth and common UX over breadth.
- **Days 25–28:** Documentation, accessibility, clean-machine reproducibility, bounded load checks, and security review.
- **Days 29–30:** User walkthroughs, fix critical blockers, publish an MVP release candidate if approval and quality gates are met.

## Staffing assumptions
Plan assumes at least one experienced .NET/backend engineer and one frontend/product/QA-capable contributor working substantially throughout the month, with architecture and security review available. A solo contributor, part-time team, unfamiliarity with the stack, or extensive polish makes all four scenarios unlikely. Staffing and available hours are unknown and must be confirmed.

## Technical fit and trade-offs
- .NET 10, ASP.NET Core, EF Core, PostgreSQL, RabbitMQ, React/TypeScript, SignalR, OpenTelemetry, and Docker Compose are coherent for a local integrated lab, but every dependency increases setup and support cost.
- Prefer a modular application with a worker process only where distinct lifecycle needs justify it. Avoid splitting scenarios into networked microservices by default.
- Keep the web UI and API simple; use SignalR only if live telemetry/status updates materially improve the learning loop.
- Instrument with OpenTelemetry and expose a small, purposeful dashboard. Avoid building a general observability product.
- Pin supported versions and document minimum machine requirements after measuring on target environments.

## Feasibility gates
1. Confirm team capacity, supported OS/CPU/Memory, and Docker availability.
2. Prototype one scenario with a clean setup and full reset; verify a learner can explain the telemetry.
3. Prove resource-bounded traffic and safe shutdown behavior.
4. Approve scenario definitions and measurements before implementing the other scenarios.
5. Reassess scope at day 8; drop a scenario rather than ship a misleading or unsafe lesson.
