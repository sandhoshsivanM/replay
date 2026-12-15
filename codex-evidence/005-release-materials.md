# Codex Evidence 005 — Runnable release and demo handoff

- **Task:** Prepare final local release instructions, a short demo outline, and a human submission checklist based on the latest passing CI evidence.
- **Actual model:** Codex based on GPT-6, as exposed in the session instructions.
- **Reasoning effort:** Not exposed in session metadata; not asserted.
- **Date:** 2026-12-15.

## Decisions

- Use Docker Compose as the current runnable local release; do not imply there is a public deployment.
- Keep the demo focused on the four tested scenarios and show actual outcomes without inventing benchmark results.
- Mark video recording, rubric mapping, and independent security review as human-owned tasks.

## Artifacts

- `docs/03-release/RunnableRelease.md`
- `docs/03-release/DemoScript.md`
- `docs/03-release/SubmissionChecklist.md`
- Root `README.md` handoff links

## Evidence and limitations

- The last full CI run before preparing these materials, [49524515371](https://github.com/sandhoshsivanM/replay/actions/runs/49524515371), passed backend/frontend builds, Docker image build, xUnit integration against Compose services, and the four Playwright flows.
- Docker Engine is unavailable locally; these instructions are grounded in the passing CI Compose run, not a local live walkthrough.
- No demo recording was created. The supplied challenge rubric was not available to validate lifecycle labels.

## Human review required

- Execute the release steps on a Docker-equipped machine and capture an actual demo.
- Confirm official lifecycle labels and whether Compose meets the submission portal's runnable-release requirements.
- Review any exported run samples before submission and perform a security review before public hosting.
