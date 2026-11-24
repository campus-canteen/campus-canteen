# Surface brief: the CampusCanteen web app (all roles)

Scope: every screen of `frontend/` (student, canteen manager, counter staff, administrator, and the sign-in and register pages). Mode: **Operate** (people come to get a job done). Product truth is in `PRODUCT.md`; the decision is D43 (README §15, `docs/adr/043-the-ui-design-the-serving-line.md`).

Audience and job: students order lunch on phones from 360 px before 10:00 and collect it in a pickup window; the manager plans menus at a desk; counter staff serve on a tablet; the administrator manages accounts. Constraints: every rule lives in the API; light and dark themes; WCAG 2.2 AA; data shown is SYNTHETIC and says so.

Decided in B3: three sign-in pages, students, staff (manager and counter staff together), administrator. Decided in B4a: the administrator also gives a 6-digit authenticator code (TOTP, R17); B4b: one administrator page, the staff accounts (R18).

## Direction contract

THESIS: The app is the canteen's serving line. Every dish is a pan on the counter and its fill level is the portions left, so the hard rule (stock never below zero, R4) is something a student sees, not reads. It refuses the food-delivery default: white photo cards, star ratings, one orange accent.

OWN-WORLD: Brushed stainless steel and lamp-warm food. Light: cool steel ground, graphite text, hairline steel rims. Dark: steel-black under warm counter light. Food colours by category (paprika, saffron, herb, beet) are the only saturated colour and always mean food; state colours (sold out, closed, error) stay separate from them. Pans are rectangular with tight radii, gastronorm proportions. Numbers in a sturdy tabular face.

STORY: The student sees at once that this is the canteen today: what is cooked, how much is left, which pickup windows are free and how long until 10:00. They choose dishes and a window and get a ticket to show at the counter. Staff read the same line from the kitchen side: portions, windows, orders.

FIRST VIEWPORT: Student, phone: a header with the day and the cutoff countdown; the serving line, one pan per dish grouped by category, each with its name, price, fill bar and "N left"; the pickup windows as a strict column of time slots with capacity marks; the primary action (the ticket) in the bottom bar, in thumb reach. Desktop: the line across, the ticket in a side panel.

FORM: Serving line (rank 1 of 7: serving line, enamelware, orar, letterboard menu, thermal receipt, tiled walls, market crates). Raised by the orar (timetable) candidate's discipline: pickup windows set in a strict column rhythm. seed: none (unavailable)

FINISH: unreviewed and undocumented is unfinished; this build ends with the finish review, the verdict, DESIGN.md, and every shipping raster carrying its provenance
