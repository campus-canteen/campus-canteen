# ADR-003: Pickup hours 12:00–15:00, 20 orders per window

- **Status:** Accepted
- **Date:** 2026-10-15 (Sprint 0)
- **README:** §15 D3 · R3 · §8.5

## Context

The brief sets 15-minute pickup windows with at most N orders each, without saying when lunch is served or what N is.

## Decision

Lunch is collected from **12:00 to 15:00** in 12 windows of 15 minutes, **20 orders** each by default. A daily menu carries its own slots and their capacity, sent when it is published (R9); the publisher page of the UI builds these 12 windows with one capacity, 20 unless the publisher changes it.

## Consequences

- The API enforces whatever slots a menu was published with (R3). The hours and the default capacity are the publisher's defaults, not API rules, so a menu with other windows stays valid.
- `Canteen:PickupStartLocal`, `PickupEndLocal`, `PickupWindowMinutes` and `MaxOrdersPerWindow` in `appsettings.json` document these values, but no code reads them yet (README §17); the UI's windows are a constant in `publisher-page.component.ts`.
