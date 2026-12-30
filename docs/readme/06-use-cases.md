*[CampusCanteen](../../README.md) · README §6 · [all chapters](../../README.md#chapters)*

# 6. Use cases

## 6.1 Use case diagram

```mermaid
flowchart LR
    STU["👤 Student"]
    STF["👤 Kitchen / counter staff"]
    MGR["👤 Canteen manager"]
    CLK["⏱️ Clock - TimeProvider"]
    DEV["👤 ML maintainer"]
    PAY["💳 Stripe, test mode"]

    subgraph API["CampusCanteen API"]
        UC1(["UC-01 Create menu item"])
        UC14(["UC-14 Manage menu items"])
        UC2(["UC-02 Publish daily menu"])
        UC15(["UC-15 Manage daily menus"])
        UC3(["UC-03 View daily menu"])
        UC4(["UC-04 Place order"])
        UC5(["UC-05 Cancel order"])
        UC6(["UC-06 Mark order picked up"])
        UC7(["UC-07 Mark order no-show"])
        UC8(["UC-08 View my orders"])
        UC9(["UC-09 View daily report"])
        UC22(["UC-22 View period report"])
        UC10(["UC-10 Get demand forecast"])
        UC23(["UC-23 Check forecast accuracy"])
        UC46(["UC-46 Compare the forecasters on past weeks"])
        UC19(["UC-19 View the day's orders at the counter"])
        UC31(["UC-31 Rate the dishes of a picked-up order"])
        UC32(["UC-32 View my wallet"])
        UC33(["UC-33 Top up a wallet at the counter"])
        UC34(["UC-34 Pay out a wallet"])
        UC35(["UC-35 Top up my wallet by card"])
        UC40(["UC-40 View my spending"])
        UC41(["UC-41 View my notifications"])
        UC42(["UC-42 Wait for a sold-out dish"])
        UC43(["UC-43 Star my favourite dishes"])
        UC44(["UC-44 See and end my sign-ins"])
    end

    subgraph TOOLS["Console tools"]
        UC11(["UC-11 Seed synthetic history"])
        UC13(["UC-13 Evaluate model vs baseline"])
    end

    MGR --- UC1
    MGR --- UC14
    MGR --- UC2
    MGR --- UC15
    MGR --- UC9
    MGR --- UC10
    MGR --- UC22
    MGR --- UC23
    MGR --- UC46
    STU --- UC3
    STU --- UC4
    STU --- UC5
    STU --- UC8
    STU --- UC31
    STU --- UC32
    STU --- UC35
    STU --- UC40
    STU --- UC41
    STU --- UC42
    STU --- UC43
    STU --- UC44
    STF --- UC44
    MGR --- UC44
    STF --- UC3
    STF --- UC6
    STF --- UC7
    STF --- UC19
    STF --- UC33
    STF --- UC34
    CLK -.- UC4
    CLK -.- UC5
    CLK -.- UC7
    CLK -.- UC15
    CLK -.- UC31
    PAY --- UC35
    DEV --- UC11
    DEV --- UC13

    UC4 -.->|includes| UC3
    UC6 -.->|finds the order in| UC19
    UC7 -.->|finds the order in| UC19
    UC31 -.->|rates an order of| UC8
    UC4 -.->|pays from| UC32
    UC10 -.->|uses data of| UC9
    UC13 -.->|uses data of| UC9
    UC2 -.->|informed by| UC10
```

## 6.2 Use case summary

| ID | Use case | Primary actor | Slice(s) | Rules | Owner |
| --- | --- | --- | --- | --- | --- |
| UC-01 | Create menu item (with its description and allergens since Sprint 6) | Manager | `CreateMenuItem` | R12, R21, R22 | M1 |
| UC-14 | Manage menu items: view one, list, update (incl. deactivate), delete | Manager | `GetMenuItemById`, `GetMenuItems`, `UpdateMenuItem`, `DeleteMenuItem` | R12, R13, R21, R22 | M5 (reads), M1 (writes) |
| UC-02 | Publish daily menu (dishes, portions, pickup slots) | Manager | `PublishDailyMenu` | R9 | M2 |
| UC-15 | Manage daily menus: view one by id, list, update, delete | Manager | `GetDailyMenuById`, `GetDailyMenus`, `UpdateDailyMenu`, `DeleteDailyMenu` | R14 | M3 (reads), M2 (writes) |
| UC-03 | View the menu of a date with portions left per dish, and capacity and booked count per pickup slot | Student, staff | `GetDailyMenu` | – | M2 |
| UC-04 | Place order (since Sprint 7 it also removes the day's cart, D60) | Student | `PlaceOrder` | R1, R3, R4, R5, R11, R28, R29, R32, R33 | M3 |
| UC-05 | Cancel order (their own) | Student | `CancelOrder` | R2, R5, R8, R16, R33 | M3 |
| UC-06 | Mark order picked up | Counter staff | `MarkPickedUp` | R7 | M4 |
| UC-07 | Mark order no-show | Counter staff | `MarkNoShow` | R6, R8 | M4 |
| UC-08 | View my orders | Student | `GetMyOrders` | R16 | M1 |
| UC-09 | View daily report (portions per dish, no entity loading) | Manager | `GetDailyReport` | – | M4 |
| UC-10 | Get demand forecast for the next working days | Manager / cook | `GetDemandForecast` | R10 | M5 |
| UC-11, UC-13 | Seed, Evaluate (UC-12 *Train* was dropped, D36) | ML maintainer | console tools | – | M5 |
| UC-16 | Register as a student (Sprint 5, D42; replaced by UC-24 in Sprint 6, its route retired) | Student | `RegisterStudent` (removed, D53) | R15 | M1 |
| UC-17 | Sign in, see who is signed in, sign out (Sprint 5, D42) | Everyone | `SignIn`, `GetMe`, sign-out | R17, R18, R30 | M1 |
| UC-18 | Manage staff accounts: list, create, change role, deactivate and reactivate (Sprint 5, D42); give one a new password (Sprint 7, D58) | Administrator | `GetStaffAccounts`, `CreateStaffAccount`, `UpdateStaffAccount`, `ResetStaffPassword` | R15, R18, R26 | M1 |
| UC-19 | View the day's orders at the counter, to find the one to mark picked up or a no-show (UC-06, UC-07; Sprint 5) | Counter staff | `GetDayOrders` | R16 | M1 |
| UC-20 | Change order (their own): its dishes, quantities and pickup window, before the cutoff (Sprint 6) | Student | `UpdateOrder` | R3, R4, R5, R16, R19, R20, R29, R32, R33 | M3 |
| UC-21 | Download the forecast log as CSV for a range of days, for the teacher's AI log (§10.8; Sprint 6, D51) | Administrator | `GetForecastLog` | R16 | M1 |
| UC-22 | View period report: totals, per-day and per-dish figures summed over a date range, no entity loading (Sprint 6) | Manager | `GetPeriodReport` | R16, R19 | M4 |
| UC-23 | Check the forecast's one-working-day-ahead accuracy against the baseline (Sprint 6, D52) | Manager | `GetForecastAccuracy` | R10 | M5 |
| UC-24 | Sign up as a student with a university email and the code sent to it (Sprint 6, D53; replaces UC-16) | Student | `SendRegistrationCode`, `VerifyRegistration` | R15, R23, R24 | M1 |
| UC-25 | View my cart of a day, on any device and after signing in again (Sprint 7, D60) | Student | `GetCart` | R1, R16, R28 | M1 |
| UC-26 | Save my cart of a day as I fill it, or empty it (Sprint 7, D60) | Student | `SaveCart` | R1, R16, R28, R29 | M1 |
| UC-27 | Change my own password, giving the current one; my other sessions end (Sprint 7, D58) | Everyone | `ChangePassword` | R15, R26 | M1 |
| UC-28 | Reset my forgotten password with a code emailed to me (Sprint 7, D58) | Student | `SendPasswordResetCode`, `ResetPassword` | R15, R25, R26 | M1 |
| UC-29 | Undo a pickup or no-show mark on the order's menu date (Sprint 7, D59) | Counter staff | `UndoOrderMark` | R16, R27 | M5 |
| UC-30 | Find a student's order by scanning the QR code on their ticket, then mark it as in UC-06 (Sprint 7, D64; in the UI only, over UC-19's list) | Counter staff | `GetDayOrders` | R16 | M1 |
| UC-31 | Rate the dishes of a picked-up order, thumbs up or down, until 7 days after its day (Sprint 7, D65) | Student | `RateOrderDishes`, `GetMyOrders` | R16, R31 | M1 |
| UC-32 | View my wallet: the balance and its history, newest first (Sprint 8, D66) | Student | `GetMyWallet` | R16, R33 | M1 |
| UC-33 | Top up a student's wallet with cash at the counter, finding the student by email (Sprint 8, D66) | Counter staff | `TopUpWallet` | R5, R16, R33, R34 | M1 |
| UC-34 | Pay a student's whole balance out in cash, before their account is deleted (Sprint 8, D66, D68) | Counter staff | `PayOutWallet` | R5, R16, R33, R34 | M1 |
| UC-35 | Top up my own wallet by card: the amount, then the provider's card fields in a dialog on the wallet page, credited by the provider's signed event (Sprint 8, D67; the dialog Sprint 9, D81) | Student, Stripe | `StartCardTopUp`, `ConfirmCardTopUp` | R5, R16, R33, R35 | M1 |
| UC-36 | View and change my profile: name, language, and (a student) the allergens hidden on the menu (Sprint 8, D68) | Everyone | `GetMyProfile`, `UpdateMyProfile` | R16, R36 | M1 |
| UC-37 | Download my data as one JSON file (Sprint 8, D68) | Student | `GetMyData` | R16 | M1 |
| UC-38 | Delete my account with my password, once nothing is to collect and the wallet is empty (Sprint 8, D68) | Student | `DeleteMyAccount` | R16, R37 | M1 |
| UC-39 | List and search the students, deactivate and reactivate one (Sprint 8, D68) | Administrator | `GetStudentAccounts`, `UpdateStudentAccount` | R16, R18 | M1 |
| UC-40 | View my spending in a period: the total, per month and by payment method, and the dishes I paid for most (Sprint 8, item 10) | Student | `GetMySpending` | R16, R38 | M4 |
| UC-41 | View my notifications, newest first with the unread count, and mark some or all read; choose which kinds also come by email (Sprint 8, D70) | Student | `GetMyNotifications`, `MarkNotificationsRead`, `UpdateMyProfile` | R16, R39, R40 | M1 |
| UC-42 | Wait for a sold-out dish of an open day, see which dishes I wait for, stop waiting; be told when it is back (Sprint 8, D70) | Student | `JoinWaitlist`, `GetMyWaitlist`, `LeaveWaitlist` | R16, R41 | M1 |
| UC-43 | Star a dish on the menu so it shows first, see my favourite dishes in Me, unstar one (Sprint 9 item 1) | Student | `GetMyFavourites`, `StarDish`, `UnstarDish` | R16, R43 | M5 |
| UC-44 | See where my account is signed in, sign out another device, or sign out everywhere, this device too (Sprint 9 item 5, D78) | Everyone | `GetMySessions`, `EndMySession`, `SignOutEverywhere` | R16, R44 | M5 |
| UC-45 | Read what staff did in a period, newest first, and export it as CSV (Sprint 9 item 5, D78) | Administrator | `GetAuditLog`, `ExportAuditLog` | R16, R45 | M5 |
| UC-46 | Compare the forecaster served with the baseline and the other candidates, week by week over past weeks (Sprint 9 item 3, D73) | Manager | `GetForecastBacktest` | R10 | M5 |

## 6.3 Detailed use case: UC-04 Place order (the critical one)

| **Actor** | Student |
| --- | --- |
| **Preconditions** | A menu is published for the date; the student knows its dishes and slots (UC-03). |
| **Trigger** | A signed-in student sends `POST /api/v1/orders` with `menuDate`, `pickupStart` (the chosen slot, named by its start time) and `lines[]` (`menuItemId`, `quantity`), and optionally `payment` (`Wallet` or `AtCounter`, R32); the student is the signed-in account (R16). |
| **Main success scenario** | The first check that fails decides the answer, and nothing is written. 1. Validate the request alone, before reading anything stored (`Order.CanPlace`): a student, a date, ≥ 1 line, quantity ≥ 1, each dish once; then the payment method (`Order.ParsePayment`, R32); so a malformed request is always a 400, whatever the menu holds. 2. Read `now` from `TimeProvider`; check R1. 3. Load the `DailyMenu` for the date; check that the student has no active order for that date (R11) and that every dish exists and is active; price each line at its dish's price now (R32); for a `Wallet` order, load the student's wallet and check it holds the total (R33). 4. Reserve portions for every line (R4) and book the pickup slot (R3). 5. Create the `Order` in status `Placed`; a `Wallet` order is charged its total on the wallet. 6. Unit of Work commits once, the order and the charge together; EF Core gives every touched entry and slot a new `Version` ([§9.2](09-the-hard-rule.md#92-design-notes-for-sqlite)). 7. Email the student a confirmation of the saved order in the request's optional `language` (D63: the day, the window, each dish with its amount, the total); a send that fails is logged and changes nothing. 8. Return **201 Created** with the order in the body; no `Location` header, since no endpoint reads one order back (D24). If the commit loses a race (`Concurrency.Conflict`), reset the tracked state and run steps 2–6 once more (D1). |
| **A0 Malformed request** | 400 `Order.StudentRequired` (the domain's own guard: through the API the student is always the signed-in account, R16), `Order.MenuDateRequired`, `Order.EmptyLines`, `Order.InvalidQuantity`, `Order.MenuItemRequired` or `Order.DuplicateLine`. Nothing is read or written. |
| **A1 Menu not published** | 404 `DailyMenu.NotFound`. |
| **A2 After 10:00** | 422 `Order.OrdersClosed`. Nothing is written. |
| **A3 Not enough portions** | 409 `DailyMenu.SoldOut` with the dish id. Nothing is written. |
| **A4 Slot full** | 409 `PickupSlot.Full`. Nothing is written. |
| **A5 Unknown dish or slot** | 422 `DailyMenu.ItemNotOnMenu` / `PickupSlot.NotFound`. Nothing is written. |
| **A6 Student already ordered** | 409 `Order.AlreadyExists`. Nothing is written. |
| **A7 Concurrent conflict** | Another request changed the same entry or slot between read and write: the handler resets the Unit of Work, re-reads, and retries **once** from step 2 (decision D1); if it conflicts again → 409 `Concurrency.Conflict`. The same retry turns two parallel orders of one student into `Order.AlreadyExists`: the unique index refuses the second save, and the retry finds the first order. |
| **A8 Dish unknown or inactive** | 422 `DailyMenu.UnknownMenuItem` / `MenuItem.Inactive`. Nothing is written. |
| **A9 Wallet too low** (D66) | 422 `Wallet.InsufficientFunds`, also for a student with no wallet yet; checked before anything is reserved. Nothing is written. An unknown `payment` is A0's 400 `Order.PaymentInvalid`. |
| **Postconditions** | `PortionsLeft` decreased by exactly the ordered quantity and is ≥ 0; slot `Booked` ≤ `Capacity`; a `Wallet` order's wallet holds its total less and never below zero. |

**Acceptance criteria (Given / When / Then), as they will appear in the issue:**

- *Given* a dish with `PortionsLeft = 1` *when* two students order it at the same moment *then* exactly one gets 201, the other gets 409, and `PortionsLeft = 0`.
- *Given* the clock shows 09:59:59 local *when* a student orders *then* 201; *given* 10:00:00 *then* 422 `Order.OrdersClosed`.
- *Given* a slot with `Booked = Capacity` *when* a student picks that slot *then* 409 `PickupSlot.Full`.
