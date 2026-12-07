# ADR-042: Accounts and roles: everyone signs in

- **Status:** Accepted (the scope; the mechanism decided in step B1, the roles on every route in step B2, the sign-in pages in step B3, the administrator in step B4a and its staff accounts page in step B4b, all 24 Nov 2026, below; complete)
- **Date:** 2026-11-23 (Sprint 5)
- **README:** §15 D42 · §3 · §5 R16, R17, R18 · §7 · §8.5 · §12 Sprint 5
- **Supersedes:** [ADR-010](010-student-identity-without-authentication.md)
- **Amended by:** [ADR-053](053-student-email-verification.md) (students sign up only with a university email, and the account is added after a code sent to it is verified); [ADR-058](058-password-change-and-reset.md) (passwords changed by their owner and reset; a changed password ends every other session); [ADR-062](062-a-limit-on-wrong-sign-ins.md) (5 wrong sign-ins for one email in 15 minutes lock its sign-in, R30)

## Context

Since Sprint 0 authentication was out of scope (§3) to protect the deadline: a student was a `studentId` in the request, kept per browser in `localStorage` (D10), and the manager and staff endpoints were open. The Sprint 5 UI overhaul plans the app's pages for what comes next (proper student, manager, counter and admin areas), and M1 brought accounts into scope so that those areas are real and the open endpoints are closed.

## Decision

- **Everyone signs in.** Four roles: **student**, **canteen manager** (today's "publisher"), **counter staff** and **administrator**.
- **Only students create their own account** (register). Every other account is seeded; the administrator manages staff accounts and roles.
- **Separate sign-in pages by role where that makes sense**, and a role may ask for more than a password: the administrator does.
- **The API enforces roles:** a student acts only on their own orders; menu, dish, forecast and report routes need the manager; `MarkPickedUp` and `MarkNoShow` need counter staff (or the manager); account management needs the administrator. The `studentId` in requests is replaced by the signed-in student.
- **Decided in the implementation PR, then recorded here:** the token or cookie mechanism, password hashing, the administrator's extra sign-in data, whether manager and counter staff share a sign-in page, the new routes and error codes (README §7), and the schema change (a migration M1 creates).

## Consequences

- §3 no longer lists authentication as out of scope; risk 7 is updated.
- The frontend's per-browser student id (`StudentIdentity`) goes away; every order belongs to an account.
- Backend work in Sprint 5 grows: accounts, roles on every route, tests, Postman requests for every new error code.
- Seeded staff accounts are **SYNTHETIC** and their passwords are for development only.

## Mechanism (step B1, 24 Nov 2026, chosen by M1)

- **An HTTP-only cookie, not a bearer token.** `CampusCanteen.Auth`, `HttpOnly`, `SameSite=Strict`, `Secure` when the request is HTTPS, 14 days with sliding expiration; ASP.NET Core's cookie authentication, encrypted with Data Protection. The frontend reaches the API on the same origin (the dev server's proxy), so the browser sends the cookie by itself and no token is ever readable by JavaScript; Postman, Newman and the integration tests' `HttpClient` keep it the same way. Rejected: a JWT bearer token (a signing key to manage, a token stored in the browser where any XSS can read it, every client copying it into a header, and no real sign-out).
- **CSRF:** `SameSite=Strict` keeps the cookie off every request another site starts, and every endpoint takes JSON, which a cross-site form cannot send without a CORS preflight the API never allows. No antiforgery token for now.
- **Passwords:** ASP.NET Core Identity's `PasswordHasher` only (PBKDF2 with HMAC-SHA512, a random salt, 100 000 iterations, all in one string), behind the domain's `IPasswordHasher`. Identity's user stores and UI are not used. 8 to 128 characters, no composition rules (NIST SP 800-63B).
- **Who registers:** students only, with email, name and password; any valid email (no university domain). One account per email, compared case-insensitively (R15). Registering does not sign in.
- **One sign-in route for every role**, `POST /api/v1/auth/sign-in`; the answer carries the role, so each sign-in page (B3) can send the account to its area. An unknown email, an empty field and a wrong password all get `Account.InvalidCredentials` (401), so the route never says which part was wrong. (Registering does say an email is taken, `Account.EmailTaken`: the usual trade-off for a usable form.)
- **Routes and codes:** `POST /api/v1/accounts/register` (201), `POST /api/v1/auth/sign-in` (200), `POST /api/v1/auth/sign-out` (204, always), `GET /api/v1/auth/me` (200; 401 `Auth.SignInRequired` without a valid cookie). New `ErrorType.Unauthorized` (401); the cookie handler answers 401 and 403 instead of redirecting, and the HTTP layer gives them the codes `Auth.SignInRequired` and `Auth.Forbidden` (README §7).
- **The cookie holds** the account's id and role only; `GET /me` reads the rest from the database.
- **Seeded staff accounts:** `Accounts:Seed` in `appsettings.Development.json` (committed, SYNTHETIC, development passwords that are public by design): a manager, a counter staff member and an administrator, made at startup when missing and never changed afterwards. No other environment has the section, so nothing is seeded there. An entry the domain refuses stops the API at startup.
- **Schema:** table `Accounts` (`Id`, `Email` unique `NOCASE`, `Name`, `PasswordHash`, `Role` as a number), migration `Accounts` created by M1.
- **Not in B1:** roles on the other routes (B2: until then they stay open), the sign-in pages (B3), the administrator's extra sign-in data and staff account management (B4).

