# REPLAY — Risk Register

Initial qualitative assessment; owners and residual scores require team review. Likelihood/impact use Low, Medium, High.

| Risk | Likelihood | Impact | Mitigation / control | Owner / status |
|---|---|---|---|---|
| Scope exceeds 30-day capacity | High | High | Validate staffing; vertical slice first; day-8 scope gate; scenario cut line. | TBD / Open |
| Local environment is too heavy or unreliable | Medium | High | Measure clean setup on supported machines; pin images; health checks; resource budgets; teardown/reset path. | TBD / Open |
| Failure controls escape the lab or affect host/other services | Low–Medium | High | No host/production targets; bind only required ports; bounded workload; explicit stop/reset; review Compose networking and privileges. | TBD / Open |
| Traffic/load scenario exhausts CPU, memory, disk, or destabilizes machine | Medium | High | Hard concurrency and duration caps; default small workload; cancellation and cleanup; test on constrained hardware. | TBD / Open |
| Misleading results from nondeterministic performance tests | High | Medium | State workload parameters; repeat runs; report environment; compare relative outcome and query plan, not universal claims. | TBD / Open |
| Financial scenario is mistaken for payment-grade behavior | Low–Medium | High | Synthetic labels; no external payment integrations; explicit scope and invariants; review transaction semantics. | TBD / Open |
| Retry/recovery lesson teaches unsafe semantics | Medium | High | Explain at-least-once, duplicates, poison messages, retry limits and DLQ; expert review of scenario outcomes. | TBD / Open |
| Telemetry overwhelms learners or leaks data | Medium | Medium–High | Use synthetic data; avoid secrets/PII; choose minimal signals; define retention/reset; sanitize logs. | TBD / Open |
| Dependency vulnerabilities or insecure defaults | Medium | High | Pin and review images/packages; non-root containers where feasible; local-only defaults; update process and security review. | TBD / Open |
| Cross-origin/SignalR or API surface is exposed unintentionally | Medium | High | Bind local interfaces deliberately; restrictive CORS; no unauthenticated remote deployment in MVP; document local trust boundary. | TBD / Open |
| Licensing/IP issue in scenarios or assets | Low–Medium | Medium | Use original synthetic examples; review licenses and attribution; no copied proprietary incidents or employer information. | TBD / Open |
| Accessibility or OS compatibility blocks users | Medium | Medium | Keyboard/accessibility review; identify supported OS early; document known limitations; user walkthroughs. | TBD / Open |
| Competitor overlap weakens differentiation | Medium | Medium | Hands-on comparison and interviews before positioning claims; focus on validated learning gap. | TBD / Open |
| Open-source maintenance burden exceeds capacity | Medium | Medium | Keep dependencies and architecture modest; contribution guide; issue templates; document support boundaries. | TBD / Open |

## Security and privacy baseline
MVP should run with synthetic data, local-only access by default, no external credentials, no production targets, and bounded resources. Treat telemetry and logs as potentially sensitive even in a lab. Do not include personal or confidential employer data. A hosted multi-user mode would require separate threat modeling, authentication/authorization, tenant isolation, abuse controls, data retention decisions, and operational ownership; it is out of current scope.
