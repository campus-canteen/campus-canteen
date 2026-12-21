*[CampusCanteen](../../README.md) · README §2 · [all chapters](../../README.md#chapters)*

# 2. Team and responsibilities

18 slices in total: the 10 from the brief (9 business + 1 AI) and the 8 extra CRUD slices required by Sprint 1. Every member owns their slices **end to end** (endpoint, handler, domain rules, tests, Postman requests), plus **one cross-cutting area** and **one Claude skill** (Sprint 2). `M1`…`M5` are used as short names everywhere else in this README.

| Member | Role | Brief slices | CRUD slices (Sprint 1) | Cross-cutting ownership | Claude skill | Reviews PRs of |
| --- | --- | --- | --- | --- | --- | --- |
| **M1** · Iacob David-Gabriel (`@IntCommandNew`) | Tech lead & integrator | `CreateMenuItem`, `GetMyOrders` | `UpdateMenuItem`, `DeleteMenuItem` | Solution skeleton, `Result<T>`/`Error`, CQRS interfaces, Repository + UoW, `DbContext` & **migrations**, CI, releases | `efcore-sqlite-repositories` | M3 |
| **M2** · Bîlu Melora-Cristiana (`@melora28`) | Menu owner | `PublishDailyMenu`, `GetDailyMenu` | `UpdateDailyMenu`, `DeleteDailyMenu` | `DailyMenu` aggregate, portion stock, **pickup slots** & capacity, working-day calendar | `cqrs` | M4 |
| **M3** · Maftei Teodora (`@iLikeTortelini`) | Ordering & concurrency owner | `PlaceOrder`, `CancelOrder` | `GetDailyMenuById`, `GetDailyMenus` | `Order` aggregate, concurrency-token configuration, **hard-rule tests**, conflict → 409 mapping | `unit-testing` | M1 |
| **M4** · Isari Andrew (`@andrewisari`) | Fulfilment & reporting owner | `MarkPickedUp`, `MarkNoShow`, `GetDailyReport` | – | Order state machine transitions, read-side projections, **Postman collection** & Newman in CI | `integration-testing` | M5 |
| **M5** · Georgică Dănuț-Liviu (`@DanutGeorgica`) | AI/ML owner | `GetDemandForecast` | `GetMenuItemById`, `GetMenuItems` | `IDemandForecaster` port + fakes, **Seed / Evaluate** tools, evaluation section of this README | `code-review` | M2 |

Rules of thumb:

- **Review ring:** M1 ↔ M3, M2 → M4 → M5 → M2. Everyone reviews exactly one person and is reviewed by exactly one person; since D77 a review is optional, and the ring says whom to ask; from the move to the organization (D79) one approval from the ring is required again (M1 and M5 may bypass).
- **Bus factor 2:** the reviewer of a slice must be able to take it over if the owner is unavailable.
- **M1 owns migrations:** nobody else adds a migration; you open an issue with the model change and M1 generates it. This avoids the classic five-people-five-migrations merge conflict.
- **M5 does not wait for real data:** the synthetic seed lets the AI stream run in parallel with the business slices.
