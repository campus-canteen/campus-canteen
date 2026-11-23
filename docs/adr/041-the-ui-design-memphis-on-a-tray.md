# ADR-041: The UI's design: Corporate Memphis served on a canteen tray

- **Status:** Superseded by [ADR-043](043-the-ui-design-the-serving-line.md) (Sprint 5)
- **Date:** 2026-11-11 (Sprint 4)
- **README:** §15 D41 · §8.5 · `tailwind.config.js`

## Context

The first critique with Anthropic's `frontend-design` skill (#64) found the UI working but generic, close to the skill's list of generated-design defaults: an orange accent near the flagged terracotta, identical rounded cards with one soft shadow and gradient washes, 15 all-caps tracked eyebrows, `·` meta strings, `→` on buttons, emoji standing in for pictures, and `Inter` declared but never loaded, so the system font rendered everything. It also found usability problems: one date input for publishing and the report, the forecast far from the portions it informs, ragged card heights, the same emoji for every main dish, mixed date formats, no visible keyboard focus in most components.

M1 asked for a distinguished, modern look, not a generic one, inspired by the "corporate art style" (Corporate Memphis).

## Decision

Following the skill's two passes (a design plan reviewed against the brief and the generic defaults, then the build):

- **Look:** Corporate Memphis served on a canteen tray, used with restraint: flat colour fields, crisp 2 px ink outlines instead of soft shadows, radii by role (chips round, cards 16 px, the ticket 24 px), sentence case everywhere.
- **Colours,** named for the canteen: `tile` `#F3F5FA` (page), `ink` `#1E1B4B` (text, outlines), `tray` `#3B4CCA` (actions, the ticket), `mint` `#6FD3B0` (open, available), `mustard` `#FFC94A` (chosen, focus), `tomato` `#F25C54` (states only). A first idea, cream and coral, was dropped as the skill's tell #1.
- **Type:** Bricolage Grotesque for headings and big numbers, Instrument Sans for the rest, bundled from `@fontsource-variable` (OFL), so no request leaves the app.
- **The one bold element:** the cart as a cobalt meal ticket with a perforated edge and the pickup time set large, reused for the confirmation and My orders. One flat illustration beside the day picker, nowhere else; a flat picture per dish.
- **Quality floor:** a visible keyboard focus everywhere, readable disabled buttons, reduced motion respected, decorative art hidden from screen readers.

## Consequences

- The UI has a look of its own, documented as tokens (`tailwind.config.js`, README §8.5) that later work keeps to (`angular-frontend` skill).
- Two small font packages join the dependencies; `npm audit` stays at 0.
- The design is still desktop only (D30); a mobile layout is later work and must keep these tokens.
- The usability fixes changed some wording the tests used (`·` strings, the report's own date input, sentence-case "workspace"); specs and end-to-end tests were updated with them.
