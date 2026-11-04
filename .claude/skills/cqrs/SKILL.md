---
name: cqrs
description: Builds or rewrites a CampusCanteen API use case as a CQRS command or query with a hand-written handler, a thin minimal-API endpoint and explicit DI registration, and keeps domain ids and cyclomatic complexity within the team's rules (D21, D22). Use for any work on a slice under src/CampusCanteen.Api/Features (a new slice, turning a CRUD slice into a command or query, adding a cross-aggregate rule) and for the domain changes those handlers need.
---

# cqrs: commands, queries and hand-written handlers

Every use case is a **command** (changes state) or a **query** (reads state). The endpoint only speaks HTTP; the handler runs the use case; the domain decides the rules. No mediator library.

## When to use

- Creating a slice, or changing one under `src/CampusCanteen.Api/Features/`.
- Converting the Sprint 1 slices: Create, Update, Delete, Publish become **commands**; GetById, GetAll, GetByDate become **queries**.
- Adding a rule that needs more than one aggregate or the clock (README §5).
- Domain changes a handler needs (ids, complexity, a decision that belongs in an aggregate).

Not for persistence (use `efcore-sqlite-repositories`) or tests (use `unit-testing` / `integration-testing`).

## Shared building blocks: create once if missing, then reuse

| File | Content |
| --- | --- |
| `src/CampusCanteen.Api/Common/Cqrs/ICommandHandler.cs` | `ICommandHandler<in TCommand, TResponse>` returning `Task<Result<TResponse>>` and `ICommandHandler<in TCommand>` returning `Task<Result>` (for commands with no body, e.g. delete). One method each: `HandleAsync(TCommand command, CancellationToken cancellationToken)` |
| `src/CampusCanteen.Api/Common/Cqrs/IQueryHandler.cs` | `IQueryHandler<in TQuery, TResponse>` returning `Task<Result<TResponse>>` |
| `src/CampusCanteen.Domain/Common/IUnitOfWork.cs` | `Task<Result> SaveChangesAsync(CancellationToken cancellationToken)`; failures are `Result` errors, never exceptions |
| `src/CampusCanteen.Infrastructure/InMemory/InMemoryUnitOfWork.cs` | Returns `Result.Success()` (the in-memory store saves at once); registered in `AddInfrastructure` |

## Slice layout and naming

```text
src/CampusCanteen.Api/Features/<Resource>/<Slice>/
  <Slice>Endpoint.cs    HTTP only: bind, build the command/query, call the handler, map the Result
  <Slice>Request.cs     HTTP contract: body, route or query values (kept from Sprint 1)
  <Slice>Command.cs     sealed record, the use case input; for reads: <Slice>Query.cs
  <Slice>Handler.cs     sealed class implementing ICommandHandler<...> or IQueryHandler<...>
  <Slice>Response.cs    output contract with a static From(...) factory (kept from Sprint 1)
src/CampusCanteen.Api/Features/<Resource>/<Resource>Handlers.cs
                        Add<Resource>Handlers(this IServiceCollection): one AddScoped per handler, by interface
```

- Names come from the slice: `PublishDailyMenuCommand`, `PublishDailyMenuHandler`. A command or query never contains HTTP types.
- Registration is explicit: `services.AddScoped<ICommandHandler<DeleteMenuItemCommand>, DeleteMenuItemHandler>();`. `Program.cs` calls each `Add<Resource>Handlers()`. No reflection scanning, no MediatR or other mediator package.
- There is no Validator class: value rules live in the domain factories; the handler adds only rules that need other aggregates or the clock.

## Rules

