# Product

<!-- impeccable:product-schema 1 -->

The product record that design work reads (the `impeccable` skill reads it before any visual work). The binding sources stay the project brief and `README.md`; where this file and the README disagree, the README wins and this file is fixed.

## Platform

web

## Users

Everyone signs in. Only students create their own account; every other account is seeded. Each role gets its own sign-in page where that makes sense, and a role may ask for more than a password (the administrator does).

- **Student:** pre-orders lunch on a phone or laptop, usually between lectures and before the 10:00 cutoff, then collects a ready tray in a 15-minute pickup window instead of queueing at 13:00. Jobs: see what is cooked today and in the coming days, how many portions are left and which windows are free; place, check and cancel an order.
- **Canteen manager:** plans and publishes the daily menus at a desk. Jobs: keep the dish list, publish a menu with portions and pickup windows, read the demand forecast and the day report.
- **Counter staff:** at the pickup counter during service (12:00–15:00), on a tablet or a counter screen. Jobs: find an order, mark it picked up, and mark the missed ones as no-show once their window has ended.
- **Administrator:** manages the seeded staff accounts and the roles.

## Product Purpose

The canteen cooks too much of one dish and runs out of another, and students queue for 30 minutes at lunch. CampusCanteen moves lunch to pre-orders: students order until 10:00 and pick a 15-minute window; portion stock is enforced in real time; the kitchen sees what was ordered and a forecast of the next 5 working days. Success: students skip the queue, no dish is oversold, and the manager cooks closer to real demand.

## Positioning

A campus canteen's own pre-order service, not a delivery marketplace: one canteen, one menu per day, a hard 10:00 cutoff, pickup windows with a capacity, and portions that can never go below zero, plus a demand forecast that suggests but never decides.

## Operating Context

- The canteen's clock rules everything: "today", the 10:00 cutoff (Europe/Bucharest) and the pickup windows (by default 12 of 15 minutes from 12:00 to 15:00, 20 orders each) come from the API's settings, never from the device.
- A student has at most one active order per day; cancelling is allowed until the cutoff; an order not collected becomes a no-show after its window ends.
- Menus are published for today or later; the manager sets one portion count per dish and the windows' capacity.
- Students use phones (from 360 px wide) and laptops; the manager uses a desktop; counter staff a tablet.

## Capabilities and Constraints

- Every business rule (R1 to the latest, README §5) lives in the API; the UI shows hints (portions left, cutoff, full windows) but every refusal comes from the API's error code.
- Not in the product: payments, notifications other than three emails (the sign-up code, D53; the password-reset code, D58; the confirmation of a placed order, D63), nutrition data, more than one canteen (README §3).
- Decided for Sprint 6: each dish has a short description and the EU's 14 allergens, set by the manager and shown to students with a note that the canteen enters them (D49).
- Decided for Sprint 5: accounts and sign-in for the four roles above (a new decision revisits D10, under which a student was a random id per browser).
- Decided: counter staff and the manager share a sign-in page; students and the administrator each have their own (ADR-042); the administrator also gives the 6-digit code of an authenticator app (R17).

## Brand Commitments

- The name **CampusCanteen**.
- Nothing from the current look (D41) is binding: the redesign replaces it entirely. What the team found wrong with it: too playful for the staff's working screens, dated (a 2018–2020 startup style), and at a glance it does not read as a canteen application.
- Both a light and a dark theme.

## Evidence on Hand

- Dishes, menus, orders and the forecast's history are **SYNTHETIC** (the Seed tool; the dev database `src/CampusCanteen.Api/canteen.db`). Anything shown from them is labelled SYNTHETIC; no real students, reviews, prices or usage figures are invented.
- No photography of the canteen or its dishes exists.

## Product Principles

1. **The canteen's rules are visible before they bite:** the cutoff, the portions left and the full windows are shown before the student hits them.
2. **The API decides:** the UI never invents a rule; it explains the API's answer in plain words.
3. **Recognisably a canteen at a glance:** food, trays, the counter and lunchtime, not a generic dashboard.
4. **Calm working screens for staff:** density and clarity first for the manager, counter staff and administrator.
5. **Honest data:** synthetic data says so; the forecast is labelled a suggestion.

## Accessibility & Inclusion

WCAG 2.2 AA: visible keyboard focus, text contrast of at least 4.5:1, reduced motion respected, touch targets of at least 44 px on phones, every state readable without colour alone. Romanian, English and French speakers use it, each in their own language (D57). What was checked, how and by whom is in `DESIGN.md` (*Accessibility*, Sprint 7 item 5).
