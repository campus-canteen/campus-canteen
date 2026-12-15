---
name: postman-newman
description: Writes and changes the CampusCanteen Postman collection (postman/CampusCanteen.postman_collection.json) so it runs green in Newman against a live API, any number of times on the same database. Covers the resource/slice/request layout, request names, a status and error-code check on every request, at least 3 requests per slice plus one for every error code, self-contained folders, per-run names and dates picked from the API, and how to verify with Newman on a fresh database. Use when a slice is added or its route, request, response or error codes change, when Postman requests are added or fixed, or when Newman fails.
---

# postman-newman: a collection that proves every slice, re-runnable

The collection is the API's black-box test: real HTTP against a running API on a real SQLite file, with the **real clock**. It complements the integration tests (test clock, in-memory database); it does not replace them.

## Context (read this instead of exploring)

- **Files:** `postman/CampusCanteen.postman_collection.json` (the unchanged slice suite, schema v2.1), `postman/HardRuleDemo.postman_collection.json` (the separate live concurrency demo, schema v2.1), `postman/run-hard-rule-demo.ps1` (starts two independent Newman runs and checks their in-flight overlap), and `postman/local.postman_environment.json` (`baseUrl` = `http://localhost:5080`, nothing else).
- **Layout today:** thirteen top-level folders, run in this order: `MenuItems` (`Setup` + 5 slice folders, 31 requests; since AL1 the dish created first carries a description and allergens, read back by `GetMenuItemById` and kept by `Update - happy path`, which sends neither; R21 and R22 refused on create and update, the 301-character description built in a pre-request as a local `longDescription`), `DailyMenus` (`Setup` + 6, 43), `Orders` (`Setup` + 9 slice folders, 98; `PlaceOrder`'s happy path checks `payment` `AtCounter`, each line's `unitPrice` and the `total` (R32, D66), and its second student, who has no wallet, is refused `Place - from an empty wallet -> 422` and `Place - unknown payment method -> 400` (the wallet's happy path is in `Wallets`, after its top-ups); order answers compare lines as `{ menuItemId, quantity }` only, since each line now has its price; last, `RateOrderDishes` (R31, D65), signed in as `UpdateOrder`'s second change student, then the first one: every refusal it can reach on `changeOrderId2` (cancelled) and `changeOrderId` (placed; another student's, then its own); the 204, `DishNotOnOrder` and `RatingClosed` need an order picked up today, so they are the integration tests'; `GetMyOrders`' happy path also checks `canRate` false and every `liked` null; `GetDayOrders` signs in as counter staff again and reads `orderDate`; `UpdateOrder`, last, publishes its own menu on `changeDate`, two days after the latest menu, so `orderNoMenuDate` stays free; R29 (D61): an order holds at most 20 % of a dish's portions and never less than 1, so a sold-out case asks for **one** portion of a **one-portion** dish another order took first (`orderScarceDishId` on the order menu, taken by *Place - last place in the 12:15 slot*; the change menu's second dish has one portion), and *more than the share* asks 3 of 10 cooked, `Order.TooManyPortions`), `Reports` (`Setup` + 2, 19: `GetDailyReport` and `GetPeriodReport`; its Setup is also turned away sold out, R19; the period's happy path checks every dish's `thumbsUp`, `ratings` 0 and `likedShare` null, R31; both happy paths and the empty period check the `takings`, all zero since the folder's orders are paid at the counter and not collected, D66), `Canteen` (1, 3: `GetCanteenSettings`, D31), `Forecast` (`Setup` + 3, 16: `GetDemandForecast`, `forecastStatus`; `GetForecastAccuracy` (D52), Manager only on `/api/v1/menu/forecast/accuracy`; then `GetForecastLog`, which reads `forecastToday` from the canteen settings, is refused to the manager, signs in as the administrator and downloads the CSV, D51), `Accounts` (`Setup` + 7: `SendRegistrationCode` and `VerifyRegistration` (R23, R24, D53), on a new `@info.uaic.ro` email per run, the code read from the Development-only `GET /api/v1/dev/mail/latest-code?to=` (in a request, and with `pm.sendRequest` in each sign-up Setup); `Account.EmailTaken` of `SendRegistrationCode` is `VerifyRegistration`'s `Send - the verified email -> 409`; five wrong codes void a second sign-up's code; and the administrator's `CreateStaffAccount`, `UpdateStaffAccount`, `GetStaffAccounts`, R18; `Send - in Romanian` and `Send - an unknown language is English` (D57) each sign up a new email with `language` and read its code back with `pm.sendRequest`; then `ResetStaffPassword` and `ChangePassword` (R26, D58), both on the staff account `CreateStaffAccount` made that run, **never a seeded account** (the seed never resets a password, so a changed seeded one breaks every later run): the reset ends by signing in as that account with its new password, and the change signs it in again, changes its password, checks the session stays and the old password is refused; then `SendPasswordResetCode` and `ResetPassword` (R25, D58) on a student signed up that run (its own two Setup requests): the same 202 with no body for the student, an unknown email and a staff one (the mailbox has nothing for the others), nothing new within 60 s, every refusal of route 38 as `Account.CodeWrong`, the reset, the old password refused, the new one signs in, then a second code voided by five wrong ones; 84 requests; route 20 and its `RegisterStudent` folder are retired, D53, and `Verify - happy path` keeps the student's id for `Update - a student -> 404`), `Auth` (`Setup` + 3, 14: `SignIn`, `GetMe`, `SignOut`; Setup signs out first, then signs up its own student: the pre-request asks for the code and reads it, the request verifies it; `Sign in - five wrong sign-ins lock the email -> 429` (R30, D62) fails five times with `pm.sendRequest` on `locked.<authEmail>`, an unknown email new each run, so no account and no later request is locked; with the other wrong sign-ins a run makes about 14 from `localhost`, which is why Development counts 500 per address), `Authorization` (23 requests, no slice folders: 401 and 403 for one route per role, R16; every route × role is the integration tests'), `Carts` (`Setup` + 2, 27: its own dishes, a menu on `cartDate` (the date picker), `cartNoMenuDate` the day after, `cartPastDate`, and a new student; `SaveCart` with every reachable code, reading the cart back after the last save won, a refusal and an empty save; `GetCart`, then an order placed on `cartDate` removes the cart, D60, R28), `Wallets` (`Setup` + 4, 25: D66, R34; its own dish at 12.50 RON, menu (the date picker, `walletDate`) and student (`walletStudentEmail`, `walletStudentId`); `GetMyWallet` with no wallet yet and page 0; `TopUpWallet` as counter staff, the happy path sending the email in upper case, a second top-up, every refusal (the range's ends and a third decimal, no or a malformed email, an unknown email, a staff account); `PlaceOrder` signs the student in again, places an order paid from the wallet (`walletOrderId`) and reads the ledger back newest first, GetMyWallet's happy path; `PayOutWallet` as counter staff again, the happy path, then nothing left, an unknown, a malformed and no email; `StartCardTopUp` (R35, D67) as the student again, through the fake provider of Development: the checkout page (route 48) opened twice with `protocolProfileBehavior.followRedirects` `false` so its 302 is checked, the wallet before and after, each refusal; `ConfirmCardTopUp`, three signatures refused, since no request can sign an event; `Concurrency.Conflict` and `Payment.Unavailable` are the integration tests'), `Profile` (`Setup` + 6, 49: D68; its own dish, menu (the date picker, `profileDate`) and student (`profileStudentEmail`, `profileStudentId`), **deleted at the end of the folder**; `GetMyProfile` (a new student, signed out -> 401 with a `pm.sendRequest` sign-out, signed in again); `UpdateMyProfile` (every field, only the language, `[]`, each 400, the refusals changing nothing, then counter staff refused hidden allergens: **a seeded staff profile is never changed**, only refused); `GetStudentAccounts` and `UpdateStudentAccount` as the administrator (`profileAdminId` from its sign-in, the "not a student" 404): deactivate, the student's sign-in refused, reactivate; `GetMyData` (counter staff 403, then the student with one order on `profileDate`, `profileOrderId`); `DeleteMyAccount` (a `DELETE` with a raw body: wrong and no password 422, the order 409, cancelled; the counter tops up 5 RON, 409, pays it out; then 204, `GET /auth/me` 401 and the sign-in refused)), `Notifications` (`Setup` + 6, 41: D70; its own two dishes, a menu (the date picker, `notifDate`, and the day after with no menu, `notifFreeDate`) with **one** portion of the soup, taken by a first student (`notifFirstEmail`, `notifOrderId`) so it is sold out, and a waiting student (`notifStudentEmail`); `JoinWaitlist` with every reachable code; `GetMyWaitlist`; `LeaveWaitlist`; `GetMyNotifications`: nothing yet, then the waiting student joins again, the first one cancels and the waiting one reads its `DishBack` (`notifNotificationId`) and an empty waitlist; `MarkNotificationsRead`; `UpdateMyProfile`'s email choices (R40), refused to counter staff; `Concurrency.Conflict`, the no-show's and the card's notifications and `Account.EmailNotificationsInvalid` are the integration tests'). A Newman run of all 486 shows **565 requests** (it also counts `pm.sendRequest` calls) and **1272 assertions**, green twice in a row on one database.
- **Data-dependent forecast requests:** `GetDemandForecast` and `GetForecastAccuracy` each accept the applicable result status (`oneOf([200, 422])`) and check the response or `Forecast.NotEnoughHistory`. Accuracy also checks the model, both metric pairs and all ten daily rows when it succeeds; on an empty database it returns 422, and with four SYNTHETIC weeks it returns 200. Exact values belong to the integration tests. Verify both branches with a fresh database and a seeded one (`tools/CampusCanteen.Seed --weeks 4`).
- **Collection-level pre-request** (R17): sets `{{adminCode}}`, the administrator's TOTP code of now, from `{{adminTotpSecret}}` (this machine's generated SYNTHETIC secret, a global) with the sandbox's `crypto-js`; every administrator sign-in sends `"code": "{{adminCode}}"`. **Collection-level test** (on `event` of the collection, runs after every request): when the status is ≥ 400, the response is `application/problem+json`, its `status` equals the HTTP status, and it has a non-empty `code`. Never repeat that check in a request.
- **Collection variables** (each set by the folder that uses it): `runId`; MenuItems: `menuItemId`, `secondItemId`; DailyMenus: `dailyMenuId`, `secondMenuId`, `entryId`, `menuDate`, `menuDate2`, `rangeFrom`, `rangeTo`, `pastDate`, `dailyInactiveDishId`; Orders: `orderDate`, `orderNoMenuDate`, `orderPastDate`, `orderStudentId`, `orderDishId`, `orderScarceDishId`, `offMenuDishId`, `inactiveDishId`, `orderId`, `orderId2`, `changeDishId`, `changeDate`, `changeOrderId`, `changeOrderId2`; Reports: `reportDate`, `reportNoMenuDate`, `reportDishId`, `reportCancelledOrderId`, `reportToday`, `reportTooLongTo`; Forecast: `forecastStatus`, `forecastToday`; Accounts: `accountEmail`, `accountEmailLower`, `accountStudentId`, `staffEmail`, `staffAccountId`, `signUpEmail` (+ `signUpEmailCode`, `signUpEmailWrong`), `signUpOtherEmail` (+ `Code`, `Wrong`), `signUpRoEmail`, `signUpDeEmail`, `resetEmail`, `resetSignUpCode`, `resetCode`, `resetCodeWrong`, `resetCode2`, `resetUnknownEmail` (`ResetStaffPassword` and `ChangePassword` reuse `staffEmail`, `staffAccountId`, `accountStudentId`); Carts: `cartDishId`, `cartOffMenuDishId`, `cartDate`, `cartNoMenuDate`, `cartPastDate`, `cartStudentEmail`; Wallets: `walletDishId`, `walletDate`, `walletStudentEmail`, `walletStudentId`, `walletOrderId`, `walletCheckoutUrl`; Profile: `profileDishId`, `profileDate`, `profileStudentEmail`, `profileStudentId`, `profileAdminId`, `profileOrderId`; Notifications: `notifDishId`, `notifOtherDishId`, `notifDate`, `notifFreeDate`, `notifFirstEmail`, `notifStudentEmail`, `notifOrderId`, `notifNotificationId`; `adminCode` (the collection's pre-request); Auth: `authEmail`, `authAccountId`; student emails per folder: `dailyStudentEmail`, `orderStudentEmail`, `orderOtherEmail` (+ `orderOtherId`), `changeStudentEmail`, `changeOtherEmail`, `reportStudentEmail`, `authzStudentEmail`. **With values, not set by a folder:** `managerEmail`, `counterEmail`, `adminEmail`, the SYNTHETIC staff the API seeds in Development (so it must run in Development, which `dotnet run` does). **Never in a collection (D69, F8):** `managerPassword`, `counterPassword`, `adminPassword`, `adminTotpSecret` come from this machine's generated `.dev-accounts.postman_globals.json` through Newman's `-g` (`dotnet run --project tools/CampusCanteen.Seed -- --dev-accounts`); a collection variable of the same name, even empty, would hide the global, so none is declared, and a script reads them with `pm.variables.get`, never `pm.collectionVariables`. `HardRuleDemo` likewise (`run-hard-rule-demo.ps1` passes `-g`).
- **Patterns to copy, not reinvent:** the `runId` pre-request of `MenuItems/CreateMenuItem/Create - happy path`; the date picker in the pre-request of `DailyMenus/PublishDailyMenu/Publish - happy path` and `Orders/Setup/Setup - publish the order menu` (first free day 30+ days ahead, from `GET /api/v1/daily-menus?from=`); arranging state in a pre-request with `pm.sendRequest` (`MenuItems/DeleteMenuItem/Delete - dish on a menu -> 409` publishes a menu, `Publish - inactive dish -> 422` creates and deactivates a dish), throwing when the setup call does not return its expected status.
- **Signed-in requests (D42):** Postman and Newman keep the `CampusCanteen.Auth` cookie between requests like a browser, so a folder signs in once with `POST /api/v1/auth/sign-in` and the following requests are signed in. A folder that needs to start signed out calls `POST /api/v1/auth/sign-out` first (always 204). A new account's email carries `Date.now().toString(36)`, so it is new every run. **Since B2 every folder signs in itself** with explicit requests, never a folder-level script: `Setup - sign in as the manager` (or counter staff, the administrator) first, and `Setup - sign in as a student` where a student acts, whose pre-request signs a new `@info.uaic.ro` student up in three calls, code, the Development mailbox, verify (D53; copy `Orders/PlaceOrder/Setup - sign in as the order student`); `Setup - sign in as ... again` switches back. **R11 shapes a folder:** a student with an active order on a date gets `Order.AlreadyExists` before any stock or slot check, so requests that expect a later refusal (sold out, slot full, unknown dish) run as a student with no order on that date: sign in a new one.
- **What each slice must return:** routes and error codes in README §7, rules in §5; the use case's checks in §6 (UC-04 for `PlaceOrder`).
- **Run it:** README §17 (`newman run postman/CampusCanteen.postman_collection.json -e postman/local.postman_environment.json`).
- **Live concurrency demo:** README §17 (`powershell -NoProfile -ExecutionPolicy Bypass -File postman/run-hard-rule-demo.ps1`; the plain `.\postman\run-hard-rule-demo.ps1` fails under Windows' default execution policy). It runs Setup, then the Race folder in two Newman processes with separate student cookies; a temporary loopback barrier waits until both students are ready to send their orders before releasing them. Verify checks the stock. The runner requires exactly one 201, one 409 (`DailyMenu.SoldOut` or `Concurrency.Conflict`), overlapping order-request intervals, and zero stock. Keep it separate from the slice suite.
- **Don't open:** `src/` beyond the slice's request and response records, `tests/`, `coverage/`.

## When to use

- A slice is added, or its route, request, response or error codes change: its Postman requests change in the same PR.
- A Postman request is wrong or Newman fails.

Not for API tests that need a fixed clock, a past date or parallel requests: those are integration tests (`integration-testing`).

## Layout and naming

```text
<Resource>/                       one top-level folder per resource, in the order of README §7
  Setup/                          only when the folder needs data another resource owns (dishes, a menu)
    Setup - <what it creates>
  <Slice>/                        named exactly like the slice (PlaceOrder, GetDailyMenuById)
    <Verb> - happy path
    <Verb> - <case> -> <status>   one per failure or edge case
```

- `<Verb>` is the slice's short verb, the same for all its requests: `Create`, `Get by id`, `List`, `Update`, `Delete`, `Publish`, `Get by date`, `Place`, `Cancel`, `Pickup`, `No-show`; `List` also for `GetMyOrders` and `GetDayOrders`; `Report` for `GetDailyReport`.
- A request that checks a result rather than calls the slice names what it checks: `Update - failed update left the menu unchanged`, `Delete - deleted item is gone -> 404`.
- A new resource's folder goes **after** the existing ones, so earlier folders never depend on it.
- A request or folder that needs explaining has a one-line `description` (why it exists, what it depends on). The collection's own description stays true.

## Rules for every request

1. **A test script on every request**, starting with the status: `pm.test('status is 201', function () { pm.response.to.have.status(201); });`. A request without one cannot fail; that is how the `Orders` folder of #35/#36 passed while every `PlaceOrder` got a 400.
2. **Every expected error asserts its code** too: `pm.test('error code is Order.AlreadyExists', function () { pm.expect(pm.response.json().code).to.eql('Order.AlreadyExists'); });`.
3. **A happy path asserts the body** fields that show the slice worked (ids, totals, states, list lengths) and, for a create with a `GetById`, the `Location` header. It saves the ids later requests use with `pm.collectionVariables.set(...)`, in the script of the request that created them, never elsewhere.
4. **Coverage per slice:** at least 3 requests (a happy path, a 404 or 400, one more edge case) **and** one request for every error code the slice can return (README §7). The only codes left out are those a re-runnable suite cannot reach:
   - `Concurrency.Conflict` (needs parallel requests);
   - anything that needs the clock at a given time (an order picked up today, a no-show after its window, a cutoff passed today).
   Name them in the folder's `description`, with where they are tested instead (integration tests).
5. **Self-contained folders:** every top-level folder runs on its own on an empty database. It creates what it needs in its own `Setup` (or, as `DailyMenus` does, in a pre-request fallback when the variable is empty) and never reads a variable another top-level folder sets.
6. **Variables:** collection variables only (never globals, never the environment, which holds only `baseUrl`). A folder's variables have names that say which folder owns them (`order*`, `report*`), declared in the collection's `variable` list with an empty value.
7. **Re-runnable on the same database, any number of times:**
   - names that must be unique carry the run id: `"name": "Tomato soup {{runId}}"`;
   - a menu date is the first free day 30+ days ahead, asked from the API (copy the date picker), and the days after it for related requests;
   - a new student is `{{$guid}}`; a fixed student only when the test needs the same one twice (set once in Setup);
   - an empty date that must have no menu is `2000-01-01` (or the day after the folder's own menu); a past date is computed from today.
8. **Fixed ids:** an unknown id is `00000000-0000-0000-0000-000000000099`; a malformed one is `not-a-guid`; an unknown dish id in a body is a valid v7-shaped GUID (`01a10000-0000-7000-8000-00000000dead`), so the request reaches the handler.
9. Bodies are raw JSON with `Content-Type: application/json` and `options.raw.language` `json`; scripts use `pm.*` only (no external libraries, no `setTimeout`). The one exception is the sandbox's own `require('crypto-js')` for the administrator's code (R17).
10. **A collection- or folder-level script runs inside its own function** (`(function () { ... })();`): it shares one scope with every request's script and with the sandbox's globals, so a top-level `const` fails every request with `SyntaxError: Identifier 'CryptoJS' has already been declared` (B4a).

## Editing the file

- The JSON is large and nested: change it with a short Python script (load, change the folder, `json.dumps(c, indent=2, ensure_ascii=False)` with CRLF line ends and a final CRLF, as the working copy holds it; the load-and-dump round-trips the file byte for byte, so check that first). Script `exec` arrays keep one line of JavaScript per element.
- Small edits (one test line, one name) can use Edit directly.
- After any change, check `git diff` touches only what you meant: a reformat of the whole file means the dump settings were wrong.

## Verify: Newman on a fresh database, twice

```bash
# a temporary database; SQLite on Windows needs a Windows path, not /c/...
export ConnectionStrings__Canteen='Data Source=C:\Users\<you>\AppData\Local\Temp\newman.db'
dotnet run --project src/CampusCanteen.Api &        # PowerShell: $env:ConnectionStrings__Canteen = '...'; Start-Process dotnet ...
newman run postman/CampusCanteen.postman_collection.json -e postman/local.postman_environment.json -g .dev-accounts.postman_globals.json
newman run postman/CampusCanteen.postman_collection.json -e postman/local.postman_environment.json -g .dev-accounts.postman_globals.json   # same database again
```

Both runs must end with **0 failed** requests and assertions. Also run each changed top-level folder alone (`--folder <Resource>`) on a fresh database. Stop the API afterwards and delete the temporary database.

## Example: one slice folder

```json
{
  "name": "CancelOrder",
  "item": [
    {
      "name": "Cancel - happy path",
      "event": [{ "listen": "test", "script": { "type": "text/javascript", "exec": [
        "pm.test('status is 204', function () { pm.response.to.have.status(204); });"
      ] } }],
      "request": { "method": "POST", "header": [], "url": "{{baseUrl}}/api/v1/orders/{{orderId}}/cancel" }
    },
    {
      "name": "Cancel - already cancelled -> 409",
      "event": [{ "listen": "test", "script": { "type": "text/javascript", "exec": [
        "pm.test('status is 409', function () { pm.response.to.have.status(409); });",
        "pm.test('error code is Order.InvalidTransition', function () { pm.expect(pm.response.json().code).to.eql('Order.InvalidTransition'); });"
      ] } }],
      "request": { "method": "POST", "header": [], "url": "{{baseUrl}}/api/v1/orders/{{orderId}}/cancel" }
    },
    {
      "name": "Cancel - unknown order -> 404",
      "event": [{ "listen": "test", "script": { "type": "text/javascript", "exec": [
        "pm.test('status is 404', function () { pm.response.to.have.status(404); });",
        "pm.test('error code is Order.NotFound', function () { pm.expect(pm.response.json().code).to.eql('Order.NotFound'); });"
      ] } }],
      "request": { "method": "POST", "header": [], "url": "{{baseUrl}}/api/v1/orders/00000000-0000-0000-0000-000000000099/cancel" }
    }
  ]
}
```

## Done when

- [ ] Every request of the changed folders has a test script with its status, and every error request asserts its code.
- [ ] Every changed slice has ≥ 3 requests and one per error code it can return; the codes left out are named in the folder's description.
- [ ] Newman passes twice in a row on one fresh database, and every changed top-level folder passes alone.
- [ ] README §17 is updated if the way to run the collection changed.
- [ ] If the change made anything in *Context* untrue (a folder, a variable, the request or assertion count), *Context* is updated in the same change.
- [ ] If the run went wrong somewhere (wrong output, a missing rule), the skill is fixed too and the skill log (`docs/prompts/`, the sprint's file) says what changed and why (D26).
