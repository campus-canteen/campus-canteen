*[CampusCanteen](../../README.md) · README §12 · [all chapters](../../README.md#chapters)*

# 12. Sprint plan

Sprints are **one week** long and run back to back from **Thursday to Thursday**. The one exception is **Sprint 5, which lasts two weeks** because an exam week falls inside it.

- **Sprints 0–2 are set by the teacher.** Their requirements are binding, like the brief, and are summarised below.
- **From Sprint 3 the team plans its own sprints.** At the start of each sprint we pick work from the [brief backlog](#brief-backlog-not-yet-assigned-to-a-sprint) and add the sprint here with its goal, scope, owners and deliverables. A deliverable is ticked in its sprint's file as soon as its PR is merged on `main`, with the PR number and the date (from Sprint 9), so the file shows the sprint's progress day by day. The brief stays binding; how we reach it is our choice.
- **When a sprint changes our plan,** the rest of this README is updated in the same PR.
- **Calendar:** Sprints 0–5 start on 8 Oct 2026 + *N* weeks. From Sprint 6, after the two-week Sprint 5, Sprint *N* starts on 8 Oct 2026 + (*N* + 1) weeks. Each sprint ends when the next one starts.
- **Final presentation:** around **February 2027** (exact date to be announced). Sprints continue weekly until then; any break is recorded in the table below.

| Sprint | Topic | Start | End | Status |
| --- | --- | --- | --- | --- |
| 0 | Team, project choice, full plan in this README, private repository | Thu 8 Oct 2026 | Thu 15 Oct 2026 | Done |
| 1 | Domain, in-memory repositories, CRUD vertical slices | Thu 15 Oct 2026 | Thu 22 Oct 2026 | Done |
| 2 | CQRS, unit and integration tests, generated from our own Claude skills | Thu 22 Oct 2026 | Thu 29 Oct 2026 | Done |
| 3 | Orders, the two read slices, the hard rule proven, CI | Thu 29 Oct 2026 | Thu 5 Nov 2026 | Done |
| 4 | The AI module (baseline, SSA, the forecast log, the Evaluate tool) and the frontend in scope, tested, in CI and redesigned | Thu 5 Nov 2026 | Thu 12 Nov 2026 | Done |
| 5 | The UI overhaul for every role and for phones (D43), accounts and sign-in (D42), SSA tuned against the baseline, a per-dish forecast, schema migrations, sold-out demand counted, the hard-rule Postman demo, the counter staff's screens and published menus edited and deleted in the UI (both added 25 Nov) (two weeks: an exam week falls inside it) | Thu 12 Nov 2026 | Thu 26 Nov 2026 | Done |
| 6 | The move to .NET 11 and ML.NET 6 (D50, added 30 Nov by the teacher), students change an order, the UI after the teacher's feedback of 30 Nov (tables for records, charts for statistics, a WOW factor and CSV exports, D51; first of the open items), passwords shown on request with a confirm field and a staff rail that hides (added 1 Dec, before the items left), menus copied, the forecast's accuracy, reports over a period, dish descriptions and allergens (D49), the counter refreshing itself, then M1's items of 2 Dec: student sign-up with a verified university email (D53), each chart's form chosen by the viewer with pies (D54) and the sign-up code sent to a real inbox (D55, through Gmail's API since D56) | Thu 26 Nov 2026 | Thu 3 Dec 2026 | Done |
| 7 | The UI in Romanian, English and French (D57), forgot and change password (D58), counter staff undo a mark (D59), students hide dishes by allergen, an accessibility pass (WCAG 2.2 AA), the review; added 7 Dec: a limit on wrong sign-ins (D62), an order confirmation email (D63), a QR code on the ticket (D64), dish ratings (D65) | Thu 3 Dec 2026 | Thu 10 Dec 2026 | Done |
| 8 | Payments: a prepaid wallet or paid at the counter, topped up at the counter and by card in Stripe's test mode (D66, D67); a profile and the student's own data (D68); SYNTHETIC ratings in the seed, ratings beside the manager's dishes and forecast, an end-to-end test that rates a dish; every finding of the teacher's review of 10 Dec fixed (D69: HTTPS, frontend lint, dependency scanning, credentials, the docs split, tests and refactors); notifications (D70); the teammates' items added on 15 Dec: the student's spending, mutation testing (D71), the order rush under HTTP load (D72), all three merged by the teammates on 16 Dec; the presenting guide rewritten for Sprints 7 and 8 | Thu 10 Dec 2026 | Thu 17 Dec 2026 | Done |
| 9 | Order again and favourites, waste and leftovers in the reports, a forecast chosen on evidence (D73), email that does not expire (D74), staff sessions and an audit log, hosting the application (D75), shared development secrets (D76, added 20 Dec), the repository in an organization (D79, added 21 Dec), a denser desktop look (D80, added 29 Dec), a refined look and the card typed in the app (D81, added 30 Dec); three weeks, over the winter break | Thu 17 Dec 2026 | Thu 7 Jan 2027 | In progress |
| – | **Final presentation** | ~February 2027 | | |

### Each sprint

- [Sprint 0](../sprints/sprint-00.md)
- [Sprint 1](../sprints/sprint-01.md)
- [Sprint 2](../sprints/sprint-02.md)
- [Sprint 3](../sprints/sprint-03.md)
- [Sprint 4](../sprints/sprint-04.md)
- [Sprint 5](../sprints/sprint-05.md)
- [Sprint 6](../sprints/sprint-06.md)
- [Sprint 7](../sprints/sprint-07.md)
- [Sprint 8](../sprints/sprint-08.md)
- [Sprint 9](../sprints/sprint-09.md)

## Brief backlog not yet assigned to a sprint

The `v1.0.0` release and the rehearsed final demo (§18). We schedule them ourselves, a few per sprint, so that everything is done before the February presentation.
