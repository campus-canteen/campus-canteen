*[CampusCanteen](../../README.md) · [README §12, Sprint plan](../readme/12-sprints.md) · Sprint 4*

# Sprint 4: The AI module and the frontend

*Planned at the end of Sprint 3 and written up at its end (the work outgrew the plan: SSA and the evaluation came forward from Sprint 5).*

**Goal:** the brief's AI module end to end, `GetDemandForecast` with SSA, its baseline fallback, the forecast log and the evaluation against "the same weekday last week", on a **SYNTHETIC** history; the Sprint 3 review's findings fixed; and the frontend (#45) part of the project (D30): working against the API, tested and built in CI.

**Scope delivered:**

| Area | What | PRs · decisions |
| --- | --- | --- |
| Review fixes | Sprint 3's findings: a `Version` token on `Order`, one base class for the test hosts | #46 |
| AI module | Spike A; the `ml-forecasting` skill; `CampusCanteen.Forecasting`; `GetDemandForecast` on both routes with the forecast log; SSA fitted on fresh data in every request, with Intel OpenMP from NuGet so it runs on Linux; the Evaluate tool and run 1 (SSA 39.5 vs baseline 17.4 MAE, so the baseline is served) | #52, #53, #55, #62, #63 · D35, D36, D37, D38, D40 |
| SYNTHETIC history | The Seed tool through the domain; each pickup window later sized from its planned orders | #54, #60 |
| Frontend | In scope and walked through, its problems fixed; settings from the API (cutoff, today, pickup windows) and the unread R11 flag removed; Angular 22; Vitest and current defaults; the forecast panel; `angular-frontend` and `frontend-testing` skills; then the design review's usability fixes and a design of its own with the `frontend-design` skill (the meal ticket, bundled fonts, the report's own date, the forecast in the publish panel, keyboard focus) | #45, #47, #48, #49, #50, #58, #61, this PR · D3, D4, D30–D33, D41 |
| CI | A frontend job, run in the Playwright image; short artifact lifetimes; end-to-end runs delete their database | #51, #57, #59 · D34, D39 |
| Docs and skills | An ADR for every decision, the PlaceOrder guide folded into UC-04, stale docs fixed; Anthropic's `frontend-design` skill and a first UI critique; this sprint's review | #56, #64, this PR |

**Who:** as in §2: the forecasting port, Spike A, the Seed tool, `GetDemandForecast`, SSA and the Evaluate tool M5; `WorkingDayCalendar` M2; the series source, the review fixes, the skills and the ADRs M1; the forecast's Postman requests M4; the frontend M3 (#45), its fixes, the forecast panel and CI M1.

**Deliverables**

- [x] Both Sprint 3 review findings fixed, their *Resolution* rows filled
- [x] Spike A answered in §16 (D35); the `ml-forecasting` skill; the Train tool dropped (D36)
- [x] `GetDemandForecast` on both routes, one `ForecastLogs` row per request; the SSA forecaster (D36, D35, D40); the Evaluate tool and run 1 in §10.6
- [x] Seed tool: a reproducible SYNTHETIC history, pickup windows sized from the plan
- [x] Frontend in scope (D30): settings from the API (D31, D3), Angular 22 (D32), Vitest (D33), the forecast panel, two skills, 82 specs and 3 end-to-end tests, built in CI in the Playwright image (D39), artifacts kept briefly (D34)
- [x] An ADR for each decision, linked from §15
- [x] Anthropic's `frontend-design` skill installed and a first UI critique
- [x] The critique's usability findings fixed and the UI redesigned with that skill (D41): the meal ticket, bundled fonts, the report's own date, the forecast in the publish panel, one picture per dish, keyboard focus; 92 specs and 3/3 end to end; screenshots before and after
- [x] Sprint-end `code-review` entry in `REVIEW.md`: 0 Critical, 0 Major, 1 Minor, fixed in the same PR
- [x] Re-review after the redesign (the sprint was reopened for it): 0 Critical, 0 Major, 1 Minor (the meal ticket's chosen-window block had no spec), fixed in the same PR
- [x] 415 tests, coverage 100 % (1096/1096, 360/360), Newman 127/337 twice, 94 specs, 3/3 end to end