## Roles on every route (step B2, 24 Nov 2026, chosen by M1)

- **Every route needs a signed-in account** except registering, signing in and out, and `GET /api/v1/canteen/settings` (the canteen's clock, which a sign-in page may show). It is required on the `/api/v1` route group and on the brief's `/api` alias, not as a fallback policy, so an unknown route stays a 404 `Request.UnknownRoute` instead of turning into a 401.
- **Three role policies** (`Api/Common/Auth/Policies.cs`), each slice adding its own in its `Map`: **Student** (place an order, cancel their own, read their own), **Manager** (dishes and menus written, the day report, the forecast on both routes), **CounterStaff** (pickup, no-show). A route with no role policy (reading dishes and menus, `GET /auth/me`) is open to every signed-in role. The full matrix is README §7 *Who may call it* and R16.
- **Pickups and no-shows are counter staff only** (confirmed by M1). This narrows the Decision above, which said "counter staff (or the manager)".
- **The administrator runs no canteen work:** only what every signed-in role may do, until B4 adds account management. Least privilege: the administrator's account is the one worth stealing.
- **The student is the signed-in account.** `PlaceOrder`'s body has no `studentId` (one sent anyway is ignored), and the student's orders moved from `GET /api/v1/students/{studentId}/orders` to **`GET /api/v1/me/orders`**. A student cancelling another student's order gets **404 `Order.NotFound`**, not 403, so order ids cannot be probed.
- **Expiry follows the canteen's clock:** the cookie handler reads the same `TimeProvider` as the rules, so 14 days without a request on the test clock is an expired sign-in (a test proves it).
- **The frontend until B3:** it sends no `studentId` and reads `/me/orders`; `StudentIdentity` is gone. With no sign-in page yet, the UI works only in a browser that holds a cookie: the end-to-end tests sign in through the API first (the browser as a new student or the manager). Using the UI by hand waits for B3.

## Sign-in pages (step B3, 24 Nov 2026, chosen by M1)

- **Three sign-in pages:** `/sign-in` for students (with a link to `/register`), `/staff/sign-in` shared by the canteen manager and counter staff, `/admin/sign-in` for the administrator, where B4 adds the extra sign-in data. The manager and counter staff share one because they are the same kind of user (canteen staff with seeded accounts, the same password-only sign-in); the administrator gets its own because its sign-in will ask for more. This settles the Decision's "whether manager and counter staff share a sign-in page".
- **All three call the one sign-in route.** The answer's role says which page the account belongs to; an account signed in on another kind's page is signed out again at once (the cookie is already set) and shown a link to its own page, so a page never lets in a role it is not for.
- **The UI's areas are guarded by role** (`frontend/src/app/core/auth/access.ts`): nobody signed in goes to the area's sign-in page with the page asked for in `?next=` (honoured only inside the account's own area, never another site); another role goes to its own area. Who is signed in comes from `GET /api/v1/auth/me`, asked once and kept in memory; the cookie stays HTTP-only. The guards only steer: the API still enforces R16.
- **A 401 on any other route** ends the session in the UI and opens the area's sign-in page with *Your sign-in has ended*, returning to the same page afterwards.
- **Registering** still does not sign in on the API; the register page signs in right after with the same details, so a new student lands on the menu.
- **The temporary area switch is gone**; Me and the staff rail show the account and *Sign out*, which also empties the cart. The end-to-end tests sign in through these pages.

## Administrator (step B4a, 24 Nov 2026, chosen by M1)

- **The extra sign-in data is a TOTP code** (R17): the 6 digits of an authenticator app, RFC 6238 with its defaults (HMAC-SHA1, 30-second steps), one step of drift accepted either way. It is a real second factor, something the administrator *has*, where a separate admin code would only be a second password. Rejected: a separate admin code (little gained over a longer password), WebAuthn (a browser and device ceremony far beyond a team project's means).
- **Hand-written, no package:** `Api/Common/Auth/TotpCodes.cs` (about 60 lines), reading the time from `TimeProvider`, so the tests move the clock instead of waiting; it is checked against RFC 6238's own test vectors. HMAC-SHA1 is what the RFC and every authenticator app use; SHA-1's collision weakness does not affect HMAC (CA5350 suppressed with that reason).
- **The secret** is a base32 string of at least 160 bits, stored on the account (`Accounts.TotpSecret`, only for administrators; the domain refuses one on any other role). It must be readable to compute a code, so unlike the password it is not hashed: whoever reads the database could make codes, which is why the second factor guards the sign-in route, not the data. Administrators are seeded only, with the secret in `Accounts:Seed` (`appsettings.Development.json`, SYNTHETIC and public, like the passwords); an administrator without a valid secret stops the API at startup. There is no enrolment screen: the development secret is typed into an authenticator app by hand (or computed by the tests, Newman and the end-to-end support).
- **The answers:** a wrong password is still `Account.InvalidCredentials`; the right password with a missing or wrong code is **`Account.CodeRequired`** (401), so the administrator's page can ask for the code and the staff page can point an administrator to its own page. A code sent by another role is ignored. An administrator row without a secret (older than this step) never matches a code.
- **Not done, on purpose:** replay protection (a used code refused for the rest of its 30 seconds). It needs the last used step stored and written on every sign-in, and Newman signs the administrator in several times within seconds; the code still expires within a minute.
- **The administrator manages the canteen staff only** (R18): `GET /api/v1/accounts/staff`, `POST /api/v1/accounts/staff` (email, name, first password, role) and `PUT /api/v1/accounts/staff/{id}` (`role` between `Manager` and `CounterStaff`, `isActive`; an omitted field keeps its value). Students and administrators are out of reach: their ids are `Account.NotFound` on these routes, so an administrator cannot lock itself out or make another administrator. Policy `Administrator`.
- **Deactivating ends the session** (R18): a deactivated account cannot sign in (`Account.InvalidCredentials`, the same answer as a wrong password), and the cookie handler checks every request's cookie against the stored account (`SessionCheck`, on `OnValidatePrincipal`): an account deleted, deactivated or moved to another role since it signed in is signed out at once and the request goes on as nobody's, so a protected route answers 401 `Auth.SignInRequired`. The cost is one read by primary key per signed-in request, accepted for a canteen's traffic.
- **Schema:** `Accounts.IsActive` (`INTEGER NOT NULL DEFAULT 1`, so existing accounts stay active) and `Accounts.TotpSecret` (`TEXT NULL`), migration `AdminAccounts` created by M1. `IsActive`'s sentinel is `true`, so EF Core always writes a `false` instead of leaving it to the database default.
- **The sign-in pages (taken into B4a so CI's end-to-end job stays green, as B2 did):** `/admin/sign-in` asks for the 6-digit code and sends it as `code`; an administrator on the student or staff page gets `Account.CodeRequired` from the API (the password was right) and is pointed to `/admin/sign-in`, as an account of another kind is. The end-to-end tests compute the code from the development secret.
- **A deleted account's session** ends the same way: `GET /api/v1/auth/me` answers 401 `Auth.SignInRequired`, no longer 404 `Account.NotFound`.
- **The staff accounts page (step B4b):** `/admin` lists, adds, re-roles, deactivates and reactivates the staff accounts. No confirmation before a deactivation: it is undone with *Reactivate* in the same row, and the banner says the person was signed out.
