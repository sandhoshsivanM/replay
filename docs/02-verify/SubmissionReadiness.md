# Hackathon submission readiness

## Verified in this working session

- .NET 10 Release build completed with zero warnings and zero errors.
- React/TypeScript production build completed.
- xUnit API integration test project builds with the solution and the four backend scenarios passed against Compose services in GitHub Actions.
- Git whitespace check completed without reported issues before the latest docs-only updates.
- A serial xUnit Compose-backed integration test covers idempotency, indexed query mode, backpressure, and RabbitMQ dead-letter replay; it is wired into GitHub Actions.
- Playwright browser tests now cover the four learner flows in Chromium and are wired into the same CI job.
- The UI now retains comparison samples in browser session storage and can export the current scenario samples as JSON.

## Still unverified or blocked

- Docker Engine is unavailable on this workstation; an earlier black-box integration test timed out waiting for the local API. A passing GitHub Actions run on the new workflow commit is required.
- Playwright ran against Chromium in GitHub Actions and exposed three browser-flow failures after one scenario passed; corrections are in the current working tree, pending push and a clean CI rerun.
- The public GitHub repo now contains commits `c628352` and `fec3492`; the newest correction set still needs to be pushed and verified.
- Render planning failed with `need_payment_info`; no cloud resources exist and there is no live deployment URL.
- A public hosted deployment is also gated on security work because controls can reset shared, process-wide state without authentication.
- The official eight lifecycle labels and challenge judging rubric were not present in the supplied materials. The accompanying lifecycle records are a proposed mapping and require human validation.
- No learner interviews, competitor trials, learning efficacy study, or independent security review are claimed.

## Evidence policy

Keep this report tied to observed outputs. Replace “unverified” only after the relevant test or review has actually completed. Do not publish synthetic timing data as a universal benchmark; keep run parameters, machine context, and JSON samples with any comparison shown in the demo.
