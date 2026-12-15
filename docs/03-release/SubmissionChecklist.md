# REPLAY submission checklist

The official requirements were read from https://www.geeksforgeeks.org/build-with-codex-access-code on 2026-12-15. They ask for a public GitHub repo with commit history and AGENTS.md, a Codex Evidence Pack covering the stages and models used, and a live URL or runnable release.

## Done and verified

- [x] Public GitHub repo with commit history and `AGENTS.md`: [sandhoshsivanM/replay](https://github.com/sandhoshsivanM/replay)
- [x] Live URL: https://replay-sdxa.onrender.com (restricted access code, shared privately)
- [x] Runnable release: local Docker Compose, see [RunnableRelease.md](RunnableRelease.md)
- [x] CI is green at `b201151`: .NET build, npm audit and build, Compose validation, Docker image, service-backed xUnit and Chromium tests
- [x] Hosted verification: xUnit 1/1 and Playwright 4/4 passed against the live app in [run 49564503647](https://github.com/sandhoshsivanM/replay/actions/runs/49564503647); manual API probe recorded in [HostedVerification.md](HostedVerification.md)
- [x] Unauthorized access to the API and SignalR returns 401; sign-out ends the session
- [x] Security review written: [FinalSecurityReview.md](FinalSecurityReview.md)
- [x] Demo script for the hosted app: [DemoScript.md](DemoScript.md)
- [x] Draft submission answers: [FinalSubmissionReport.md](FinalSubmissionReport.md)
- [x] No credentials in tracked files or git history

## Owner actions before submitting

- [ ] **Change the exposed credentials.** Reset the CloudAMQP password, update `Rabbit__Url` in Render, and revoke the Render API key used on 2026-12-15.
- [ ] Confirm in the browser that Neon shows the **Free** plan and CloudAMQP shows a free plan, with no payment method on any provider.
- [ ] **Confirm the eight lifecycle stage labels.** The official page names only "Understand" and "Automate". Get the six middle labels from the workshop material and fix the evidence mapping.
- [ ] Check that every Codex Evidence Pack entry credits only work actually done in Codex. Records 007, 008 and 009 describe work done with a different AI tool, and say so.
- [ ] Record the 3-minute demo video ([DemoScript.md](DemoScript.md)) and add its URL. **Not recorded yet.**
- [ ] Open the submission Google Form while signed in. It could not be read automatically (HTTP 401). Fill it in from [FinalSubmissionReport.md](FinalSubmissionReport.md).
- [x] Cold start measured: 23.5 s for the first request after 17 idle minutes ([HostedVerification.md](HostedVerification.md))
- [ ] Capture genuine screenshots (none exist yet), and check the browser console and mobile layout by hand.
- [ ] Optional: run an independent Codex review when the quota resets ([009](../../codex-evidence/009-independent-review.md) was done with Claude Code).
- [ ] After judging, rotate `Replay__DemoPassword`.

## Claims to keep qualified

- The query timings showed no consistent index speedup on the hosted stack. Present them as observations only.
- The overload scenario is a bounded in-process simulation, not an HTTP load benchmark.
- The broker is LavinMQ (compatible with AMQP 0-9-1), not RabbitMQ.
- No learner study and no independent human security review has been done.
