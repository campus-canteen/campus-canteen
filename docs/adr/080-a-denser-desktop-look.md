# ADR-080: A denser look on a desktop

- **Status:** Accepted
- **Date:** 2026-12-29 (Sprint 9, item 9)
- **README:** §15 D80 · §8.5 · §12 Sprint 9 item 9 · [`DESIGN.md`](../../DESIGN.md)
- **Amends:** [D43](043-the-ui-design-the-serving-line.md) (sizes, radii, the staff rail), [D51](051-tables-charts-and-motion.md) (the KPI tiles and their pulse)

## Context

M1, after using the app on a desktop: too many elements look like a mobile UI, big and rounded, without fine detail. Shots of every main page at 1440 px showed why, and the corners (4 and 8 px) were the smaller part of it: one set of sizes, made for a finger, was used at every width. Controls were 44 px high, titles 48 px, text in fields 16 px, every secondary control had a dark outline, each number and each section stood in a box of its own, and the foot of the staff rail took half its height.

## Decision

The serving line (D43) stays: its colours, faces, pans and ticket. What changes:

1. **Two densities, one switch.** The sizes are CSS variables (`--tap`, `--tap-sm`, `--text-page`, `--text-section`, `--text-figure`, `--text-control`). The default is the finger's (44 px controls, 16 px text in fields); from 1024 px **with a mouse** (`pointer: fine`) controls are 36 px, a table row's actions 28 px, text in fields 14 px. A tablet or a touch laptop keeps the finger's sizes at any width.
2. **Smaller titles and figures at every width:** a page's title 28 px on a desktop (30 px on a phone) instead of 48 (36), a section's 18 (20), a KPI's number 28 (32) instead of 36.
3. **Tighter corners:** 3 px for controls, pans and frames, 4 px for panels and the ticket.
4. **Lighter lines:** buttons and chips take the control rim at 60 %, table rows the hairline at 60 %. A field keeps the full control rim (3:1, WCAG 1.4.11), since nothing else shows where it is; a button's words do.
5. **What belongs together shares one frame:** KPI tiles are one strip, pickup windows and the ways to pay are lists with hairlines, the theme, language and *Show as* are one joined switch (the chosen part raised on a sunken track), and Me and the staff profile are a few panels of rows, the heading at the left and the control at the right from 768 px.
6. **The staff rail is quieter:** the current page is a sunken row with a 2 px edge in `action`, not a filled block, and the language leaves the rail for *Profile*, which already had it.

## Consequences

- WCAG 2.2 AA still holds: 2.5.8 asks for 24 px, and the smallest control is 28 px with a mouse. The project's own 44 px rule now speaks of touch.
- The `action` fill is left for the primary action and a chosen chip or pickup window.
- A staff member changes the language in *Profile*, one step more than before. The sign-in pages and Me keep the switch.
- A page never sets a control's height itself: it uses `min-h-tap`, `h-tap`, `w-tap`, or the button's `size`.
- Rejected: smaller sizes on phones too (a finger needs 44 px); a density setting for the user (nobody asked for it, and the pointer already tells); a component library (a new look and a rewrite for what a few variables do).
