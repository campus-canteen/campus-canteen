# Presenting CampusCanteen (Sprint 6)

A short script for showing the app live. Everything in it is **SYNTHETIC** data on your own machine.

## Before the day (once)

1. Install the .NET 11 SDK and Node.js 22.22.3+ (or 24.15+); pull `main`.
2. In `frontend/`, run `npm ci`.
3. Make fresh history for the forecast and reports (about 2 minutes). Stop the API first, then delete `src/CampusCanteen.Api/canteen.db` and run:

   ```bash
   dotnet run --project tools/CampusCanteen.Seed -- --weeks 26 --seed 42
   ```

   Do this close to the presentation: the forecast's accuracy needs recent days.
4. Make this machine's development credentials once, if `.dev-accounts.json` is not at the repository root yet: `dotnet run --project tools/CampusCanteen.Seed -- --dev-accounts` (D69). Add the administrator's `TotpSecret` from that file to an authenticator app on your phone.

## Open the app

Use two terminals at the repository root:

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

- **Accounts.** The staff emails are `manager@`, `counter@` and `admin@canteen.example`; their passwords are in `.dev-accounts.json` at the repository root. The administrator also types the 6-digit code from the authenticator app.
- **One account per browser window.** Use a normal window for the student and an InPrivate window for staff. Sign out before switching roles in the same window.
- **Student sign-up.** Only `@info.uaic.ro` emails work, for example `demo1@info.uaic.ro`. No real email is sent. To get the code, open `http://localhost:5080/api/v1/dev/mail/latest-code?to=demo1@info.uaic.ro` in another tab, or open the newest file in `.mail/`. Use a new address for every sign-up.
- **The cutoff.** Ordering for today closes at **10:00**, so steps 1 to 3 must be done before then. After 10:00 a student can still order for a later day, but the counter has nothing new for today.
- **Phones.** Show the phone layout with the browser's device mode (`F12`, then `Ctrl+Shift+M`, 360 px wide).
- **If something goes wrong,** reload the page. If a page stays empty, check that the API terminal is still running.

## The demo (about 10 minutes)

Follow this order: each step makes the data the next one shows.

### 1. Manager: a menu for today (InPrivate window, `/staff/sign-in`)

- **Menus:** *Copy from a past day*, choose a recent day and publish it for today. Then use *Copy to…* on a published menu to make tomorrow's.
- **Dishes:** open *Edit* on a dish and show the description and the 14 allergen chips. Show the table and *Export CSV*.
- **The rail:** fold the side rail to icons and open it again; it remembers the choice.

### 2. Student: sign up and order (normal window)

- **Sign up:** *Create an account*. Show the password's *Show* button and *Confirm password*, then the second step with the emailed code (see *Useful to know*).
- **Menu:** each dish shows its description (*More* / *Less*) and its allergens in words, with the allergen note above the dishes. Add two dishes and place the order; the ticket prints in.
- **My orders:** open the order, then *Change order*: change a quantity and the pickup window, then save. A change is allowed until the cutoff.

### 3. Counter (InPrivate, sign out first, `counter@`)

- Today's orders are a table. Place another order in the student window: within 30 seconds it appears here with no click, and *Updated* changes.
- Mark one order *Picked up*. *No-show* is allowed only after the order's pickup window (from 12:00), so in the morning just point it out.

### 4. Manager again: the numbers

- **Today:** a dashboard of today's orders. On any chart, use *Show as* to switch it to a pie or other forms; the choice is remembered.
- **Reports:** *Day*, then *Period*: pick two weeks to show totals, the days as a chart and each dish as a table, with *Export CSV*.
- **Forecast:** the week's forecast per dish, then *How accurate it has been*: the forecast against what was really ordered over the last 10 days.

### 5. Administrator (InPrivate, sign out first, `/admin/sign-in`)

- Sign in with the password and the authenticator code.
- Show the staff accounts as a table, and download the forecast log as CSV.

### 6. Close

Show one page on a phone width (the drawer slides in), then hand back to the slides.
