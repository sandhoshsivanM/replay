# REPLAY submission checklist

## Ready in the repository

- [x] Public GitHub source: [sandhoshsivanM/replay](https://github.com/sandhoshsivanM/replay)
- [x] CI builds .NET, audits/builds the frontend, validates Compose, builds the Docker image, and runs service-backed xUnit and Chromium tests.
- [x] The four backend scenarios and four browser flows pass in [GitHub Actions run 49524515371](https://github.com/sandhoshsivanM/replay/actions/runs/49524515371).
- [x] Local runnable release instructions: [RunnableRelease.md](RunnableRelease.md)
- [x] Short demo script and recording checklist: [DemoScript.md](DemoScript.md)
- [x] Eight proposed lifecycle evidence records: [evidence index](../../codex-evidence/README.md)

## Human review before submission

- [ ] Confirm the eight lifecycle labels against the official challenge stages and judging rubric.
- [ ] Review the demo script, then record the actual running app. No video has been recorded by this workflow.
- [ ] Review the exported sample data and screenshots before attaching them.
- [ ] Complete an independent security review before presenting any public deployment.
- [ ] Confirm whether the submission form accepts Docker Compose as the runnable release, as stated in the supplied audit.
- [ ] If a live URL is required, resolve Render billing, security, and state isolation; review the actual resource plan and costs before provisioning.

## Claims to keep qualified

- CI proves the tested scenarios pass under the current Compose test environment. It does not certify production readiness or a public hosted service.
- Query and load measurements are environment-specific observations, not universal benchmarks.
- No learner study, independent security review, manual cross-browser review, or live public deployment is recorded.