**Handlers**
1. A command handler, in this order:
   1. loads aggregates through repository interfaces;
   2. checks cross-aggregate and clock rules (`ExistsWithNameAsync`, `IsPastCutoff`, ...) **before** calling any domain method that changes an aggregate. The in-memory repositories hand out the live stored instance, so a change made before a rejected check would stay applied. A domain *factory* (`Create`, `Publish`) changes nothing stored and may run first, so its value errors win;
   3. calls the domain methods;
   4. calls the repository (`AddAsync`, `UpdateAsync`, `DeleteAsync`);
   5. calls `unitOfWork.SaveChangesAsync` **exactly once, last**, and returns its failure if it fails.

   When a handler grows past complexity 10, move the save step into a private `SaveAsync(aggregate, ct)`.

   Request-only validation that the domain can check without any stored data runs **first**, through a static `Can<Action>` on the root (`Order.CanPlace`), so a malformed request is a 400 whatever is stored (UC-04). The factory called later can then only fail on input the handler controls; read its `.Value` with a comment saying why.

   A command that must survive a lost race (only `PlaceOrder`, D1) runs its steps 2–5 in a private `Try<Action>Async`; on `Concurrency.Conflict` it calls `unitOfWork.Reset()` and runs it **once** more, then returns whatever the second attempt returns.
2. A query handler only reads: it never injects `IUnitOfWork` and never calls a domain method that changes state.
3. Expected failures (validation, not found, conflict, business rule) are returned as `Result` errors from `<Aggregate>Errors`. A handler never throws for them and never catches exceptions.
4. A handler returns the slice's response type, built with `<Slice>Response.From(...)`.
5. Time comes from the injected `CanteenClock` (canteen-local `Today`, `IsPastCutoff`, and the UTC instants `UtcNow`, `CutoffUtc`, `ToUtc` for the `Order` methods), never `DateTime.Now` (a hook rejects it). A handler that has `CanteenClock` does not inject `TimeProvider` as well.

**Endpoints**
6. An endpoint injects only its handler interface (plus `CancellationToken`). It never references a repository, `IUnitOfWork` or a domain method.
7. Its body is two statements: `var result = await handler.HandleAsync(request.ToCommand(), cancellationToken);` then `return result.IsSuccess ? TypedResults.<Success>(...) : result.Error.ToProblem();`. Mapping lives on the request (`ToCommand()`, `ToCommand(id)` for route ids, `ToQuery()`), so every endpoint stays at complexity 2. Creates return `TypedResults.CreatedAtRoute(result.Value, <GetById>Endpoint.Name, new { id = result.Value.Id })`; with no `GetById` for the resource (orders, D24), `TypedResults.Created((string?)null, result.Value)`, never a hand-written URL.
8. Routes, request and response contracts do not change: the Postman collection must stay green.

**Domain conventions the handlers rely on (teacher feedback on Sprint 1)**
9. **Ids (D21):** every entity creates its own id inside its factory with `Guid.CreateVersion7()`. No factory takes an id parameter and nothing outside `CampusCanteen.Domain` creates an entity id. `MenuItem.Create(name, category, price)` therefore has no id, and `MenuItemErrors.IdRequired` is removed.
10. **Complexity (D22):** no method above a cyclomatic complexity of **10**. `CodeMetricsConfig.txt` (`CA1502: 10`) makes the build fail above it. Keep methods small:
    - one shared helper for "create every child, stop at the first error", e.g. `Result<List<TChild>> CreateAll<TInput, TChild>(IEnumerable<TInput> inputs, Func<TInput, Result<TChild>> create)`, used by `DailyMenu.Publish`, `DailyMenu.Update` and `Order.Place`;
    - `DailyMenu.Update` split into private steps (validate shape, check nothing ordered is removed, plan entries, plan slots, apply), still all-or-nothing and still changing kept children in place;
    - a decision belongs in the aggregate, not the endpoint: `MenuItem.SetActive(bool? isActive)` (`null` keeps the current state).
11. A new error code goes into the aggregate's `<Aggregate>Errors` class, and into README §7 in the same change.

## Rules that move into handlers in Sprint 2 (README §5)

