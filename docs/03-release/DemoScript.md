# REPLAY demo script

**Target length:** about 3 minutes  
**Setup:** Start the Docker Compose release and open the dashboard at `http://localhost:5173` before recording.

## 0:00–0:15 — Set the context

> “REPLAY is a local backend failure-simulation lab. It uses synthetic workloads to show how four common failure modes behave and how engineering mitigations change the measured outcomes.”

Show the dashboard's API status. State that this is a local demo and no production systems are targeted.

## 0:15–0:45 — Duplicate financial effects

Keep the same idempotency key. Run the experiment twice with the guard off and point to the ledger-effect count. Turn on the guard and run the same key twice again. Show that the second protected request is recognized and compare the baseline and mitigated samples.

Say only what the displayed run reports; do not call this production payment processing.

## 0:45–1:20 — RabbitMQ failure and recovery

Open **Consumer failure** and run once with the consumer marked unhealthy. Show the ready/dead-letter queue counts and the failure event if it appears. Turn the consumer healthy and run again to replay the dead-lettered message. Point out that replay is bounded to 20 messages per action.

## 1:20–1:55 — Database query and index

Open **Query bottleneck**. Run the prefix lookup with the index off and on. Compare the matching row counts and measured durations. Explain that the result is local to this environment and that the query planner may make different choices on another machine.

## 1:55–2:30 — Traffic overload and backpressure

Open **Traffic overload** and run the default burst with backpressure off. Enable backpressure and repeat. Compare accepted/rejected work and elapsed time. Explain the trade-off: rejected work is not completed work.

## 2:30–3:00 — Evidence and close

Show the session comparison and **Export JSON** control. Explain that results are session-local and contain the run response and conditions. Finish with:

> “The goal is to practice observing failure behavior and evaluating a mitigation before similar problems appear in production.”

## Recording checklist

- Start with a clean browser session and reset the lab.
- Keep the API status visible and wait for the RabbitMQ broker metrics to load before that scenario.
- Use the same inputs for baseline and mitigated measurements.
- Show actual displayed values; do not add unsourced speedup percentages or claim universal benchmark results.
- Avoid showing credentials, environment files, or personal data. The demo data should remain synthetic.
- If exporting results, include the JSON with the submission only after reviewing it for unintended content.
