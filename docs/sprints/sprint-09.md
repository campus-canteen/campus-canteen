*[CampusCanteen](../../README.md) · [README §12, Sprint plan](../readme/12-sprints.md) · Sprint 9*

# Sprint 9: Waste, favourites, a chosen forecast, lasting email, staff security, hosting and shared secrets

*Planned at the end of Sprint 8 by M1 with Claude (16 Dec 2026). The sprint lasts three weeks (Thu 17 Dec 2026 to Thu 7 Jan 2027, over the winter break), so it holds real work: M1 took all five of Claude's suggestions and added hosting the application, which reverses the decision of 2 Dec 2026 that a hosted deployment is out. The `v1.0.0` release and the rehearsed demo (§18) stay on hold until M1 brings them back.*

**Goal:** a student orders again in one tap and keeps favourite dishes; the manager sees what is wasted; the served forecast is the one that wins on the history; the sign-up code and the emails no longer depend on a token that expires every 7 days; staff actions are traceable and sessions can be ended; the app runs on a host, not only on a developer's machine; and every teammate runs it with the current secrets.

**Scope:**

1. **Order again and favourites** (student). A query over the student's past orders rebuilds a cart through the existing `SaveCart` (R28 and R29 still apply: a dish no longer on the day's menu is left out and said so); a dish can be starred, kept on the account. A new rule from R43, a route from 61, a use case from UC-43. The favourites need M1's migration.
2. **Waste and leftovers** (manager). After the pickup window: portions on the menu against portions collected, the no-shows and what they cost, per dish and per period, in the period report and its CSV and on *Today*. A read interface over the existing tables; no migration expected.
3. **A forecast chosen on evidence** (D73). `tools/CampusCanteen.Evaluate` compares SSA, the seasonal baseline and one more seasonal model per dish over the 26 weeks of SYNTHETIC history; the served model changes only if another wins on accuracy (amends D44 and D52, the decision recorded first). A backtest chart on *Forecast*.
4. **Email that does not expire** (D74). Decide first: publish the Google app (D56 changes), or an SMTP or transactional provider behind the existing email interface. Then build it, update README §17 and drop the weekly token renewal.
5. **Staff security.** A list of an account's open sessions with *Sign out everywhere* for every role, and an audit log of staff actions (menu and price changes, deactivations, top-ups and payouts, password resets) that the administrator reads and exports. Needs M1's migration.
6. **Hosting the application** (D75; amends the 2 Dec decision). Decide first: where (a free or student tier), one container or two, where the SQLite file lives. Then the build for the host, HTTPS and forwarded headers (D69 F1 is done), secrets outside the repository, the deploy in CI, a smoke test against the hosted URL, a backup of the database, README §17 and §18. Stripe stays in test mode (D67); email follows item 4.
7. **Shared development secrets** (D76; added 20 Dec by M1). The secrets real email and Stripe's test mode need (`Email:From`, `Email:Gmail:*`, `Stripe:SecretKey`) live in each machine's user secrets, so they drift and the weekly Gmail token reaches nobody else. They are committed encrypted instead (SOPS with age keys; only the values are encrypted), every teammate holds a key, and the API runs with them through `sops exec-env`, so a `git pull` brings the current values and no plain copy is kept. A renewal is a small PR. Each person's `Stripe:WebhookSecret` stays their own, from their `stripe listen`. Done before item 4, whose new credential then replaces the Gmail values; item 6's deploy decrypts the same file in CI.

**Order:** week 1: the three decisions (D73 to D75) and items 2 and 3, then item 7 (D76) before item 4; week 2: items 1 and 5, with M1's two migrations; week 3: item 6 deployed and checked, the sprint-end review and its `fix/` PR, the wrap-up. An item that is not merged by 7 Jan carries into Sprint 10; hosting is the largest unknown, so it is the first to carry if its decision slips past week 1.

**Who:** M1 with Claude take items 4, 6 and 7 and both migrations; for item 7 each teammate makes an age key and sends M1 its public half. Items 1, 2, 3 and 5 are for M2 to M5 to pick, one each where they can (MAJ-03 asks for spread); each is authored by whoever takes it, with a step plan in `docs/plans/teammates/` that M1 sends. Hosted CI is unavailable until next month (the free Actions minutes are used up): every PR is checked locally with CI's steps and merged with the admin bypass.

**Other README sections it changes, each in the item's PR:** §3 and §15 (hosting and email reverse earlier decisions), §4 (favourites), §5 (new rules from R43), §6 and §7 (new use cases and routes from UC-43 and 61, and their error codes), §8.2 and §8.5 (new code and pages), §10 (the forecast's served model), §11 (test counts), §17 (email, hosting and the shared secrets), §18 (the release's hosted URL).

**Deliverables**

- [x] Order again and favourites (item 1): the rule, the routes, the migration (made by M5 with M1's agreement), tests and Postman requests; the button on *My orders* and the star on the menu, with specs and an end-to-end flow (#212 and #216, merged 20 Dec)
- [x] Waste and leftovers (item 2): the read interface, the report's and *Today*'s columns, the CSV, with tests and specs (#208, merged 20 Dec)
- [x] A forecast chosen on evidence (item 3, D73): the comparison in Evaluate, the served model decided (the baseline stays), the backtest chart, §10 updated (#214 and #221, merged 21 Dec)
- [ ] Email that does not expire (item 4, D74): the decision, the implementation, §17 updated, the weekly renewal gone
- [x] Staff security (item 5): sessions and *Sign out everywhere*, the audit log and its page, the migrations (made by M5 with M1's agreement), tests and specs (#218 and #219, merged 20 Dec)
- [ ] Hosting (item 6, D75): the decision, the deploy, the smoke test, the backup, §17 and §18
- [ ] Shared development secrets (item 7, D76): the decision, the encrypted file with every teammate's key, the script that runs the API with it, §17 updated
- [ ] Sprint-end `code-review` entry in `REVIEW.md` and the `fix/` PR for its findings (last)
