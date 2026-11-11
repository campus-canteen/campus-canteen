# ADR-024: PlaceOrder's 201 has no Location header

- **Status:** Accepted
- **Date:** 2026-11-04 (Sprint 3)
- **README:** §15 D24 · UC-04 · §7

## Context

A `201 Created` usually carries a `Location` pointing at the new resource. The brief has no slice that reads one order back, and a link to a route that does not exist is a dead link.

## Decision

`PlaceOrder` returns `201` with the order in the body and **no** `Location` header (`TypedResults.Created((string?)null, order)`). A student's orders are read with `GetMyOrders`.

## Consequences

- No invented "get order by id" endpoint just to fill a header.
- Creates that do have a `GetById` (menu items, daily menus) keep returning `CreatedAtRoute` with a working `Location`.
