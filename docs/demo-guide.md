# Presenting CampusCanteen (Sprint 7 and Sprint 8)

A script for showing the app live in about 15 minutes. Everything in it is **SYNTHETIC** data on your own machine. Sprint 7's work (three languages, the QR ticket, ratings) and Sprint 8's (the wallet, the profile, notifications, the spending page) are shown in one run, in the order the data builds up.

## The day before

1. Pull `main`; in `frontend/` run `npm ci`.
2. **Fresh history** (about 2 minutes), close to the presentation, because the forecast's accuracy needs recent days. Stop the API, delete `src/CampusCanteen.Api/canteen.db` and run:

   ```bash
   dotnet run --project tools/CampusCanteen.Seed -- --weeks 26 --seed 42
   ```

   The history has SYNTHETIC ratings, so the period report's *Liked* column has data. It has **no student accounts**: the student signs up live.
3. **Development credentials**, once per machine, if `.dev-accounts.json` is not at the repository root: `dotnet run --project tools/CampusCanteen.Seed -- --dev-accounts` (D69). Add the administrator's `TotpSecret` from that file to an authenticator app on your phone.
4. **Real email (optional).** The default needs no email: the sign-up code is read from a page (see *Useful to know*). To show a real email (the code, or the order confirmation), start the API with `--launch-profile http-live-mail` instead. It needs the Gmail refresh token, which **lasts 7 days** (the Google app is in Testing mode, D56): check it the day before with *Forgot password* for your own student address. *Could not be sent* on the page, or `invalid_grant` in the API's log, means the token expired: renew it as README §17 says.

## Open the app

Two terminals at the repository root:

```bash
# 1. the API (http://localhost:5080)
dotnet run --project src/CampusCanteen.Api

# 2. the UI (http://localhost:4200)
cd frontend
npm start
```

Open `http://localhost:4200` once the second terminal says it is ready.

## Close the app

1. Press `Ctrl+C` in both terminals.
2. Check that nothing is left running: `tasklist | findstr /i "CampusCanteen node.exe"`.
3. End any leftover process in Task Manager.

## Useful to know

- **Accounts.** The staff emails are `manager@`, `counter@` and `admin@canteen.example`; their passwords are in `.dev-accounts.json`. The administrator also types the 6-digit code from the authenticator app.
- **One account per browser window.** A normal window for the student, an InPrivate window for staff. Sign out before switching roles in the same window.
- **Student sign-up.** Only `@info.uaic.ro` emails, for example `demo1@info.uaic.ro`; a new address for every sign-up. With the default profile no email is sent: open `http://localhost:5080/api/v1/dev/mail/latest-code?to=demo1@info.uaic.ro` in another tab to read the code.
- **The cutoff.** Ordering for today closes at **10:00**, so the orders and the pickup (steps 1 to 5) must happen before then. A *no-show* can be marked only after the order's pickup window (12:00), so in the morning just point it out. Never present with `http-late-cutoff` (it moves the cutoff to 23:59 for tests).
- **The card top-up** uses the fake provider in Development: it pays at once, with no Stripe keys, so it works on any machine. Real Stripe test mode needs the Stripe CLI listener and the `http-stripe` profile (README §17); skip it live.
- **Languages.** The switch (RO, EN, FR) is on the sign-in pages and in *Me*. Pick one language before you start and keep it, except in step 2, where it is the point.
- **Phones.** Show the phone layout with the browser's device mode (`F12`, then `Ctrl+Shift+M`, 360 px wide).
- **If something goes wrong,** reload the page. If a page stays empty, check that the API terminal is still running.

## The demo (about 15 minutes)

Each step makes the data the next one shows.

### 1. Manager: a menu for today (InPrivate window, `/staff/sign-in`)

- **Menus:** *Copy from a past day*, choose a recent day and publish it for today; then *Copy to…* makes tomorrow's.
- **Dishes:** the table shows *Liked (30 days)*, the share of thumbs up, beside each dish (Sprint 8). *Edit* shows the description and the 14 allergen chips; *Export CSV*.

### 2. Student: sign up, in three languages (normal window)

