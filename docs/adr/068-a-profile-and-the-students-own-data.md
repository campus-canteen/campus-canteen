# ADR-068: A profile, and the student's own data

- **Status:** Accepted
- **Date:** 2026-12-10 (Sprint 8, item 2)
- **README:** §15 D68 · §12 Sprint 8 (item 2); amends D57 (the language was the page's only), D42 and R18 (only staff could be deactivated) · later §3, §5, §6, §7, §8.2, §8.5 and §11 in the item's PRs

## Context

An account holds a name, an email, a password and a role, and nothing a person can change but the password (D58). Two choices live only in the browser:
- the language (D57), so the emails follow whichever page sent the request;
- the allergens a student hides, so they are lost on another device.

A student can't see what the canteen stores about them, or remove it. M1 took the profile as a Sprint 8 item on 10 Dec 2026.

## Decision

Chosen by M1 on 10 Dec 2026 (as Claude recommended):

- **A profile page for every role** (*Me*, and its staff equivalent):
  - **The display name** can be changed (1 to 100 characters, trimmed). The email can't, since it is the verified identity (D53).
  - **The preferred language** is stored on the account. The language switch saves it, and every email (the codes, the order confirmation) uses it. A request's `language` counts only for an account that has none, such as a sign-up before the account exists.
  - **A student's hidden allergens** are stored on the account, so the menu's filter is the same on every device. The browser keeps a copy for a student who is signed out.
- **Download my data:** a student gets one JSON file with everything stored about them: the account (never its password hash), orders with their lines and prices, ratings, the cart, and the wallet with its ledger (D66).
- **Delete my account** (student, with the current password):
  - **Refused while an order is still to collect** (`Placed`, today or later): cancel it first.
  - **Refused while the wallet holds money:** the counter pays it out first, as a ledger entry.
  - **Then the account is removed, and the student's records are anonymised, not deleted.** Orders, ratings and ledger entries keep their ids but no longer lead to a person (orders already have no foreign key to the account; the counter and the reports show *Unknown student*). Reports, takings and the forecast's history stay true.
  - The cart and any password reset are removed with the account (their foreign keys cascade). The session ends.
- **The administrator can deactivate and reactivate a student** too (R18 widened). A deactivated student can't sign in; their orders stay as they are.

## Consequences

- Emails follow the student's chosen language even when sent from another device. The allergen filter follows the student.
- A student can see and remove their data, the usual GDPR rights, without losing the canteen's records.
- New routes: the profile (read and update), the data export, the account's deletion, and the administrator's list and deactivation of students.
- **M1's migration:** `Accounts.PreferredLanguage` and `Accounts.HiddenAllergens` (the 14's flags, as D49's dish allergens).
- Tests: the profile's rules; the export holding everything and no password hash; deletion refused while an order is to collect or money is left, then the account gone, the records kept and anonymised, the session ended; a deactivated student refused at sign-in and on the next request (R18's session check).
- Not done: changing the email, a profile photo, deleting a staff account (staff are deactivated, D42), the notification settings (with notifications, if they come, in their own decision).
