# ADR-003: Pickup hours 12:00–15:00, 20 orders per window

- **Status:** Accepted (amended 2026-11-11, Sprint 4: the API reads and serves the settings)
- **Date:** 2026-10-15 (Sprint 0)
- **README:** §15 D3 · R3 · §7 (`GetCanteenSettings`) · §8.5

## Context

The brief sets 15-minute pickup windows with at most N orders each, without saying when lunch is served or what N is. README §5 says such thresholds live in `appsettings.json`, never as magic numbers in code.

Until 11 Nov 2026 they were magic numbers anyway: the `Canteen:Pickup*` and `MaxOrdersPerWindow` keys sat in `appsettings.json`, read by no code, while the publisher page hardcoded 12 windows from 12:00 and a capacity of 20. Changing the config changed nothing, and the UI decided the canteen's hours, against [ADR-031](031-the-ui-takes-the-clock-from-the-api.md).

## Decision

Lunch is collected from **12:00 to 15:00** in windows of **15 minutes**, **20 orders** each by default, set in `Canteen:PickupStartLocal`, `PickupEndLocal`, `PickupWindowMinutes` and `MaxOrdersPerWindow`.

- The API binds them in `CanteenOptions` and validates them at startup: the end comes after the start by a whole number of windows, the window is 1..180 minutes, N is 1..1000. A bad value stops the API before it serves.
- `GET /api/v1/canteen/settings` returns them, and the publisher page builds a new menu's default slots and capacity from that response.
- A daily menu still carries its own slots and capacities, sent when it is published (R9); the API enforces those (R3), so a menu with other windows stays valid.

## Consequences

- One place sets the canteen's pickup hours; the UI follows a config change without a rebuild, like the cutoff.
- The publisher page cannot publish before the settings load, so a menu is never published without slots.
- The API does not reject menus whose slots differ from the defaults: that would be a new rule, with codes and tests, that nothing in the brief asks for.
- The Seed tool keeps its own 12 windows from 12:00: they are part of its SYNTHETIC model (a lunch peak in windows 2 to 5), and seeded menus carry their slots like any other.
