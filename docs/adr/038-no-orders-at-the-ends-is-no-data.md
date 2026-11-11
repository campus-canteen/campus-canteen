# ADR-038: A working day without orders at the ends of the history is no data

- **Status:** Accepted
- **Date:** 2026-11-10 (Sprint 4)
- **README:** §15 D38 · §10.3

## Context

The history may reach today once today's cutoff has passed. A smoke test after 10:00, on a day with no menu, put today into the history as 0 portions, and the baseline then forecast **0 portions** for the same weekday next week. Before the first menu ever published, every working day would count as 0 the same way.

## Decision

Working days without any counted portions at **either end** of the history are dropped: no menu yet, or none today, is no data, not zero demand. The forecast counts its steps from the series' own last day, so the target dates stay right. A working day without orders **inside** the range still counts as 0 (rare: a weekday with no menu that is not in `Canteen:Holidays`).

## Consequences

- The forecast is not pulled to zero by a day that simply has no menu yet.
- A day with no service inside the range should be added to `Canteen:Holidays`, or it lowers that weekday's forecast.
