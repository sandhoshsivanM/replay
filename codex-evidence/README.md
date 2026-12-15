# REPLAY evidence index

## Eight-stage lifecycle record

The following is a proposed, generic software lifecycle mapping. The official challenge page (read 2026-12-15) says projects must cover "all eight lifecycle stages from Understand to Automate". It names only those two, and the last stage here is "Reflect", not "Automate". **The mapping below is unverified.** Confirm the six middle labels against the workshop material before claiming rubric compliance.

| Stage | Evidence | Current status |
| --- | --- | --- |
| Understand | [01-understand](lifecycle/01-understand.md) | Artifacts written; user research open |
| Define | [02-define](lifecycle/02-define.md) | MVP captured; rubric mapping open |
| Design | [03-design](lifecycle/03-design.md) | Architecture decisions recorded |
| Build | [04-build](lifecycle/04-build.md) | Implemented in current source tree |
| Verify | [05-verify](lifecycle/05-verify.md) | xUnit and all Playwright scenarios passed in CI run 49523254266 |
| Review | [06-review](lifecycle/06-review.md) | Static review; independent security review open |
| Release | [07-release](lifecycle/07-release.md) | Commit 19ec4fc passed CI. Render deployment and hosted verification completed later in 007 (not by Codex) |
| Reflect | [08-reflect](lifecycle/08-reflect.md) | Remaining submission gaps recorded |

## Other records

- [001 — Understand](001-understand.md)
- [002 — Build](002-build.md)
- [003 — CI/CD and Render](003-cicd-render.md)
- [04 — Verification and audit follow-up](004-verification.md)
- [05 — Runnable release and demo handoff](005-release-materials.md)
- [06 — Free cloud deployment preparation](006-free-cloud-deployment.md)
- [007 — Hosted deployment and verification](007-hosted-verification.md) (done with Claude Code, not Codex; see disclosure)
- [008 — Final review and submission materials](008-final-submission.md) (done with Claude Code, not Codex; see disclosure)
- [009 — Independent review of v1.0.0](009-independent-review.md) (done with Claude Code, not Codex; see disclosure)

## Model and effort discipline

The current session identifies the model as Codex based on GPT-6. Reasoning effort is not exposed to this agent and is deliberately marked unknown. No alternative-model comparison or model-selection experiment was run, so none is claimed.
