# REPLAY — Problem Statement

**Tagline:** Break systems before production does.
**Increment:** 0 — Understand
**Status:** Draft for human review; no implementation authorized.

## Problem
Backend developers often learn failure handling through production incidents, fragmented documentation, or toy examples that omit operational signals. That can leave a gap between knowing a pattern by name (idempotency, retries, indexing, backpressure) and being able to recognize its failure mode, observe it in a running workload, apply a remedy, and measure the result.

REPLAY proposes a locally reproducible learning environment in which a learner runs a real backend workload, triggers a bounded failure, inspects telemetry and data, changes an engineering control, and compares before/after outcomes. Initial learning topics are duplicate financial transactions, RabbitMQ consumer failure/recovery, slow database queries/indexing, and overload/backpressure.

This is a product hypothesis. The size and urgency of this learning gap, willingness to use a local lab, and preferred learning format require interviews and prototype validation.

## Target outcome
A backend developer can complete a scenario in a disposable local environment and explain:

1. what failed and how the failure was induced;
2. which evidence in logs, metrics, traces, or persisted state supports the diagnosis;
3. which change mitigates the failure and its trade-offs; and
4. how measurable outcomes changed under a repeatable workload.

## Scope of the problem
The initial scope is educational and non-production: a single-user or small-group local lab, a finite set of guided scenarios, bounded workloads, resettable data, and visible telemetry. This is not a production chaos platform, cloud control plane, generalized incident management system, or certification claim.

## Proposed value
- Practice failure analysis in a repeatable environment without risking real services or customer data.
- Connect backend code and data behavior to observability signals.
- Compare a baseline and a mitigation using declared workload parameters and measurements.
- Make the lab reproducible with Docker Compose and open-source project materials.

These are intended benefits, not validated outcomes.

## Constraints and principles
- Do not use confidential employer information, production data, or incident details without explicit rights and sanitization.
- Keep the environment locally reproducible and resource-bounded.
- Prefer a small application boundary over unnecessary microservices.
- Treat all simulated financial operations as synthetic and clearly labeled.
- Require explicit human approval of requirements before implementing features.
- Do not commit or push without approval.

## Working assumptions to validate
- A local Docker Compose environment is acceptable to the intended learner and their machine.
- The target audience can run Docker and follow .NET/React-oriented instructions.
- Learners value hands-on measurement more than a narrative-only incident exercise.
- The four scenarios are both understandable and valuable in an initial release.
- OpenTelemetry signals can be presented in a way that supports learning without overwhelming beginners.
- A useful first release can be delivered in 30 calendar days by the available team; staffing is currently unknown.

## Decision needed
Approve or revise target audience, scenario order, learner experience, and MVP boundaries before Increment 1 design or implementation.
