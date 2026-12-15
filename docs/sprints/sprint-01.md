*[CampusCanteen](../../README.md) · [README §12, Sprint plan](../readme/12-sprints.md) · Sprint 1*

# Sprint 1: Domain, in-memory repositories, CRUD slices

**Teacher's requirements (summary)**

1. **Domain.** Implement the domain classes and their relationships. Entities have identity (`Guid Id`); value objects are immutable `record`s. At least one one-to-many and one many-to-many relationship (through a join entity). State stays valid from the inside: validate in constructors and methods, `private set`, never expose a mutable collection (`IReadOnlyList<T>`). The domain lives in `Domain/<Aggregate>/` and does not depend on ASP.NET.
2. **Repositories** for two resources. One interface per resource, next to its domain class, with `Add`, `GetById`, `GetAll`, `Update`, `Delete`. Implemented in `Infrastructure/` with an in-memory `ConcurrentDictionary<Guid, T>` (no EF Core, no files) and registered as **Singleton**. A missing item must not crash the app (null or a result type, used consistently); a duplicate `Id` is rejected; `GetAll` returns a snapshot.
3. **Vertical slices** for the CRUD operations, one folder per use case with its own request, response and route; a `<Resource>Endpoints.cs` with `MapGroup` calls each slice's `Map`. Endpoints depend on the repository interface, never on the in-memory class. No business rules in endpoints. `TypedResults` with 201 + `Location`, 200, 204, 400, 404.
4. **Deliver:** the Git repository link; a Postman collection with **at least 3 requests per slice** (happy path, 404 or 400, one more edge case); 3 lines in the README on how to run the API and import the collection ([§17](../readme/17-getting-started.md)).

**How it maps to our plan**

- The two resources are **MenuItems** and **DailyMenus**. `CreateMenuItem` and `PublishDailyMenu` are the *Create* slices; the other 8 CRUD slices are new.
- Relationships: see [§4](../readme/04-domain-model.md#relationships-sprint-1-requirement). All three aggregates are modelled this sprint, including `Order`, even though it has no repository yet.
- A missing item is `Result<T>` with `NotFound` everywhere; repository interfaces are `async` already (see §8.1), so Sprint 2 changes no slice.
- Rules that fit inside one aggregate (R9 shape and stock, R12 name and price, `PickupWindow`/`Price` validation, R14 "not below what is ordered") go into the domain now; "one menu per date" is enforced by the repository. Rules that need other aggregates or the clock policy (R9 inactive items, R12 unique name, R13, R14 cutoff lock and "menu has orders") need handlers and arrive in Sprint 2.
- Every route is versioned under `/api/v1` (D17).
- `GetDailyMenu` (by date, a brief slice) was built in this sprint too, since it shares everything with the CRUD slices.

**Who does what (proposal)**

| Member | Work |
| --- | --- |
| M1 | Solution skeleton and projects, `Result<T>`/`Error`, `MenuItem` + `Price`, `IMenuItemRepository` + in-memory implementation, `CreateMenuItem`, `UpdateMenuItem`, `DeleteMenuItem`, the 3 README lines |
| M2 | `DailyMenu`, `DailyMenuEntry`, `PickupSlot`, `PickupWindow`, `IDailyMenuRepository` + in-memory implementation, `PublishDailyMenu`, `UpdateDailyMenu`, `DeleteDailyMenu` |
| M3 | `Order`, `OrderLine`, `OrderStatus` and the state machine (domain only), `GetDailyMenuById`, `GetDailyMenus` |
| M4 | Postman collection structure and `local` environment, shared request conventions, collection-level checks on `ProblemDetails` |
| M5 | `GetMenuItemById`, `GetMenuItems`; starts Spike A ([§16](../readme/16-verify-before-building.md)) |

Every slice owner writes the ≥ 3 Postman requests for their own slices. The work is tracked as issues **#1–#19** in the `Sprint 1` milestone, each with its owner (assignee), reviewer, acceptance criteria and dependencies.

**Deliverables**

- [x] Repository link
- [x] Domain for the 3 aggregates with the required relationships
- [x] In-memory repositories for MenuItems and DailyMenus, Singleton in DI
- [x] 10 CRUD slices behind `MenuItemsEndpoints.cs` / `DailyMenusEndpoints.cs`
- [x] Postman collection, ≥ 3 requests per slice
- [x] 3 README lines: run the API, import the collection
