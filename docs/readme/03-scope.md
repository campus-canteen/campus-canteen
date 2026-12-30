*[CampusCanteen](../../README.md) · README §3 · [all chapters](../../README.md#chapters)*

# 3. Scope

## In scope

- The 3 aggregates (`MenuItem`, `DailyMenu`, `Order`), the 9 business slices and the AI slice from the brief.
- Full CRUD on two resources, **MenuItems** and **DailyMenus** (Sprint 1): `CreateMenuItem` and `PublishDailyMenu` play the *Create* role, plus 8 slices for get-by-id, list, update and delete.
- Time rules driven by `TimeProvider` (order cutoff, pickup windows, no-show).
- The hard concurrency rule with a `Version` concurrency token and **409 Conflict**.
- Two console tools: **Seed** (SYNTHETIC history) and **Evaluate** (model vs baseline). There is no Train tool: the API fits SSA on the current data at every request (D36).
- Unit, handler and integration tests with coverage reports; a Postman collection covering happy paths and every rule violation.
- Five Claude skills, `PROMPTS.md` and `REVIEW.md` (Sprint 2).
- Dish descriptions and allergens: a short description and the EU's 14 allergens per dish, set by the manager and shown to students (Sprint 6, D49).
- Accounts and sign-in for four roles (student, canteen manager, counter staff, administrator); only students register; the administrator is seeded, signs in with a password and a TOTP code, and manages the canteen staff accounts (Sprint 5, D42).
- Student sign-up with a university email only (`@info.uaic.ro`, configurable) and a 6-digit code sent to it: the account is added only once the code is verified; existing accounts are unchanged (Sprint 6, D53).
- Passwords changed by their owner (every role) and a forgotten student password reset by a 6-digit code emailed to the student; the administrator resets a staff password; a changed password ends every other session (Sprint 7, D58). The sign-up code and the reset code are the only emails the API sends, each in the page's language.
- The web UI in Romanian, English and French, with each language's formats for dates, numbers and RON; what people typed (dish names, descriptions, names) is shown as typed (Sprint 7, D57).
- Payments (Sprint 8, D66, D67): each order is paid from the student's prepaid wallet, charged when placed, or in cash at the counter on pickup. The wallet is an append-only ledger that never goes below zero, topped up in cash at the counter or by card through Stripe's test mode (test cards only, no real money). A cancel refunds the charge; a no-show keeps it.
- Notifications for students (Sprint 8, D70): a waitlisted dish back, a reminder 30 minutes before the cutoff for a saved cart not yet placed, a card top-up credited, cash added to or paid out of the wallet at the counter, a no-show recorded. Each one appears in an in-app centre, and by email only for the kinds the student switches on. A sold-out dish has a waitlist that only notifies, reserving nothing.
- Favourite dishes (Sprint 9 item 1, R43): a student stars dishes on the menu, the starred ones show first in their category, and Me lists them; a star holds nothing.
- A profile for every role and the student's own data (Sprint 8, D68): the display name, the preferred language for every email, the student's hidden allergens kept on the account, a download of everything stored about the student, and deleting one's own account, which anonymises the student's records instead of removing them.
- A web UI (`frontend/`, Angular, from Sprint 4, D30), for phones from 360 px and desktops from Sprint 5 (D43), over the same API: a student area (menus, cart, pickup window, my orders, cancel, a QR code on each order still to collect) and a manager area (dishes, publish a menu, the demand forecast, daily report), the counter staff's page (today's orders, picked up, no-show, a ticket's QR code read with the camera, D64) and the administrator's staff accounts. It adds no rule of its own: every rule stays in the API ([§8.5](08-architecture.md#85-frontend-d30-d43)).

## Out of scope (explicitly, to protect the deadline)

- Nutrition data (allergens came into scope in Sprint 6, D49; payments in Sprint 8, D66; notifications in Sprint 8, D70). Besides the sign-up code (D53), the password-reset code (D58), the confirmation of a placed order (D63) and the notifications the student chose by email (D70), the API sends no email: nothing on a change, a cancel or a pickup, and no notification to staff.
- Multiple canteens. There is one canteen with one menu per day.
