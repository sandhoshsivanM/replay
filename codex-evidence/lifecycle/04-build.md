# Lifecycle evidence 04 — Build

- **Task:** Implement the four REPLAY scenarios, UI, telemetry, local container setup, and CI integration coverage.
- **Actual model:** Codex based on GPT-6, as exposed in the session instructions.
- **Reasoning effort:** Not exposed in session metadata; not asserted.
- **Status:** Application and verification changes are implemented in the working tree.
- **Artifacts:** `src/Replay.Api/Program.cs`, `src/Replay.Web/src/App.tsx`, `tests/integration/scenarios.test.mjs`, `.github/workflows/build.yml`.
- **Decisions:** Rabbit failure dead-letters after one retry; healthy mode can replay at most 20 dead letters; browser-session samples can be exported as JSON.
- **Limitations:** Changes have not been pushed in this evidence record; UI browser automation is not included.
- **Human review:** Inspect user-facing workflow and copy before hackathon submission.
