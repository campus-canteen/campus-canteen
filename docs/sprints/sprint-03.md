*[CampusCanteen](../../README.md) · [README §12, Sprint plan](../readme/12-sprints.md) · Sprint 3*

# Sprint 3: Orders, reads and proofs

*Planned as we went (the team took the next items from the backlog and wrote this section at the sprint's end).*

**Goal:** the whole student order lifecycle and the two remaining read slices, with the hard rule proven under load and every PR checked by CI.

**Scope delivered:**

| Area | What | PRs · decisions |
| --- | --- | --- |
| Orders | `PlaceOrder`, then `CancelOrder`, `MarkPickedUp`, `MarkNoShow` and the one retry after a lost race; review fixes: the request is validated first (`Order.CanPlace`), no dead `Location` header, coverage back to 100 %, the Postman order folder rebuilt | #35, #36, #37 · D24 |
| Reads | `GetMyOrders` over `IStudentOrdersReader` (paged, newest first); `GetDailyReport` over `IDailyReportReader`, with the D6 demand rule as one query the forecast will reuse | #40, #41 · D27, D28 |
| Hard rule | Deterministic two-`DbContext` tests and a load test (20 students, 5 portions, 40 runs); the load test found a 500 under parallel load, fixed by turning SQLite connection pooling off; Spike B done | #42 · D29 |
| CI | `.github/workflows/ci.yml` (build, style, clock check, tests with the 100 % gate, Newman twice), a required check on `main` | #43, #44 |
| Skills | A *Context* section in every skill, the Sprint 1 → 2 parts removed, a new `postman-newman` skill and the collection brought up to it (14 missing error codes) | #38, #39 · D26 |
| Process | M1 may merge their own PRs; skills for the important work only, `PROMPTS.md` as the log of skill lessons, a `REVIEW.md` entry at every sprint end | #37, #38 · D25, D26 |

**Who:** as in §2: the order commands M3 (place, cancel) and M4 (pickup, no-show), `GetMyOrders` M1, `GetDailyReport` M4, the Postman collection M4, the hard-rule proof and Spike B M3 with M1, CI and the skills M1.

**Deliverables**

- [x] `PlaceOrder`, `CancelOrder`, `MarkPickedUp`, `MarkNoShow`, `GetMyOrders`, `GetDailyReport`, each with unit, integration and Postman tests
- [x] Hard rule proven: deterministic tests and a load test, repeated on two database setups (§9.3, steps 1 and 2)
- [x] CI on every PR, required on `main`
- [x] 350 tests, coverage 100 % (876/876 lines, 304/304 branches), Newman 308/308 twice on one database
- [x] Sprint-end `code-review` entry in `REVIEW.md`: 1 Critical, 1 Minor, both taken into Sprint 4
