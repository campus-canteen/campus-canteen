# ADR-015: A dish on a menu cannot be deleted

- **Status:** Accepted
- **Date:** 2026-10-20 (Sprint 1)
- **README:** §15 D15 · R13

## Context

Daily menus and orders refer to dishes by id. Deleting a dish that a menu uses would leave menus, orders and the daily report pointing at nothing.

## Decision

`DeleteMenuItem` refuses a dish that appears on any daily menu with `409 MenuItem.InUse` (R13). Such a dish is deactivated instead, with `UpdateMenuItem` and `isActive = false`, which keeps it off new menus (R9). The database backs it: `DailyMenuEntries.MenuItemId` is a foreign key with `Restrict`.

## Consequences

- History stays whole: past menus, orders and reports keep their dishes.
- A dish never used on a menu can still be deleted.
