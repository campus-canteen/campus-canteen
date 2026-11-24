# ADR-042: Accounts and roles: everyone signs in

- **Status:** Accepted (the scope; the mechanism decided in step B1, the roles on every route in step B2 and the sign-in pages in step B3, all 24 Nov 2026, below; the administrator's extra sign-in data is still open, step B4)
- **Date:** 2026-11-23 (Sprint 5)
- **README:** §15 D42 · §3 · §5 R16 · §7 · §8.5 · §12 Sprint 5
- **Supersedes:** [ADR-010](010-student-identity-without-authentication.md)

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
