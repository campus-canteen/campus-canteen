*[CampusCanteen](../../README.md) · README §17 · [all chapters](../../README.md#chapters)*

# 17. Getting started

> Every command below works today.

**Prerequisites:** .NET 11 SDK (11.0.100 or a later 11.0 band, D50), Git, Postman (or `npm i -g newman`), [k6](https://github.com/grafana/k6/releases) (`2.4.0`, optional, for the HTTP load test, D72), Node.js **22.22.3+ or 24.15+** for the frontend (Angular 22's requirement).

## Run the API and import the Postman collection

1. Run the API: `dotnet run --project src/CampusCanteen.Api` (it listens on `http://localhost:5080`). At startup it creates `canteen.db`, or applies the migrations it has not had yet (D23). A `canteen.db` from before Sprint 5 (made without migrations) stops the start with "table already exists": delete it once.
- **Development credentials, once per machine (D69, F8):** no staff password or TOTP secret is in the repository. Before the first run, from the repository root: `dotnet run --project tools/CampusCanteen.Seed -- --dev-accounts`. It writes two gitignored files there: `.dev-accounts.json` (the three staff accounts, each with a random password, and the administrator's random TOTP secret; the API reads it in Development, the end-to-end tests too) and `.dev-accounts.postman_globals.json` (the same values for Postman and Newman). It never overwrites them; `--force` makes new ones (every session ends, and the authenticator needs the new secret). Without the file, the API in Development does not start, and says this command. CI makes new random ones for every run.
- **Sign-in (D42):** in Development the API seeds three SYNTHETIC staff accounts from `.dev-accounts.json` (`manager@`, `counter@` and `admin@canteen.example`; their passwords are in that file). The administrator also gives a 6-digit code (R17): add the file's `TotpSecret` to an authenticator app (most take a key typed by hand). At every start an account that already exists takes the file's password, when its own no longer matches, and its secret (D69), so a database made before keeps working: a staff password changed in the UI goes back to the file's at the next start. Students sign up with a code sent to their email (routes 32 and 33, D53). Postman and Newman keep the sign-in cookie between requests by themselves.
- **Sign-up codes (D53):** in Development no email leaves the machine: each one is a file in `.mail/` at the repository root (`Email:PickupDirectory`, gitignored), and `GET http://localhost:5080/api/v1/dev/mail/latest-code?to=<email>` answers the last code sent to an address. Only `@info.uaic.ro` emails sign up (R23). Outside Development, either `Email:Mode` `GmailApi` with `Email:Gmail` (below), or `Smtp` with `Email:Smtp:Host`, `Port`, `Security` (`StartTls`, `SslOnConnect` or `None`), `UserName` and `Email:From`, and the password as `Email__Smtp__Password` in the environment or in user secrets, never in a committed file: the API does not start with a setting missing, and its log names which. One line of its log at startup says where email goes.
- **Real email on your machine (D55, D56):** the code goes through Gmail's API from the team account (Gmail refuses its SMTP sign-in from us, D56). Ask M1, through a private channel, for the OAuth client's id and secret and a refresh token (never put them in a file of the repository), store them once on your machine, then start the API with the `http-live-mail` profile, which sends through Gmail and maps no development mail route. Type each value inside the quotes, with nothing around it:

   ```bash
   dotnet user-secrets set "Email:From" "team-account@gmail.com" --project src/CampusCanteen.Api
   dotnet user-secrets set "Email:Gmail:ClientId" "the client id" --project src/CampusCanteen.Api
   dotnet user-secrets set "Email:Gmail:ClientSecret" "the client secret" --project src/CampusCanteen.Api
   dotnet user-secrets set "Email:Gmail:RefreshToken" "the refresh token" --project src/CampusCanteen.Api
   dotnet run --project src/CampusCanteen.Api --launch-profile http-live-mail
   ```

  `Email:From` is the team account's own address. To show a name too, write `CampusCanteen` followed by the address between `<` and `>`; without the brackets the API refuses to start. Sign up on `/register` with an `@info.uaic.ro` address; the code may land in the spam folder the first time. A refused token or no answer is `Email.SendFailed` (503) on the page, and the API's log says why. Every other way of running the API (the `http` profile, CI, Newman, the end-to-end tests) keeps the pickup folder.
- **A new refresh token every 7 days (D56):** the Google app stays in *Testing*, so its token lasts 7 days, after which the log says `invalid_grant`. M1 (or whoever holds the team account) gets a new one: open https://developers.google.com/oauthplayground signed in as the team account, the gear icon → *Use your own OAuth credentials* (the client's id and secret), in Step 1 the scope `https://www.googleapis.com/auth/gmail.send` → *Authorize APIs*, in Step 2 *Exchange authorization code for tokens*, then store the *Refresh token* with the third command above. The Google side itself (the Cloud project `CampusCanteen` with the Gmail API, its consent screen in Testing with the team account as test user, a *Web application* client whose redirect URI is `https://developers.google.com/oauthplayground`) is set up once.
- **Card top-ups (D67):** in Development `Stripe:Mode` is `Fake`: *Continue to payment* on the *Wallet* page pays at once, with no card and no Stripe account (route 48). **For Stripe's real test page on your machine:** make a free Stripe account and stay in its test mode (a sandbox); copy the *Secret key* (`sk_test_…`) from its API keys page; install the [Stripe CLI](https://docs.stripe.com/stripe-cli) and run `stripe login`. Store the keys once, typed in your own terminal and never in a file of the repository, then run three things side by side: the listener, the API with the `http-stripe` profile, and the frontend:

   - **Development credentials, once per machine (D69, F8):** no staff password or TOTP secret is in the repository. Before the first run, from the repository root: `dotnet run --project tools/CampusCanteen.Seed -- --dev-accounts`. It writes two gitignored files there: `.dev-accounts.json` (the three staff accounts, each with a random password, and the administrator's random TOTP secret; the API reads it in Development, the end-to-end tests too) and `.dev-accounts.postman_globals.json` (the same values for Postman and Newman). It never overwrites them; `--force` makes new ones (every session ends, and the authenticator needs the new secret). Without the file, the API in Development does not start, and says this command. CI makes new random ones for every run.
   - **Sign-in (D42):** in Development the API seeds three SYNTHETIC staff accounts from `.dev-accounts.json` (`manager@`, `counter@` and `admin@canteen.example`; their passwords are in that file). The administrator also gives a 6-digit code (R17): add the file's `TotpSecret` to an authenticator app (most take a key typed by hand). At every start an account that already exists takes the file's password, when its own no longer matches, and its secret (D69), so a database made before keeps working: a staff password changed in the UI goes back to the file's at the next start. Students sign up with a code sent to their email (routes 32 and 33, D53). Postman and Newman keep the sign-in cookie between requests by themselves.
   - **Sign-up codes (D53):** in Development no email leaves the machine: each one is a file in `.mail/` at the repository root (`Email:PickupDirectory`, gitignored), and `GET http://localhost:5080/api/v1/dev/mail/latest-code?to=<email>` answers the last code sent to an address. Only `@info.uaic.ro` emails sign up (R23). Outside Development, either `Email:Mode` `GmailApi` with `Email:Gmail` (below), or `Smtp` with `Email:Smtp:Host`, `Port`, `Security` (`StartTls`, `SslOnConnect` or `None`), `UserName` and `Email:From`, and the password as `Email__Smtp__Password` in the environment or in user secrets, never in a committed file: the API does not start with a setting missing, and its log names which. One line of its log at startup says where email goes.
   - **Real email on your machine (D55, D56):** the code goes through Gmail's API from the team account (Gmail refuses its SMTP sign-in from us, D56). Ask M1, through a private channel, for the OAuth client's id and secret and a refresh token (never put them in a file of the repository), store them once on your machine, then start the API with the `http-live-mail` profile, which sends through Gmail and maps no development mail route. Type each value inside the quotes, with nothing around it:

     ```bash
     dotnet user-secrets set "Email:From" "team-account@gmail.com" --project src/CampusCanteen.Api
     dotnet user-secrets set "Email:Gmail:ClientId" "the client id" --project src/CampusCanteen.Api
     dotnet user-secrets set "Email:Gmail:ClientSecret" "the client secret" --project src/CampusCanteen.Api
     dotnet user-secrets set "Email:Gmail:RefreshToken" "the refresh token" --project src/CampusCanteen.Api
     dotnet run --project src/CampusCanteen.Api --launch-profile http-live-mail
     ```

     `Email:From` is the team account's own address. To show a name too, write `CampusCanteen` followed by the address between `<` and `>`; without the brackets the API refuses to start. Sign up on `/register` with an `@info.uaic.ro` address; the code may land in the spam folder the first time. A refused token or no answer is `Email.SendFailed` (503) on the page, and the API's log says why. Every other way of running the API (the `http` profile, CI, Newman, the end-to-end tests) keeps the pickup folder.
   - **A new refresh token every 7 days (D56):** the Google app stays in *Testing*, so its token lasts 7 days, after which the log says `invalid_grant`. M1 (or whoever holds the team account) gets a new one: open https://developers.google.com/oauthplayground signed in as the team account, the gear icon → *Use your own OAuth credentials* (the client's id and secret), in Step 1 the scope `https://www.googleapis.com/auth/gmail.send` → *Authorize APIs*, in Step 2 *Exchange authorization code for tokens*, then store the *Refresh token* with the third command above. The Google side itself (the Cloud project `CampusCanteen` with the Gmail API, its consent screen in Testing with the team account as test user, a *Web application* client whose redirect URI is `https://developers.google.com/oauthplayground`) is set up once.
   - **Notifications (D70):** a background service runs every 30 s with the API: 30 minutes before the cutoff it reminds students of a cart not yet ordered (R42), and it sends the emails students chose in *Profile* (R40). In Development they land in `.mail/` like every email; with `http-live-mail` they go through Gmail. Its settings are under `Notifications` (`DispatcherEnabled`, `TickSeconds`, `ReminderLeadMinutes`, `EmailsPerTick`, `MaxEmailAttempts`); `Notifications__DispatcherEnabled=false` turns it off. To see a reminder locally, run the API with a later cutoff (`http-late-cutoff`, 23:59), save a cart for today and wait until 23:29.
   - **Card top-ups (D67):** in Development `Stripe:Mode` is `Fake`: *Continue to payment* on the *Wallet* page pays at once, with no card and no Stripe account (route 48). **For Stripe's real test page on your machine:** make a free Stripe account and stay in its test mode (a sandbox); copy the *Secret key* (`sk_test_…`) from its API keys page; install the [Stripe CLI](https://docs.stripe.com/stripe-cli) and run `stripe login`. Store the keys once, typed in your own terminal and never in a file of the repository, then run three things side by side: the listener, the API with the `http-stripe` profile, and the frontend:


     ```bash
     dotnet user-secrets set "Stripe:SecretKey" "the sk_test_ key" --project src/CampusCanteen.Api
     stripe listen --events checkout.session.completed --forward-to localhost:5080/api/v1/payments/stripe/webhook
     # it prints "Your webhook signing secret is whsec_...": store it too, once
     dotnet user-secrets set "Stripe:WebhookSecret" "the whsec_ secret" --project src/CampusCanteen.Api
     dotnet run --project src/CampusCanteen.Api --launch-profile http-stripe
     ```

  Then top up 50 RON on *Wallet* with the test card `4242 4242 4242 4242`, any future date, any CVC. The listener shows the event answered with 200 and the balance follows within seconds. Without the listener, the payment succeeds at Stripe but no money reaches the wallet. The API's log says at startup who takes card payments. A live key (`sk_live_…`) stops the API from starting in every mode. Every other way of running the API (the `http` profile, CI, Newman, the end-to-end tests) keeps the fake provider, even with the keys stored. Outside Development card top-ups are `Off` unless `Stripe:Mode` is `Test` with the two keys and `Stripe:ReturnUrl` (the UI's wallet page).
- **Deploying outside Development (D69):** HTTPS is required there (`Security:RequireHttps`, unset in `appsettings.json`, means everywhere but Development; the integration tests set it to `false`, since their test server speaks plain HTTP). Serve HTTPS on port 443, or set `HttpsRedirection:HttpsPort` to the port the redirect should name. Behind a reverse proxy that ends TLS, set `ForwardedHeaders:Enabled` to `true` and list the proxy under `ForwardedHeaders:KnownProxies` (addresses) or `KnownNetworks` (CIDR ranges); nothing else is believed, not even this machine's loopback.
2. In Postman, **Import** `postman/CampusCanteen.postman_collection.json` and `postman/local.postman_environment.json`, and import `.dev-accounts.postman_globals.json` as the globals (the staff passwords and the TOTP secret, D69).
3. Select the `CampusCanteen local` environment (`baseUrl` = `http://localhost:5080`) and run the whole collection, or any one top-level folder, in order. It creates its own data and asks the API for the next free dates, so it can be re-run against the same API as often as you like.

From the command line, with Newman instead of Postman:

```bash
newman run postman/CampusCanteen.postman_collection.json -e postman/local.postman_environment.json -g .dev-accounts.postman_globals.json
```

For the live hard-rule demo, with the Development API running, Newman installed and this machine's credentials made (it reads the same globals file), from the repository root (`-ExecutionPolicy Bypass` because Windows' default policy does not run a local script; it applies to this run only):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File postman/run-hard-rule-demo.ps1
```

The runner creates uniquely named SYNTHETIC demo data, waits until both signed-in students are ready at a local rendezvous, then releases their orders together. Expect one `201`, one `409 DailyMenu.SoldOut` or `409 Concurrency.Conflict`, and `portionsLeft: 0`; the runner fails if the requests did not overlap or if either outcome differs.

## Run the HTTP load test (k6, D72)

1. Install k6 once (same version pinned in CI, `2.4.0`):
   - **Windows:** `winget install k6 --source winget` (or the `.msi` / `.zip` from [k6 releases](https://github.com/grafana/k6/releases)).
   - **macOS / Linux:** `brew install k6` or the binary from [k6 releases](https://github.com/grafana/k6/releases).
2. Make sure `.dev-accounts.json` exists (`dotnet run --project tools/CampusCanteen.Seed -- --dev-accounts`) and the Development API is running on `http://localhost:5080`.
3. From the repository root:

```bash
k6 run load/order-rush.js
```

Optional environment variables: `BASE_URL` (defaults to `http://localhost:5080`), `DEV_ACCOUNTS` (defaults to `../.dev-accounts.json` relative to `load/`), and `K6_SUMMARY_MD` (writes a Markdown summary table to that path, as CI does for `$GITHUB_STEP_SUMMARY`). The script is re-runnable: running it twice in a row against the same API must pass both times (§9.3, §11).

## Run the frontend

1. Start the API (above); it must listen on `http://localhost:5080`.
2. `cd frontend`, then `npm ci` (once per clone, and after `package-lock.json` changes).
3. `npm start`, then open `http://localhost:4200`. A student creates an account on the sign-in page (*Create an account*) and orders; the manager signs in at `/staff/sign-in` (`manager@canteen.example`, the development password in `.dev-accounts.json`) to create dishes and publish a menu; counter staff there too, the administrator at `/admin/sign-in` (§8.5). `npm run build` makes the production build in `frontend/dist/`.

- **After 10:00:** today is closed (R1), but a student can order for any later day with a published menu. To order for *today* while testing, run the API with the late-cutoff profile instead of editing `appsettings.json` (so a test value is never committed): `dotnet run --project src/CampusCanteen.Api --launch-profile http-late-cutoff` (cutoff 23:59; in Visual Studio or Rider, pick `http-late-cutoff` from the run menu). Any other cutoff: set `Canteen__OrderCutoffLocal` in the environment. The UI reads the cutoff from the API (D31).
- **Another language (D57):** the app starts in the browser's language when it is Romanian or French, else English; choose another with the switch on a sign-in page, in Me or at the foot of the staff rail (it reloads the page and keeps the cart). To start over from the browser's language, remove `cc.language` from the site's local storage.
- `npm ci` prints no deprecation warning and `npm audit` reports 0 vulnerabilities (D32, D33).

## Run the frontend tests

1. Specs: `cd frontend`, then `npm test` (Vitest, once, with a coverage summary; no browser needed). `npm run test:watch` re-runs on save.
   Translations: `npm run i18n:check` lists every text with no Romanian or French translation, or with other placeholders than the English, and fails if there is one (D57); add the missing ids to `src/locale/messages.ro.json` and `messages.fr.json`.
   Lint: `npm run lint` (ESLint with angular-eslint, D69) must end with no error and no warning; CI runs it before the build.
2. End to end: `npx playwright install chromium` once (or set `E2E_CHANNEL=chrome` or `msedge` to use an installed browser), then `npm run e2e`. It starts the API on a fresh temporary database and the dev server, unless they are already running. The tests sign the staff in with this machine's `.dev-accounts.json` (§17, D69; `E2E_DEV_ACCOUNTS` points at another), so make it first.
3. The late run: `npm run e2e:late` (with the same `E2E_CHANNEL`). It starts its own API with a 23:59 cutoff on another fresh database, so stop any API on port 5080 first; it refuses to reuse one.

## Run the tests and get the coverage report

1. Run all tests: `dotnet test`
2. Collect coverage of the domain and handlers: `dotnet test --collect:"XPlat Code Coverage" --settings tests/coverage.runsettings --results-directory coverage/raw`
3. Restore ReportGenerator, `dotnet-ef` and `dotnet-stryker` (local tools, once per clone): `dotnet tool restore`
4. Build the report: `dotnet reportgenerator -reports:"coverage/raw/**/coverage.cobertura.xml" -targetdir:coverage/report -reporttypes:"Html;TextSummary"`
5. Open `coverage/report/index.html` (or read `coverage/report/Summary.txt`). Delete `coverage/raw/` first for a clean report. The report stays local (D46); a CI run's copy is its `coverage-report` artifact.

## Run mutation testing locally (D71)

1. Restore local tools once per clone: `dotnet tool restore`
2. Run `dotnet stryker` **from each configured test project's folder, never from the repository root** (at the root Stryker finds `CampusCanteen.slnx`, switches to solution mode and refuses `--test-project`):

```bash
# Domain (~5 min)
cd tests/CampusCanteen.Domain.Tests
dotnet stryker

# API handlers (~2 min)
cd ../CampusCanteen.Api.Tests
dotnet stryker
```

Each run writes its HTML and Markdown reports under `StrykerOutput/` (gitignored).

- **Windows / Visual Studio note:** if Stryker fails during project analysis with `"Failed to identify target frameworks"` and `MSB4276`, the machine has an older Visual Studio installation than the .NET 11 SDK (Buildalyzer picks Visual Studio's MSBuild whenever it finds one). Update Visual Studio to a version that supports .NET 11 (or remove the older Visual Studio / Build Tools so Stryker falls back to `dotnet build`), or run the `Mutation testing` workflow on GitHub Actions (`ubuntu-latest` has no Visual Studio).

## Full setup

```bash
git clone [https://github.com/IntCommandNew/campus-canteen.git](https://github.com/IntCommandNew/campus-canteen.git)
cd campus-canteen

dotnet build
dotnet test

# 1. generate SYNTHETIC history (26 weeks, fixed seed) into src/CampusCanteen.Api/canteen.db; about 2 minutes.
#    Options: --weeks 1..52, --seed n, --exam-weeks 1-based,comma-separated, --db <path>, --settings <appsettings.json>.
#    The default exam dip is weeks 5 and 6; --exam-weeks overrides it. It refuses a range that already
#    has menus: stop the API and delete canteen.db first.
dotnet run --project tools/CampusCanteen.Seed -- --weeks 26 --seed 42

# 2. compare SSA with the baseline on that history: MAE by week and weekday, and which one wins (read-only, seconds).
#    Options: --weeks 1..20, --window n / --windows n,n, --series n / --series-lengths n,n,
#    --rank n|auto / --ranks n|auto,n, --db <path>, --settings <appsettings.json>.
dotnet run --project tools/CampusCanteen.Evaluate -- --weeks 6

# 3. run the API (it fits SSA on the current data at every forecast request, D36)
dotnet run --project src/CampusCanteen.Api
```

**Configuration** (`src/CampusCanteen.Api/appsettings.json`). `Ai:Provider` is `MlNet` (SSA), `Baseline` or `Fake`; the committed value stays `Baseline` after the Sprint 5 sweep (D44, §10.6), and `Ai__Provider=MlNet` in the environment tries SSA locally. `Ai:WindowSize`, `Ai:SeriesLength` and nullable `Ai:Rank` configure the SSA variant and are validated at startup; `Ai:HistoryWorkingDays` must be at least twice the window plus one. `Ai:HostLabel` names your machine in the forecast log (§10.8), so set it to something like "M1 laptop". `CanteenOptions` binds every `Canteen` key and validates them at startup, so a bad value stops the API before it serves: `TimeZone` must be a time-zone id known to the machine, `OrdersPageSize` is 1..100, `PickupWindowMinutes` 1..180, `MaxOrdersPerWindow` 1..1000, `MaxShareOfDishPercent` 1..100 (R29, D61), `SignInFailuresPerEmail` 1..100, `SignInFailuresPerAddress` 1..10000 and `SignInLockMinutes` 1..1440 (R30, D62; `appsettings.Development.json` raises the address's count to 500, since Newman and the end-to-end tests fail sign-ins on purpose, all from `localhost`, and 50 would lock it after a few runs), and `PickupEndLocal` must come after `PickupStartLocal` by a whole number of windows (D3). The pickup keys are the defaults the manager's Menus page builds a new menu's slots from; the Seed tool keeps its own 12 windows from 12:00, part of its SYNTHETIC model.

```json
{
  "ConnectionStrings": { "Canteen": "Data Source=canteen.db" },
  "Canteen": {
    "TimeZone": "Europe/Bucharest",
    "OrderCutoffLocal": "10:00",
    "PickupStartLocal": "12:00",
    "PickupEndLocal": "15:00",
    "PickupWindowMinutes": 15,
    "MaxOrdersPerWindow": 20,
    "MaxShareOfDishPercent": 20,
    "OrdersPageSize": 20,
    "SignInFailuresPerEmail": 5,
    "SignInFailuresPerAddress": 50,
    "SignInLockMinutes": 15,
    "Holidays": [ "2026-06-01", "2026-11-30", "2026-12-01", "2026-12-25", "2026-12-26", "2027-01-01", "2027-01-02", "2027-01-06", "2027-01-07" ]
  },
  "Ai": {
    "Provider": "Baseline",
    "WindowSize": 10,
    "SeriesLength": 60,
    "Rank": null,
    "HistoryWorkingDays": 130,
    "HostLabel": "unnamed"
  }
}
```
