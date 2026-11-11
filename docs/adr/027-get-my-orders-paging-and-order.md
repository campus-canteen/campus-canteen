# ADR-027: How GetMyOrders pages and sorts

- **Status:** Accepted
- **Date:** 2026-11-05 (Sprint 3)
- **README:** §15 D27 · UC-08 · §7

## Context

`GetMyOrders` lists a student's orders. Without a fixed size and a stable order, pages can overlap or skip orders, and a student with many orders would get everything at once.

## Decision

- Pages of `Canteen:OrdersPageSize` orders (20), `page` from 1.
- Order: newest menu date first, then the most recently placed, then the id, so pages never overlap.
- `from` / `to` filter the menu date, inclusive. Every status is listed, cancelled orders included; dishes carry their current name, `null` if the dish is gone.
- No orders, or a page after the last, is `200` with an empty list; an empty student id, `from` after `to` or `page` below 1 is `400` (`Order.StudentRequired`, `Order.InvalidDateRange`, `Order.InvalidPage`).

## Consequences

- Filtering, ordering and paging run in SQL through `IStudentOrdersReader`, a read interface; the handler never sees `DbContext`.
- Tests that page use a smaller page size through the factory's app settings, instead of creating 21 orders.
