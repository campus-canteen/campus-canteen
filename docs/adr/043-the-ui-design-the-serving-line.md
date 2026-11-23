# ADR-043: The UI's design: the serving line

- **Status:** Accepted (the direction; the tokens are recorded in `DESIGN.md` and README §8.5 when built)
- **Date:** 2026-11-23 (Sprint 5)
- **README:** §15 D43 · §8.5 · §12 Sprint 5
- **Supersedes:** [ADR-041](041-the-ui-design-memphis-on-a-tray.md); replaces the "desktop browsers only" part of [ADR-030](030-the-frontend-is-in-scope.md)

## Context

D41 (*Corporate Memphis served on a canteen tray*) gave the UI a look of its own in Sprint 4. For Sprint 5 the UI must work on phones, gain sign-in pages and grow into student, manager, counter and admin areas (D42). M1 found D41 too playful for the staff's working screens, dated, and, at a glance, not recognisably a canteen application. Nothing of it was kept as binding.

The direction was chosen with the `impeccable` skill (guidance only, PROMPTS.md 36), after research on campus pre-order apps, restaurant back offices, kitchen and counter screens, and sign-in UX. Seven candidates came from the world the students and staff know (the stainless serving line, enamelware, the lecture timetable, the "meniul zilei" letterboard, thermal receipts, tiled walls, market crates); three were put to M1 with the category standard as the alternative.

## Decision

- **Direction:** *the serving line*. Every dish is a pan on the canteen's counter whose fill level shows the portions left (R4 made visible); dishes are grouped by category as on the counter; the pickup windows are set in a strict timetable column with their capacity.
- **Palette:** brushed steel and lamp-warm food. Steel neutrals for the shell; the food colours by category (paprika, saffron, herb, beet) are the only saturated colour and always mean food; state colours (sold out, closed, error) are separate from them.
- **Themes:** light and dark, following the device setting, with a switch in the profile.
- **Phones first for students:** from 360 px, a bottom bar for the student's main areas, the order (ticket) within thumb reach; the manager's screens are desktop first and usable on a tablet; the counter screen is tablet first.
- **Layout and controls stay standard** (the direction gives type, palette, density and the one signature move, the fill level); motion through the router's View Transitions, respecting reduced motion.
- **Quality floor:** WCAG 2.2 AA, visible focus, 44 px touch targets on phones, no state shown by colour alone.

## Consequences

- The D41 tokens, fonts and illustrations are replaced; the `angular-frontend` and `frontend-testing` skills are updated with the new rules in the build PR.
- `DESIGN.md` is written from the built design, and README §8.5 describes it.
- Specs and end-to-end tests change with the pages, and the end-to-end flows also run on a phone viewport.
