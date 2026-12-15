# REPLAY — Target Users and Personas

**Status:** Hypotheses, not validated personas. Validate through interviews and usability sessions.

## Primary: Backend developer building operational confidence

- **Context:** Early- to mid-career developer who writes APIs, database access, and asynchronous workers. May know common reliability terms but has limited safe practice diagnosing failure end to end.
- **Goals:** Understand how a failure appears in application behavior and telemetry; try a mitigation; explain its effect.
- **Pain points to validate:** Examples may be too simplified; production practice is risky; observability tooling may feel disconnected from code; tutorials often show the final fix without a measurable baseline.
- **Needs:** Guided but inspectable scenarios, clear reset, synthetic data, attainable local setup, before/after measurements, explanations of trade-offs.
- **Success signal:** Completes a scenario without facilitator help and can explain evidence and remedy.

## Secondary: Educator, bootcamp instructor, or engineering mentor

- **Context:** Teaches backend or reliability concepts to a cohort.
- **Goals:** Provide a repeatable exercise with observable outcomes and a common starting point.
- **Pain points to validate:** Setup variance, limited class time, difficulty assessing reasoning rather than memorization.
- **Needs:** One-command setup, reset, facilitator notes, learner-safe defaults, clear expected observations, and accessible teardown.
- **Success signal:** Can run the exercise with a small cohort within a class period and identify learner progress.

## Secondary: Junior SRE / platform engineer

- **Context:** New to operational ownership or transitioning from application development.
- **Goals:** Build familiarity with queues, databases, load behavior, and telemetry before participating in real incident response.
- **Pain points to validate:** Production stacks are complex; safe access is limited; internal game days take coordination.
- **Needs:** Realistic but deliberately bounded dependencies, reproducible failure controls, telemetry linked to a concrete hypothesis.
- **Success signal:** Correctly distinguishes symptoms from causes and selects a mitigation with understood trade-offs.

## Excluded from initial target
- Teams seeking a production-grade chaos control plane or production fault injection.
- Organizations seeking incident-response orchestration, on-call management, or compliance evidence.
- Learners who cannot run containers locally, unless a later hosted mode is separately designed and secured.

## Research plan
Conduct 8–12 discovery conversations across the three candidate groups (planning target, not completed research). Ask about last relevant learning experience, setup constraints, scenario relevance, and what evidence would prove learning. Test a clickable or paper flow before building. Do not treat this proposed sample as statistically representative.
