# ADR-070: Notifications

- **Status:** Accepted; two kinds added on 2026-12-30 (*Added later*, at the end)
- **Date:** 2026-12-15 (Sprint 8, item 7)
- **README:** §15 D70 · §12 Sprint 8 (item 7) · later §4, §5, §6, §7, §8.2, §8.5, §11 and §17 in the steps' PRs

## Context

A student learns what happens to their order and their money only by opening the right page. Some news matters before a deadline:
- the order cutoff (R1, 10:00) closes the day while a cart saved for it (R28) is still not placed;
- a sold-out dish (R4) may come back when another student cancels or shrinks an order, or when the manager adds portions (R14), and today nobody is told; R19 only counts the refusals.

The API sends email already (`IEmailSender`: the sign-up and reset codes, the order email; through Gmail's API with `http-live-mail`, a pickup folder in Development; D55, D56), in the account's stored language (D68). It has no background work: everything happens inside a request.

## Decision (chosen by M1 on 15 Dec 2026)

- **What notifies a student** (students only; staff get none):
  1. **a waitlisted dish is back**: portions of a dish the student is waiting for return before the day's cutoff;
  2. **the reminder before the cutoff**: 30 minutes before it, to a student who has a saved cart for today with at least one dish and no active order for today; once per student and day;
  3. **a card top-up credited**: when Stripe's signed webhook credits the wallet (D67);
  4. **a no-show recorded**: when the counter marks the student's order a no-show (a `Wallet` order keeps its charge, D66).

  The order email (Sprint 7) stays as it is, outside this design.
- **Where:** every notification goes to an **in-app centre** (a bell with the unread count in the student's area; the list, newest first; mark one or all as read). **Email** is sent only for the kinds the student switches on in *Me*, each **off by default**, in the account's stored language.
- **The waitlist, notify only:** from a sold-out dish on an open day, a student joins (or leaves) that dish's waitlist for that day. When the dish's portions go from none to some before the cutoff (a cancel, a smaller order, the manager's larger `PortionsTotal`), everyone waiting is told **in the same save** and leaves the list; the first to order gets the portions (R4 is unchanged). Nothing is held or reserved. Ordering the dish also leaves its list.
- **How it is delivered (Claude's defaults inside M1's choices):**
  - A notification is a row in a new `Notifications` table, written **in the same save** as the change it reports (an outbox: no notification without its change, no change without its notification). It stores its kind and parameters, never text: the UI writes the text in the page's language and the email in the account's.
  - One **background service** (`BackgroundService`, ticking on `TimeProvider`, so tests drive it with a fake clock) creates the day's reminders when their time comes and sends the pending emails, retrying a few times before marking one failed. Its one tick is a handler of its own, tested without the host.
  - The list updates when a page of the student's area opens and every minute while one is open. No live push (no SignalR, no WebSockets).
  - Undoing a no-show (R27) removes its notification; an email already sent stays sent.
  - Deleting an account (R37) deletes its notifications and waitlist entries; *Download my data* (route 51) includes them.
- **M1's migration** (`AddNotifications`): the `Notifications` table, the `WaitlistEntries` table (unique per student, menu date and dish) and the account's email choices (flags, as `HiddenAllergens`).

## Consequences

- A student hears in time about what they can still act on (an unplaced cart, a dish back), and about money they did not see move.
- The API gets its first background work. It runs in every instance; with one instance (there is no hosted deployment) that is enough, and a reminder is unique per student and day, so a second instance could not send it twice.
- New rules from **R39** (R38 is item 10's), routes from **56**, use cases from **UC-41**, each in the step that adds them.
- Joining a waitlist does not promise a portion: the UI says so.

**Rejected:**
- email for every notification with no choice (unwanted mail from a university address);
- in-app only (the reminder is worth little if the student is not on the page);
- a waitlist that reserves the portion for the first in line (holds, their expiry and a new stock rule, too much for the sprint's last days);
- a reminder to every student without an order (noise for those who did not mean to order);
- live push through SignalR (a second channel to test, for news that can wait a minute).

## As built (Sprint 8, steps N4 to N6, #197, #199 and N6's PR)

- **Rules:** R39 (what a student is told, in the change's own save), R40 (the email choices, read when sent), R41 (the waitlist that only notifies), R42 (the reminder and the emails, in the background service); R27 and R37 amended.
- **Routes:** 56 to 60 (`/me/notifications`, `/me/notifications/read`, `/me/waitlist`), route 50's `emailNotifications`, route 51's notifications and waitlist; route 55 stays item 10's.
- **The API:** `Notification` and `WaitlistEntry`, `WaitlistNotifier` shared by `CancelOrder`, `UpdateOrder` and `UpdateDailyMenu`; `RunNotifications`, run by `NotificationDispatcher` every 30 s under `Notifications` settings; `NotificationEmail` in three languages, plain text. M1's migration `AddNotifications`.
- **The UI:** the bell in the student's bar at every width with the unread count, `/notifications`, *Tell me when it’s back* on a sold-out dish of an open day, *Email notifications* in Me. Three languages.
- **Left as decided:** no live push (the bell reads every minute and on navigation), no notification to staff, no reservation for the first in line.

## Added later

- **2026-12-30 (Sprint 9, item 10a, asked by M1):** money moved at the counter tells the student too: `CounterTopUp` (cash added) and `CounterPayOut` (the whole balance paid out), each written in the save of its wallet entry (R34) and offered by email like the others, off by default. They are new values of the stored number, so no migration. The page marks one notification as read, not only all: route 57 could already do it.