| Slice | Rule | Error · HTTP | Needs |
| --- | --- | --- | --- |
| CreateMenuItem, UpdateMenuItem | R12: name unique, trimmed, case-insensitive | `MenuItem.DuplicateName` · 409 | `IMenuItemRepository.ExistsWithNameAsync(name, excludingId, ct)` |
| DeleteMenuItem | R13: a dish on any daily menu cannot be deleted | `MenuItem.InUse` · 409 | `IDailyMenuRepository.IsMenuItemUsedAsync(menuItemId, ct)` |
| PublishDailyMenu, UpdateDailyMenu | R9: every dish exists and is active | `DailyMenu.UnknownMenuItem` · 422, `MenuItem.Inactive` · 422 | `IMenuItemRepository.GetByIdsAsync(ids, ct)` |
| UpdateDailyMenu, DeleteDailyMenu | R14: locked once the order cutoff of its date has passed | `DailyMenu.Locked` · 422 | `CanteenClock.IsPastCutoff(date)` using `Canteen:OrderCutoffLocal` |
| DeleteDailyMenu | R14: a menu with orders cannot be deleted | `DailyMenu.InUse` · 409 | `DailyMenu.HasOrders` (any reservation or booking) |

New repository methods are added to the interface **and** to the in-memory implementation in the same change, with the same error contract (D13).

A rule shared by two handlers of one resource (R9's "dish exists and is active", used by Publish and Update) is one static helper in `Features/<Resource>/Shared/`, not a copy in each handler. It leaves `Guid.Empty` ids to the domain, so `DailyMenu.MenuItemRequired` (400) still wins over `DailyMenu.UnknownMenuItem` (422) and the Postman collection keeps its codes.

## Example: one command slice, complete

```csharp
// DeleteMenuItemCommand.cs
namespace CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;

public sealed record DeleteMenuItemCommand(Guid Id);
```

```csharp
// DeleteMenuItemHandler.cs
public sealed class DeleteMenuItemHandler(
    IMenuItemRepository menuItems,
    IDailyMenuRepository dailyMenus,
    IUnitOfWork unitOfWork) : ICommandHandler<DeleteMenuItemCommand>
{
    public async Task<Result> HandleAsync(DeleteMenuItemCommand command, CancellationToken cancellationToken)
    {
        // R13: a dish that is on a menu can only be deactivated.
        if (await dailyMenus.IsMenuItemUsedAsync(command.Id, cancellationToken))
        {
            return MenuItemErrors.InUse;
        }

        var deleted = await menuItems.DeleteAsync(command.Id, cancellationToken);
        if (deleted.IsFailure)
        {
            return deleted.Error;
        }

        return await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
```

```csharp
// DeleteMenuItemEndpoint.cs
public static class DeleteMenuItemEndpoint
{
    public const string Name = "DeleteMenuItem";

    public static void Map(RouteGroupBuilder group) =>
        group.MapDelete("/{id:guid}", HandleAsync).WithName(Name);

    private static async Task<Results<NoContent, ProblemHttpResult>> HandleAsync(
        [AsParameters] DeleteMenuItemRequest request,
        ICommandHandler<DeleteMenuItemCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new DeleteMenuItemCommand(request.Id), cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }
}
```

A query has the same shape: `GetMenuItemByIdQuery(Guid Id)`, a `GetMenuItemByIdHandler : IQueryHandler<GetMenuItemByIdQuery, GetMenuItemByIdResponse>` that only calls `GetByIdAsync` and returns `GetMenuItemByIdResponse.From(item)`, and an endpoint that maps the result to `TypedResults.Ok`.

## Done when

- [ ] `dotnet build` passes with 0 warnings, including CA1502 (no method above 10).
- [ ] Every slice has a command or query and a handler; no endpoint references a repository or the domain.
- [ ] Every handler is registered in its `<Resource>Handlers.cs`; every query handler is free of `IUnitOfWork`.
- [ ] No `Guid.NewGuid()` left for entity ids; every entity id is created in its own factory with `Guid.CreateVersion7()`.
- [ ] The Postman collection still passes (`newman run …`, README §17).
- [ ] README updated in the same change: §5 (where each rule is enforced), §7 (new codes), §8 (layout).
- [ ] A `PROMPTS.md` entry for the run (Sprint 2).
