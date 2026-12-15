# REPLAY — Success Criteria

These are proposed acceptance measures for an MVP, not observed results. Thresholds need human approval and usability validation.

## Product outcome measures

| Measure | Proposed target | Measurement method |
|---|---|---|
| Clean local setup | At least 8 of 10 first-time target users reach a healthy lab in 15 minutes or less on a declared supported machine. | Timed usability sessions; record machine/OS and failure points. |
| Scenario completion | At least 7 of 10 target users complete one guided scenario without facilitator intervention. | Observe task completion and assistance. |
| Learning transfer | At least 7 of 10 can name the failure evidence, explain the mitigation, and state one trade-off immediately after the exercise. | Short rubric-scored interview; publish rubric. |
| Reproducible reset | 10 consecutive reset-and-rerun cycles return to the documented baseline without manual database/broker repair. | Repeat on clean local environment; log defects. |
| Observable learning loop | Each released scenario shows baseline and post-change outcome plus relevant logs/metrics/traces or query plan. | Scenario acceptance checklist and human review. |
| Safety | No scenario can run an unbounded workload; all have an explicit stop/reset path and documented resource limits. | Code/config review and bounded execution review before release. |
| Documentation quality | A new contributor can start, run, reset, and stop the lab using the README without private instructions. | Clean-machine walkthrough. |

## Scenario-level measurements (provisional)
- **Idempotency:** duplicate request count vs. unique committed synthetic ledger effects; invariant: one logical operation produces one committed effect under the documented key/transaction rules.
- **RabbitMQ:** published, delivered, acknowledged, redelivered, and dead-lettered counts; state the configured delivery and retry semantics.
- **Database:** query plan and elapsed time for fixed synthetic data and declared environment; report repeated-run distribution, not a universal speedup claim.
- **Overload:** request throughput, latency percentiles, rejection/queue behavior, and resource use under a fixed bounded workload; define successful backpressure behavior before testing.

## Release gates
- All product targets above are reviewed and adjusted with human participants before treating them as commitments.
- No benchmark headline is published without workload, environment, repetitions, and limitations.
- Critical safety, data-leakage, or clean-install defects block release.
- Scenario instructions explain expected behavior, recovery, and trade-offs.

## Non-goals for success measurement
Do not claim production reliability improvement, incident reduction, certification, or job readiness from completion alone. These require separate longitudinal evidence.
