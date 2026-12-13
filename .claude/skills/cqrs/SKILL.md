---
name: cqrs
description: Builds or changes a CampusCanteen API use case as a CQRS command or query with a hand-written handler, a thin minimal-API endpoint and explicit DI registration, and keeps domain ids and cyclomatic complexity within the team's rules (D21, D22). Use for any work on a slice under src/CampusCanteen.Api/Features (a new command or query, a query over a read interface such as a report or a student's orders, a cross-aggregate or clock rule) and for the domain changes those handlers need.
---

# cqrs: commands, queries and hand-written handlers

Every use case is a **command** (changes state) or a **query** (reads state). The endpoint only speaks HTTP; the handler runs the use case; the domain decides the rules. No mediator library.

## Context (read this instead of exploring)

- **Stack:** .NET 11 minimal APIs (D50), every route under `/api/v1` (D17), vertical slices, hand-written CQRS. `dotnet build` treats warnings as errors and fails above complexity 10 (CA1502, D22).
- **Handler interfaces** (`src/CampusCanteen.Api/Common/Cqrs/`): `ICommandHandler<TCommand, TResponse>` → `Task<Result<TResponse>>`, `ICommandHandler<TCommand>` → `Task<Result>`, `IQueryHandler<TQuery, TResponse>` → `Task<Result<TResponse>>`; one method, `HandleAsync(x, cancellationToken)`.
- **Domain building blocks** (`src/CampusCanteen.Domain/Common/`): `Result`, `Result<T>` (an `Error` or a value converts implicitly; `.Value` on a failure throws), `Error` (+ `RetryAfter`, set with `with { RetryAfter = wait }` on a refusal that ends by itself, R30's `AccountErrors.TooManySignIns(wait)`), `Error` + `ErrorType`, `ConcurrencyErrors.Conflict`, `ResultList.CreateAll`, `IUnitOfWork` (`SaveChangesAsync`, `Reset`).
- **API helpers** (`src/CampusCanteen.Api/Common/`): `CanteenClock` (`Today`, `NowLocal` (to the second, for the UI's countdown), `IsPastCutoff(date)`, `UtcNow`, `CutoffUtc(date)`, `ToUtc(date, time)`, `TimeZoneId`, `OrderCutoffLocal`, `GetTimestamp()`/`ElapsedSince(ts)` for durations), `AiOptions` (`Ai:Provider`, `HistoryWorkingDays`, `HostLabel`), `Csv` (D51: `Write(header, rows)`, `Cell`, `ToUtf8WithBom`, `ContentType`; the rules of the frontend's `core/export/csv.ts`: BOM, RFC 4180, CRLF, a formula guard), `error.ToProblem()` in `ErrorHttpMapping.cs` (the only `ErrorType` → HTTP mapping; `Unauthorized` → 401 since D42, `TooManyRequests` → 429 and `Unavailable` → 503 since D53; `error.ToProblem(httpContext.Response)` also writes `Retry-After` from `Error.RetryAfter`, D62), `RequestErrors` (HTTP-layer codes, `Auth.SignInRequired` 401 and `Auth.Forbidden` 403 included), `CanteenOptions` (`MaxShareOfDishPercent`, R29, read through `IOptions<CanteenOptions>` by `PlaceOrder`, `UpdateOrder`, `SaveCart` and the five menu answers; `SignInFailuresPerEmail`, `SignInFailuresPerAddress`, `SignInLockMinutes`, R30, read by `SignInThrottle`); `Auth/` (D42): `AuthSetup.AddCanteenAuth()` (the HTTP-only cookie, 401/403 instead of redirects), `AccountClaims` (`ToPrincipal(id, role, securityStamp)`, `user.AccountId()`, `user.SecurityStamp()`, D58), `IdentityPasswordHasher`, `SignInThrottle` (R30, D62: `ISignInThrottle`, a singleton on `TimeProvider` kept in memory: `LockedFor(email, address)` the time left or `null`, `Failed(email, address)`, `Clear(email)`; a blank email counts for the address only, a `null` address is one shared count), `TotpCodes` (R17: `Verify(secret, code)`, `Current(secret)`, RFC 6238 on `TimeProvider`; a singleton a handler injects), `SessionCheck` (R18: the cookie's `OnValidatePrincipal`, every signed-in request checked against the stored account; since D58 also its security stamp, so a changed password, or a cookie with no stamp, ends the session), `RandomVerificationCodes` (`IVerificationCodeGenerator`, R24); `Email/` (D53, D55, D56): `EmailText` (D63: `Pick(language, en, ro, fr)`, the language every email takes, `ro` and `fr` else English; `Html(text)`, which encodes only `& < > " '` so a name a person typed adds no markup and Romanian and French letters stay letters), `EmailSetup.AddCanteenEmail()` (every adapter registered, `Email:Mode` (`Smtp` | `GmailApi` | `PickupFolder`) picks one when first asked for; `UsesPickupFolder(provider)`; `LogEmailSettings(provider)`, one startup line, never the password), `GmailApiEmailSender` (D56, what `http-live-mail` uses: `Email:Gmail` client id, secret and refresh token from user secrets; a kept access token from `TokenUri`, the message base64url in `raw` to `SendUri`, both plain `HttpClient` calls through the named client `gmail-api`; a refused token, a token answer that is not JSON, an error status, `HttpRequestException` or `TimeoutSeconds` is `Email.SendFailed`, a 401 drops the kept token), `SmtpEmailSender` (MailKit, for a relay that takes passwords: `Email:Smtp:Security` `StartTls` | `SslOnConnect` | `None`, `TimeoutSeconds` on the whole send; only `IsMailServerFailure(exception)` becomes `Email.SendFailed`, any other exception is a bug; the log names the step: connect, sign-in or send), `MimeMessageFactory` (text, plus HTML as `multipart/alternative` when `EmailMessage.HtmlBody` is set; `Auto-Submitted`, `Message-ID` on the sender's domain), `PickupFolderMailbox` (writes the text part as `.eml` files; `LatestCodeFor(to)`), `EmailOptions` (`Problems()`, every one named at startup by `EmailOptionsCheck`).
- **Resources today:** `MenuItems` (5 slices), `DailyMenus` (6; shared DTOs and `DishAvailability` in `Shared/`; `MenuEntryResponse.From(entry, sharePercent)` gives every menu answer each dish's `maxPerOrder`, R29), `Orders` (7 commands, `UpdateOrder` (R20), `UndoOrderMark` (R27) and `RateOrderDishes` (R31) among them; `PlaceOrder` emails the student a confirmation after its save, built by `PlaceOrder/OrderConfirmationEmail.Create(Confirmation)` in the request's optional `language` (D63; day and month names written out, no six-digit word in the subject); `Shared/OrderedDishes`, the dish check `PlaceOrder` and `UpdateOrder` share; payments (R32, R33, D66): `PlaceOrder`'s request takes an optional `payment` (`PlaceOrderCommand.Payment`, an init property, parsed by `Order.ParsePayment` after `CanPlace`), each line priced from its dish (`Priced`), a `Wallet` order's wallet read and checked (`ChoosePayerAsync`) before anything is reserved and charged in the same save; `UpdateOrder` prices new dishes in `CheckChangeAsync`, checks the extra in `CheckMoneyAsync` before anything moves and charges or refunds it in `SettleAsync`; `CancelOrder` refunds a `Wallet` order in full (`LoadPayingWalletAsync`, `PayingWallet.Refunded`); the order answers give `payment`, `total` and each line's `unitPrice`; the wallets go through `IWalletRepository`; the `GetMyOrders` query over `IStudentOrdersReader` and the counter's `GetDayOrders` (`GET /orders?date=`, CounterStaff, UC-19) over `IDayOrdersReader`; `RateOrderDishes` (`PUT /orders/{id}/ratings`, Student, 204, R31, D65) over `IOrderRepository` and `IDishRatingRepository`, the order never changed, a lost race on the (order, dish) index retried once; `GetMyOrders` gives each order `canRate` from `DishRating.IsOpen` and each line `liked`), `Carts` (D60, R28: `GetCart`, `GET /cart?date=`, and `SaveCart`, `PUT /cart` (the whole cart, 204; empty deletes it; a lost race on the (student, date) index retried once), both Student, over `ICartRepository`; `PlaceOrder` removes the day's cart in its save), `Reports` (`GetDailyReport` over `IDailyReportReader`, `GetPeriodReport` over `IPeriodReportReader`, both also over `ITakingsReader` for the day's `takings`, D66: `Shared/TakingsResponse` (`From(DayTakings)`, `Sum`), a day with none `DayTakings.None(date)`), `Wallets` (D66, R34: `GetMyWallet`, `GET /me/wallet?page=`, Student, over `IWalletHistoryReader`, paged by `CanteenOptions.WalletEntriesPageSize`, no wallet a balance of 0; `TopUpWallet`, `POST /wallets/top-ups`, CounterStaff, 201, and `PayOutWallet`, `POST /wallets/payouts`, CounterStaff, 200, both over `IAccountRepository` and `IWalletRepository`, the student found by `Shared/WalletStudent.FindAsync` (a non-student `Account.NotFound`), the counter's id from `user.AccountId()`, a lost race retried once; the counter's reference `counter:{guid}` is made in the handler, not an entity id), `Canteen` (`GetCanteenSettings`, a query over `CanteenClock` and `CanteenOptions` only, for the frontend: the cutoff, today and the time now, D31, and the default pickup windows, D3), `Forecast` (`GetDemandForecast` over `IDemandSeriesSource` and `IDemandForecaster`, on `/api/v1/menu/forecast` and the brief's `/api/menu/forecast`; `GetForecastAccuracy`, Manager-only at `/api/v1/menu/forecast/accuracy` with no brief alias (D52); its rules are in the `ml-forecasting` skill; and `GetForecastLog`, `GET /api/v1/forecast/logs?from=&to=`, Administrator, over `IForecastLogReader`: the log as a CSV download, mapped by `MapForecastLogEndpoints` on `/api/v1` only, D51). `Accounts` (since D53 `SendRegistrationCode` (it replaced `RegisterStudent`, whose route 20 is retired) (`POST /accounts/register/code`, 202, R23, R24: the email, built by `SignUpCodeEmail` in the request's optional `language` (`ro`, `fr`, else English, D57; every subject keeps the code as its own six digits for `PickupFolderMailbox`), sent before anything is saved, a renewal only after `ResendAfter`) and `VerifyRegistration` (`POST /accounts/register/verify`, 201, no sign-in; a refused code is saved, since a wrong one is counted), both over `Shared/StudentSignUpOptions` (`Accounts:StudentEmailDomains`, `Accounts:Verification`, `ToPolicy()`); `SeedAccounts`, a handler run once at startup by `SeedAccountsStartup` on `Accounts:Seed`; the administrator's `GetStaffAccounts`, `CreateStaffAccount`, `UpdateStaffAccount` under `/accounts/staff`, R18, and `ResetStaffPassword` (`PUT /accounts/staff/{id}/password`, 204, R26); `ChangePassword` (`PUT /me/password`, every signed-in role, 204, R26: its endpoint, like `SignIn`'s, issues a new cookie after the handler succeeds); `SendPasswordResetCode` (`POST /accounts/password/reset/code`, open, R25: 202 with no body for every email of the right shape, a code only for a student, built by `PasswordResetCodeEmail`; a refused send or a lost save is still a success) and `ResetPassword` (`POST /accounts/password/reset`, open, 204, R25: an unknown email, a non-student and no reset all `Account.CodeWrong`); `Shared/CodeEmail` (how both code emails are written: `Words`, `Pick`, the minutes in each language) and `Shared/TypedCode` (`Matches(hasher, codeHash, typed)`, the check `VerifyRegistration` and `ResetPassword` share); `Shared/AccountResponse`, `Shared/StaffAccountResponse`, `Shared/SignedInAccount` (the response and the security stamp the endpoint puts in the cookie; the stamp never goes into a body, D58)) and `Auth` (`SignIn`, whose handler returns `SignedInAccount` and whose endpoint also issues the cookie after the handler succeeds, with the administrator's `code`, R17; `SignOut`, endpoint only, nothing stored changes; `GetMe`, the id from `user.AccountId()`), D42. **Who may call a route (B2, R16):** `Program.cs` requires a signed-in account on the `/api/v1` group and the brief's `/api` alias; open routes (register, the sign-up code's two routes, the password reset's two (R25), sign-in, sign-out, canteen settings, and the Development-only `Features/Dev/DevMailEndpoints`, route 34, mapped in `Program.cs` only in Development with the pickup folder, endpoint only) say `.AllowAnonymous()`; a slice for one role adds `.RequireAuthorization(Policies.Manager | Student | CounterStaff | Administrator)` in its `Map` (`Common/Auth/Policies.cs`); no policy = every signed-in role. `GetMyOrders` is `GET /api/v1/me/orders` (the `/me` group). Pickup slots in a response always go through `PickupSlotResponse.ListFrom` (time order). Each has `<Resource>Handlers.cs` (DI) and `<Resource>Endpoints.cs` (routes), called from `Program.cs`.
- **Aggregates:** `MenuItem` (+ `Price`; `Create(name, category, price, description, allergens)` makes an active dish, `SetActive` changes it; `Description` and `Allergens`, a `[Flags]` enum of the EU's 14 with `AllergenList` (`Ordered`, `All`, `IsFromList`, `Parse`, `Names`), R21, R22, D49), `DailyMenu` (+ `DailyMenuEntry` with `MaxPerOrder(sharePercent)`, `PickupSlot`, `PickupWindow`; `CheckShare(lines, sharePercent)`, R29, changes nothing and leaves a dish off the menu to the menu's own check), `Order` (+ `OrderLine`, `OrderStatus`), `Cart` (+ `CartLine`, a record kept as JSON; `CanSave`, `IsEmpty`, `Create`, `Replace`; R28, D60), `Wallet` in `Domain/Wallets/` (R33, D66: `Open(studentId)`, an append-only ledger of `WalletEntry` (`WalletEntryKind` `TopUp`, `Charge`, `Refund`, `Payout`; `Amount` signed; a unique `Reference`, an order's `order:{id}:{n}`), `Balance` their sum, `CanCharge`, `Charge`, `Refund` (never above `ChargedFor(orderId)`), `RefundAll`, `TopUp(amount, reference, byAccountId, now)` (only the sign: each way of paying in checks its own range), `PayOut`; `WalletErrors`, `IWalletRepository`; `TopUpRange` (`Counter` 1–500 RON, `Check(amount)`: a third decimal refused; D67's card range goes beside it); the read side `IWalletHistoryReader` (`WalletHistoryPage`, `WalletHistoryRow`) and `ITakingsReader` (`DayTakings`)), `Order`'s payment and prices (R32: `OrderPayment`, `NewOrder` for `Place(NewOrder)` (the five-argument `Place` is `AtCounter`), `NewOrderLine.UnitPrice` an init property, `OrderLine.UnitPrice`, `Order.Total`, `TotalAfter(lines)`, `ParsePayment`), `DishRating` in `Domain/Ratings/` (R31, D65: its own aggregate beside `Order`; `RatingDays` 7, `IsOpen(status, menuDate, today)`, `CanRate(ratings)` the request only, `Rate(order, existing, ratings, today, nowUtc)` changes the existing ones in place and returns the new ones; `NewDishRating(MenuItemId, bool? Liked)`, `DishRatingErrors`, `IDishRatingRepository`), `SoldOutRefusal` + `ISoldOutLog` in `Domain/DailyMenus/` (R19, D47: a record and a port, not an aggregate; written outside the unit of work), `Account` (+ `AccountRole`, `IPasswordHasher`; `Account.CanCreate` checks a request before its password is hashed; `CheckStudentDomain(email, domains)`, R23; `IsActive`, `TotpSecret` (administrators only), `IsStaffRole`, `ParseStaffRole`, `ChangeStaff(role, isActive)`; D58: `SecurityStamp`, `CheckPassword` (R15's length, the part of `CanCreate` a password change needs), `CheckEmail` (the email's part, R25), `SetPassword(hash)` (a new stamp), `ResetStaffPassword(hash)` (staff only, else `NotFound`)), `PendingRegistration` (R24, D53: `Start(NewRegistration, nowUtc, policy)`, `ResendAtUtc`, `CanRenew`, `Renew`, `Verify(codeMatches, now, policy)`, `ToAccount`; `VerificationPolicy`; `IPendingRegistrationRepository`, `IVerificationCodeGenerator`), `PendingPasswordReset` (R25, D58: `Start(accountId, codeHash, now, policy)`, `CanRenew`, `Renew`, `Verify`; `IPendingPasswordResetRepository`, by account, a missing one `Account.CodeWrong`); both use the internal `EmailedCode` (`CanRenew`, `Verify`, `EnsureUtc`), so an emailed code's rules are written once, and in `Domain/Common` the `IEmailSender` port (`EmailMessage`, `EmailErrors.SendFailed`); each folder has its `I<Aggregate>Repository` and `<Aggregate>Errors`.
- **Where the rules are:** README §5 (R1 to the latest: where each is enforced, which code), §6 (use cases, e.g. UC-04 for `PlaceOrder`), §7 (routes, error → HTTP), §8 (layout, how queries read), §15 (decisions).
- **Don't open:** `coverage/`, `bin/`, `obj/`, `postman/` (unless the slice's requests change).

## When to use

- Creating a slice, or changing one under `src/CampusCanteen.Api/Features/`.
- A query that needs a projection, not an aggregate (`GetDailyReport`, `GetMyOrders`): declare its read interface in the domain here; `efcore-sqlite-repositories` implements it.
- Adding a rule that needs more than one aggregate or the clock (README §5).
- Domain changes a handler needs (ids, complexity, a decision that belongs in an aggregate).

Not for persistence (use `efcore-sqlite-repositories`), tests (use `unit-testing` / `integration-testing`) or a review (use `code-review`).

## Building blocks: reuse, never recreate

Everything in *Context* exists. A new resource adds only its own `<Resource>Handlers.cs` and `<Resource>Endpoints.cs`, and one line for each in `Program.cs`.

## Slice layout and naming

```text
src/CampusCanteen.Api/Features/<Resource>/<Slice>/
  <Slice>Endpoint.cs    HTTP only: bind, build the command/query, call the handler, map the Result
  <Slice>Request.cs     HTTP contract: body, route or query values, plus ToCommand() / ToQuery()
  <Slice>Command.cs     sealed record, the use case input; for reads: <Slice>Query.cs
  <Slice>Handler.cs     sealed class implementing ICommandHandler<...> or IQueryHandler<...>
  <Slice>Response.cs    output contract with a static From(...) factory
src/CampusCanteen.Api/Features/<Resource>/<Resource>Handlers.cs
                        Add<Resource>Handlers(this IServiceCollection): one AddScoped per handler, by interface
```

- Names come from the slice: `PublishDailyMenuCommand`, `PublishDailyMenuHandler`. A command or query never contains HTTP types.
- A slice's name never contains `Request`, `Response` or `Endpoint` and never ends in `Command`, `Query` or `Handlers`: `tests/coverage.runsettings` excludes those patterns, and a handler whose name matches one drops out of the coverage report without a word (EV1's `RequestRegistrationCode` became `SendRegistrationCode`, `PROMPTS.md` 81).
- Registration is explicit: `services.AddScoped<ICommandHandler<DeleteMenuItemCommand>, DeleteMenuItemHandler>();`. `Program.cs` calls each `Add<Resource>Handlers()`. No reflection scanning, no MediatR or other mediator package.
- There is no Validator class: value rules live in the domain factories; the handler adds only rules that need other aggregates or the clock.

## Rules

**Handlers**
1. A command handler, in this order:
   1. loads aggregates through repository interfaces;
   2. checks cross-aggregate and clock rules (`ExistsWithNameAsync`, `IsPastCutoff`, `HasActiveOrderAsync`, ...) **before** calling any domain method that changes an aggregate, so a rejected request leaves every loaded aggregate as it was (the unit-test fakes hand out live instances and would show a half-made change). A domain *factory* (`Create`, `Publish`) changes nothing stored and may run first, so its value errors win;
   3. calls the domain methods;
   4. calls the repository (`AddAsync`, `UpdateAsync`, `DeleteAsync`);
   5. calls `unitOfWork.SaveChangesAsync` **exactly once, last**, and returns its failure if it fails. The one exception is a route whose rule says its answer must never change (R25's route 37, which must not say whether an account exists): there a failed send, add or save is still the success, and the handler's summary says so. An email that only reports what was saved (D63, `PlaceOrder`'s confirmation) is sent **after** the save, only when it succeeded, and its failure is not returned (the sender logs it).

   When a handler grows past complexity 10, move the save step into a private `SaveAsync(aggregate, ct)`.

   Request-only validation that the domain can check without any stored data runs **first**, through a static `Can<Action>` on the root (`Order.CanPlace`), so a malformed request is a 400 whatever is stored (UC-04). The factory called later can then only fail on input the handler controls; read its `.Value` with a comment saying why.

   A command that must survive a lost race (`PlaceOrder` and `UpdateOrder`, D1) runs its steps 2–5 in a private `Try<Action>Async`; on `Concurrency.Conflict` it calls `unitOfWork.Reset()` and runs it **once** more, then returns whatever the second attempt returns.
2. A query handler only reads: it never injects `IUnitOfWork` and never calls a domain method that changes state.
   - It depends on a repository (`GetByIdAsync`, `GetAllAsync`) or, for a projection, on a read interface declared in the domain next to the aggregate it reads (for example `IDailyReportReader`), returning plain records. Never `DbContext` (README §8): the handler stays unit-testable with a fake.
   - Filters and paging come from the query string through the request's `ToQuery()`; a value the query cannot use (`from` after `to`, `page` < 1) is a `Validation` error (400, README §7). An empty result is `200` with an empty list, never `404`.
3. Expected failures (validation, not found, conflict, business rule) are returned as `Result` errors from `<Aggregate>Errors`. A handler never throws for them and never catches exceptions.
4. A handler returns the slice's response type, built with `<Slice>Response.From(...)`.
5. Time comes from the injected `CanteenClock` (canteen-local `Today`, `IsPastCutoff`, and the UTC instants `UtcNow`, `CutoffUtc`, `ToUtc` for the `Order` methods), never `DateTime.Now` (a hook rejects it). A handler that has `CanteenClock` does not inject `TimeProvider` as well. **Read the clock once per attempt** (`var now = clock.UtcNow;` at the top of the flow) and pass that instant to every domain call that checks it: a handler that checks the cutoff, awaits reads, then calls a method that checks it again against a second `clock.UtcNow` can see the cutoff pass in between, after the other aggregate has already changed (`UpdateOrder` saved the menu's moved portions with the order unchanged, Sprint 6 review). A result discarded with `_ =` is allowed only when every input of that call was already checked with the same values, and the comment says which check.

**Endpoints**
6. An endpoint injects only its handler interface (plus `CancellationToken`). It never references a repository, `IUnitOfWork` or a domain method.
7. Its body is two statements: `var result = await handler.HandleAsync(request.ToCommand(), cancellationToken);` then `return result.IsSuccess ? TypedResults.<Success>(...) : result.Error.ToProblem();`. Mapping lives on the request (`ToCommand()`, `ToCommand(id)` for route ids, `ToQuery()`), so every endpoint stays at complexity 2. Creates return `TypedResults.CreatedAtRoute(result.Value, <GetById>Endpoint.Name, new { id = result.Value.Id })`; with no `GetById` for the resource (orders, D24), `TypedResults.Created((string?)null, result.Value)`, never a hand-written URL. A file download (`GetForecastLog`) returns `TypedResults.File(result.Value.ToBytes(), Csv.ContentType, result.Value.FileName)`: the response record holds the file name and the text, and its `From` builds the text with `Csv.Write`.
   - **The signed-in account (D42, R16):** a value that is the signed-in account (the student of `PlaceOrder`, `CancelOrder`, `GetMyOrders`) is never in the route or body: the endpoint also takes `ClaimsPrincipal user` and calls `request.ToCommand(user.AccountId())`, still two statements. A handler that acts on a student's own data returns the aggregate's `NotFound` for someone else's (another student's order is `Order.NotFound`, never 403), checked right after loading it.
   - Every new route gets its access in the same change: a role policy in its `Map`, or `.AllowAnonymous()` with a reason, and a row in README §7 *Who may call it* and in `RouteAuthorizationTests`.
   - **The two exceptions (D42):** an endpoint that must change the HTTP response itself after the handler succeeds (`SignIn` issues the cookie with `httpContext.SignInAsync`) returns the failure first, then does that one thing, then returns the success, still at complexity 2. An endpoint with no use case behind it (`SignOut`: nothing stored changes) has no handler and says why in its summary.
   - **A list element in a request body is a `readonly record struct`** (`MenuEntryRequest`, `SaveCartLineRequest`): a `null` element then fails JSON binding (400 `Request.Malformed`); as a class it reaches `ToCommand` as a null reference, a 500.
   - A handler method whose only parameter is `HttpContext` binds as a `RequestDelegate` and its typed result is dropped (analyzer **ASP0016**, a build error here): map it as `(Delegate)HandleAsync`, with a comment.
8. A route, request or response changes only together with README §7 and that slice's Postman requests; a new slice gets its Postman requests in the same change (≥ 3, and one for every error code it returns).

**Domain conventions the handlers rely on (teacher feedback on Sprint 1)**
9. **Ids (D21):** every entity creates its own id inside its factory with `Guid.CreateVersion7()`. No factory takes an id parameter and nothing outside `CampusCanteen.Domain` creates an entity id. `MenuItem.Create(name, category, price)` therefore has no id parameter.
10. **Complexity (D22):** no method above a cyclomatic complexity of **10**. `CodeMetricsConfig.txt` (`CA1502: 10`) makes the build fail above it. Keep methods small:
    - one shared helper for "create every child, stop at the first error", e.g. `Result<List<TChild>> CreateAll<TInput, TChild>(IEnumerable<TInput> inputs, Func<TInput, Result<TChild>> create)`, used by `DailyMenu.Publish`, `DailyMenu.Update` and `Order.Place`;
    - `DailyMenu.Update` split into private steps (validate shape, check nothing ordered is removed, plan entries, plan slots, apply), still all-or-nothing and still changing kept children in place;
    - a decision belongs in the aggregate, not the endpoint: `MenuItem.SetActive(bool? isActive)` (`null` keeps the current state).
11. A new error code goes into the aggregate's `<Aggregate>Errors` class, and into README §7 in the same change.
12. **Shape (teacher's review MIN-05, step F5):**
    - **At most 5 parameters** (a `CancellationToken` counts). More values travel as one record: a domain factory takes a `New…` record (`NewOrderLine`, `NewMenuEntry`, `NewDishRating`, `NewRegistration`), a helper with many texts a record of its own (`OrderConfirmationEmail.Confirmation`), and a private step the values it shares as a private record (`UpdateOrderHandler.PlannedChange`). Two exceptions: a `[LoggerMessage]` method, whose parameters are the message's fields, and a read interface whose values are the query's own (`IStudentOrdersReader.GetAsync`).
    - **A constructor EF Core uses** (it binds parameters to mapped properties by name) keeps at most 5 parameters that EF can bind, and the factory sets the rest in an object initialiser through their private setters (`new MenuItem(id, name, category, price) { IsActive = true, ... }`). A get-only property set that way becomes `{ get; private init; }`. `Persistence/ModelMatchesMigrationsTests` fails if the model changed: run it after any change to an entity.
    - **A handler method stays under ~35 lines:** the steps get names (`LoadOwnOrderAsync`, `ReleaseToMenu`, `SaveAsync` in `CancelOrderHandler`; `CheckChangeAsync` in `UpdateOrderHandler`).
    - **Every method that returns a `Task` ends in `Async`** (`AuthSetup.SetStatusAsync`).
    - **One interface or class per file, named after it.** The records and enums that are only its shapes may stay beside it (a reader with its rows, a response with its items); a second interface or class gets its own file (`ISoldOutLog`, `IForecastLog`, `ISignInThrottle`, `AllergenList`, `EmailOptionsCheck`).
    - **A parameter says what it holds:** `recipient`, not `to`, for an email address; `meGroup`, not `me`; `aiOptions`, not `ai`. A date range's `from` and `to` stay (a named pair), and a parameter bound from the query string keeps its wire name (`[FromQuery(Name = "to")] string? recipient`, route 34).

## Rules enforced in handlers today (README §5)

| Slice | Rule | Error · HTTP | Needs |
| --- | --- | --- | --- |
| RateOrderDishes | The request first (`DishRating.CanRate`: at least one, a dish and `liked` each, each dish once), then the order: unknown or another student's `Order.NotFound`, then R31 in the domain: picked up, within 7 days of its day, every dish on it; a dish rated before is changed, never added twice; a lost race on the unique index retried once | `DishRating.*` · 400, `Order.NotFound` · 404, `DishRating.OrderNotPickedUp` · 409, `DishRating.RatingClosed` · 422 | `DishRating.CanRate`, `DishRating.Rate`, `IDishRatingRepository.GetForOrderAsync` / `AddAsync`, `CanteenClock.Today` |
| SaveCart | The request first (`Cart.CanSave`: date, each dish once, quantity ≥ 1), then R28: an empty cart (no lines, no window) deletes the day's cart with no other check; otherwise R1, the menu published, each dish on it, the window one of its slots; nothing reserved or booked; each save removes the student's past carts; a lost race retried once | `Cart.*` · 400, `DailyMenu.NotFound` · 404, `Order.OrdersClosed`, `DailyMenu.ItemNotOnMenu`, `PickupSlot.NotFound` · 422 | `Cart.IsEmpty`, `CanteenClock.IsPastCutoff`, `IDailyMenuRepository.GetByDateAsync`, `ICartRepository` |
| GetCart | R28: a closed day (R1) or no cart is an empty cart, never 404 | `Cart.MenuDateRequired` · 400 | `CanteenClock.IsPastCutoff`, `ICartRepository.GetAsync` |
| TopUpWallet | The email's shape, then R34's range (`TopUpRange.Counter`), both before anything is read; then the student by email (an unknown email or a staff account not found); the first top-up opens the wallet (`Wallet.Open`, `AddAsync`), else `UpdateAsync`; one save; a lost race retried once (R5) | `Account.EmailRequired` / `EmailInvalid` · 400, `Wallet.InvalidTopUp` · 400, `Account.NotFound` · 404 | `Account.CheckEmail`, `TopUpRange.Check`, `WalletStudent.FindAsync`, `Wallet.TopUp` |
| PayOutWallet | The email's shape, then the student by email; no wallet is `Wallet.Empty`, as an empty one (`Wallet.PayOut` refuses it); one save; a lost race retried once (R5) | `Account.EmailRequired` / `EmailInvalid` · 400, `Account.NotFound` · 404, `Wallet.Empty` · 422 | `WalletStudent.FindAsync`, `Wallet.PayOut` |
| GetMyWallet | A page below 1 is refused; no wallet is a balance of 0 and no entries, never 404 | `Wallet.InvalidPage` · 400 | `IWalletHistoryReader.GetAsync` |
| CreateMenuItem, UpdateMenuItem | R12: name unique, trimmed, case-insensitive | `MenuItem.DuplicateName` · 409 | `IMenuItemRepository.ExistsWithNameAsync(name, excludingId, ct)` |
| CreateMenuItem, UpdateMenuItem | R22: allergen names (any case) to the `Allergens` flags before the domain runs; R21 and the flags' range are the domain's. On update an omitted `description` or `allergens` (`null`) keeps the dish's own, `""` / `[]` clear | `MenuItem.UnknownAllergen` · 400, `MenuItem.DescriptionTooLong` · 400 | `AllergenList.Parse(names)`, `AllergenList.Names(flags)` for every response |
| DeleteMenuItem | R13: a dish on any daily menu cannot be deleted | `MenuItem.InUse` · 409 | `IDailyMenuRepository.IsMenuItemUsedAsync(menuItemId, ct)` |
| PublishDailyMenu, UpdateDailyMenu | R9: every dish exists and is active | `DailyMenu.UnknownMenuItem` · 422, `MenuItem.Inactive` · 422 | `IMenuItemRepository.GetByIdsAsync(ids, ct)` |
| UpdateDailyMenu, DeleteDailyMenu | R14: locked once the order cutoff of its date has passed | `DailyMenu.Locked` · 422 | `CanteenClock.IsPastCutoff(date)` using `Canteen:OrderCutoffLocal` |
| DeleteDailyMenu | R14: a menu with orders cannot be deleted | `DailyMenu.InUse` · 409 | `DailyMenu.HasOrders` (any reservation or booking) |
| PlaceOrder | The request first: student, date, ≥ 1 valid line, each dish once (UC-04 step 1) | `Order.*` validation · 400 | `Order.CanPlace(studentId, menuDate, lines)` |
| PlaceOrder, CancelOrder | R1, R2: the 10:00 cutoff of the menu date | `Order.OrdersClosed`, `Order.CancelWindowClosed` · 422 | `CanteenClock.IsPastCutoff(date)`, `CutoffUtc(date)` |
| PlaceOrder, UpdateOrder, SaveCart | R29 (D61): each line at most `max(1, floor(share × PortionsTotal))`, after the dish checks and before anything is reserved; `UpdateOrder` checks the full new list (an older order above it is refused only once it changes) | `Order.TooManyPortions` · 422 | `DailyMenu.CheckShare(lines, options.Value.MaxShareOfDishPercent)` |
| PlaceOrder | R11: one active order per student and date | `Order.AlreadyExists` · 409 | `IOrderRepository.HasActiveOrderAsync(studentId, date, ct)` |
| PlaceOrder | Every dish exists and is active | `DailyMenu.UnknownMenuItem` · 422, `MenuItem.Inactive` · 422 | `IMenuItemRepository.GetByIdsAsync(ids, ct)` |
| PlaceOrder | R19: a `DailyMenu.SoldOut` line is recorded as demand turned away (student, dish, date, portions asked), then the same 409 is returned | – | `ISoldOutLog.RecordAsync`, matched on `DailyMenuErrors.SoldOutCode` |
| PlaceOrder | D63: after a successful save (the retry's too), one confirmation to the student's email in the request's `language`; nothing on a refusal; a failed send is still 201 | – | `IAccountRepository.GetByIdAsync`, `OrderConfirmationEmail.Create`, `IEmailSender` |
| PlaceOrder | R32, R33 (D66): `payment` parsed after `CanPlace` (400 whatever is stored); each line at its dish's price now; a `Wallet` order's wallet (none = nothing in it) must hold the total, checked after R29 and before anything is reserved; charged with `_ =` (checked with the same total) and marked with `IWalletRepository.UpdateAsync` in the one save | `Order.PaymentInvalid` · 400, `Wallet.InsufficientFunds` · 422 | `Order.ParsePayment`, `IWalletRepository.GetByStudentIdAsync`, `Wallet.CanCharge`, `Wallet.Charge` |
| PlaceOrder | R5: a lost race is retried once (D1) | `Concurrency.Conflict` · 409 | `IUnitOfWork.Reset()`, then the whole attempt again |
| CancelOrder | R8: the portions and the slot place go back | from `DailyMenu.ReleasePortions`, `ReleaseSlot` | the order's menu, `GetByDateAsync` |
| MarkNoShow | R6: only after the pickup window ended | `Order.TooEarlyForNoShow` · 422 | `CanteenClock.ToUtc(menuDate, pickup.End)` |
| UpdateOrder | The lines first, then R20: the student's own order, `Placed`, before the cutoff | `Order.*` validation · 400, `Order.NotFound` · 404, `Order.InvalidTransition` · 409, `Order.OrdersClosed` · 422 | `Order.CanChange(lines)`, `order.CanBeChanged(UtcNow, CutoffUtc(date))` |
| UpdateOrder | R20: only what changes is checked and moved: dishes that grow exist and are active, the menu reserves what grows and releases what shrinks (R4), the booking moves to the new window (R3); nothing changed is a 200 with no save; R19 records the extra portions only; R5 retried once | as `PlaceOrder` | `OrderedDishes.Check`, `DailyMenu.ReservePortions` / `ReleasePortions` / `BookSlot` / `ReleaseSlot`, `ISoldOutLog` |
| UpdateOrder | R32, R33 (D66): a kept dish keeps its price, a new one takes the dish's of now; a `Wallet` order's difference (`TotalAfter` less `Total`) checked before anything moves, then charged or refunded in the one save; the same total or `AtCounter` reads no wallet | `Wallet.InsufficientFunds` · 422, `Wallet.NotFound` · 404 | `Order.TotalAfter`, `Wallet.CanCharge`, `Charge`, `Refund` |
| CancelOrder | R33 (D66): a `Wallet` order's wallet read before anything changes, its whole charge refunded in the one save; `MarkNoShow` and `UndoOrderMark` move no money | `Wallet.NotFound` · 404 | `Wallet.RefundAll` |
| SendRegistrationCode, SeedAccounts | The request first (email, name, password 8–128), then R15: one account per email | `Account.*` validation · 400, `Account.EmailTaken` · 409 | `Account.CanCreate`, `IAccountRepository.ExistsWithEmailAsync(email, ct)` |
| SendRegistrationCode | The request first (as above), then R23, R15, then R24: a sign-up waiting at the email is renewed only after the wait (checked before anything is hashed); the code is emailed **before** the save | `Account.*` validation · 400, `Account.EmailDomainNotAllowed` · 400, `Account.EmailTaken` · 409, `Account.CodeResendTooSoon` · 429, `Email.SendFailed` · 503 | `Account.CheckStudentDomain`, `IPendingRegistrationRepository.GetByEmailAsync`, `PendingRegistration.CanRenew`, `IVerificationCodeGenerator`, `IEmailSender` |
| VerifyRegistration | R24: no sign-up is 404; an account made meanwhile ends the sign-up (removed, 409); a wrong code is counted and **saved** before the refusal; a right one makes the student and removes the sign-up in one save | `Account.EmailRequired` · 400, `Account.RegistrationNotFound` · 404, `Account.EmailTaken` · 409, `Account.CodeExpired` / `CodeWrong` / `CodeAttemptsExceeded` · 422 | `PendingRegistration.Verify`, `IPasswordHasher.Verify` (the code's hash), `PendingRegistration.ToAccount` |
| SignIn | An unknown email, an empty field, a wrong password and a deactivated account (R18) are one answer | `Account.InvalidCredentials` · 401 | `IAccountRepository.GetByEmailAsync`, `IPasswordHasher.Verify`, `Account.IsActive` |
| SignIn | R17: the administrator's right password also needs the code of now | `Account.CodeRequired` · 401 | `TotpCodes.Verify(account.TotpSecret, code)` |
| SignIn | R30 (D62) first: a locked email or client address refuses every sign-in (the right password too) and nothing else is checked or counted; each refusal above counts one wrong sign-in, a success clears the email's count; the endpoint passes the client address and writes `Retry-After` | `Account.TooManySignIns` · 429 | `ISignInThrottle.LockedFor`, `Failed`, `Clear` |
| CreateStaffAccount, UpdateStaffAccount | R18: staff roles only; students and administrators are not found | `Account.RoleNotStaff` · 400, `Account.NotFound` · 404 | `Account.ParseStaffRole`, `Account.ChangeStaff` |
| ChangePassword | R26: the new password first (R15, 400 whatever is stored), then the current one; a new stamp; the endpoint replaces this session's cookie | `Account.PasswordTooShort` / `PasswordTooLong` · 400, `Account.CurrentPasswordWrong` · 422 | `Account.CheckPassword`, `IPasswordHasher.Verify`, `Account.SetPassword` |
| SendPasswordResetCode | R25: the email's shape only (400); then the same success for every email: only a student gets a code, nothing within the wait, the code emailed **before** the save, a refused send or a lost save still a success (never 503 or 409, which would say the account exists) | `Account.EmailRequired` / `EmailInvalid` · 400 | `Account.CheckEmail`, `IAccountRepository.GetByEmailAsync`, `IPendingPasswordResetRepository`, `PendingPasswordReset.CanRenew`, `IVerificationCodeGenerator`, `IEmailSender` |
| ResetPassword | R25: the email's shape and R15 first (400); an unknown email, a non-student and no reset waiting answer `CodeWrong`; a wrong code is counted and **saved** before the refusal; a right one sets the password (a new stamp, R26) and removes the reset in one save, then lifts the email's sign-in lock (R30) once saved | `Account.*` validation · 400, `Account.CodeExpired` / `CodeWrong` / `CodeAttemptsExceeded` · 422 | `Account.CheckEmail`, `Account.CheckPassword`, `TypedCode.Matches`, `PendingPasswordReset.Verify`, `Account.SetPassword` |
| ResetStaffPassword | R26 within R18's reach: the password first, then staff only (students and administrators not found); a new stamp ends the account's sessions | `Account.PasswordTooShort` / `PasswordTooLong` · 400, `Account.NotFound` · 404 | `Account.CheckPassword`, `Account.ResetStaffPassword` |

Stock (R4) and slot capacity (R3) are not checked in a handler: `DailyMenu.ReservePortions` and `BookSlot` refuse, and the handler returns their error.

A new repository or read-interface method is added to the interface, its EF implementation (`efcore-sqlite-repositories`) **and** its hand-written fake in `tests/CampusCanteen.Api.Tests/Fakes/` in the same change, with the same error contract (D13).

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
        var result = await handler.HandleAsync(request.ToCommand(), cancellationToken);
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
- [ ] Unit and integration tests for the slice in the same change (`unit-testing`, `integration-testing`).
- [ ] The Postman collection passes with Newman on a fresh database (README §17), the slice's new requests included.
- [ ] README updated in the same change: §5 (where each rule is enforced), §6 (the use case), §7 (routes, new codes), §8 (layout).
- [ ] If the change made anything in *Context* untrue (a new resource, helper or clock method), *Context* is updated in the same change.
- [ ] If the run went wrong somewhere (wrong output, a missing rule), the skill is fixed too and `PROMPTS.md` says what changed and why (D26).