- Switch the sign-in page between Romanian, English and French, and leave it on the language of the rest of the demo.
- **Sign up:** *Create an account*, the password's *Show* button, *Confirm password*, then the second step with the emailed code.
- **Menu:** the allergen filter hides dishes by allergen (remembered). Each dish has a description and its allergens in words; a dish allows only a share of the portions per order.

### 3. Student: the wallet, then an order

- **Wallet:** the balance is 0. Say that it can never go below zero and that every movement is kept in a ledger.
- **Top up by card** (fake provider): press *50 RON*, then *Continue to payment*, then *Pay* in the dialog; no card is asked and the balance follows within seconds, and the **bell** shows *Your card top-up … is in your wallet* (Sprint 8's notifications).
- On the menu, add two dishes with *Add to cart*. The ticket asks *Pay with*: *My wallet* (charged now) or *At the counter* (cash on pickup). Choose *My wallet* and press *Place pre-order*; the ticket prints in with its **QR code**.
- **My orders:** open the order, *Change order*, change a quantity and the pickup window, save: the wallet is charged or refunded by the difference. Cancelling would refund it all.

### 4. Counter (InPrivate, sign out first, `counter@`)

- Today's orders are a table that refreshes itself: place a second order in the student window and it appears within 30 seconds.
- **Scan:** press *Scan ticket*, allow the camera, point the camera at the QR code on the student's ticket (or show it on the phone). The order's row is highlighted with the focus on *Picked up*. Press it.
- **Top up / Pay out:** *Top up* asks for the student's email and an amount in RON (take the cash first); *Pay out* hands back the whole balance and leaves the wallet empty. Show a top-up, then a payout.
- A *no-show* (and its *Undo*) only after 12:00: point it out.

### 5. Student again: rating, spending, notifications

- **My orders** → the picked-up order: *How was it?* gives thumbs up or down for each dish (changeable for 7 days).
- **Spending:** per month, *By wallet* and *At the counter*, and *Dishes you paid most for* (Sprint 8's new page, from the real orders).
- **Notifications:** the bell's centre, *mark as read*, one or all. A top-up or payout at the counter shows here too. Say what else it holds: the waitlist (*Tell me when it's back* on a sold-out dish; no portion is held), the reminder 30 minutes before the cutoff to a student with a saved cart and no order, and a no-show. *Me* → *Also by email* chooses which kinds also go by email.
- **Me:** the name, *Language* (kept for every email), *Allergens* (saved to the account); *Your data* → *Download my data* (one JSON file) and, to be said not done, *Delete my account*, which needs the password and is refused while an order is to collect or the wallet holds money.

### 6. Manager again: the numbers

- **Today:** the dashboard now includes the **takings**, *From wallets* and *At the counter*. On any chart, *Show as* switches to a pie or other forms; the choice is remembered.
- **Reports:** *Day*, then *Period*: two weeks with totals, a chart, a table per dish with *Liked* and *Ratings* and *Export CSV*.
- **Forecast:** the week's forecast per dish, with *Liked (30 days)* beside each dish (it does not change the forecast), then the *Accuracy* chip: *How accurate it has been*, forecast against what was ordered.

### 7. Administrator (InPrivate, sign out first, `/admin/sign-in`)

- Sign in with the password and the authenticator code.
- *Staff accounts* as a table (create, deactivate, reset a staff password) and the forecast log as CSV. *Students* searches the students and deactivates or reactivates one.

### 8. Close: how it was checked

One page on a phone width (the drawer slides in). Then back to the slides for the checks: 100 % line and branch coverage, mutation testing with Stryker.NET (84 % of the domain's mutants killed, 94 % of the handlers'), the k6 order rush over HTTP (no dish oversold, no wallet below zero), Newman and the end-to-end tests in CI.

## If a step fails

- **No menu for today:** step 1 was skipped or the cutoff passed; publish one for tomorrow and order for tomorrow.
- **The code does not arrive:** read it from the page in *Useful to know*; with `http-live-mail`, check the token.
- **The scan finds nothing:** it only finds today's orders; close it and type part of the name in *Find a student*.
- **A wrong sign-in five times locks that email for 15 minutes** (R30): restart the API to clear it.
