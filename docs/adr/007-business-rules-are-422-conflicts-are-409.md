# ADR-007: "Orders closed" is 422, conflicts are 409

- **Status:** Accepted
- **Date:** 2026-10-15 (Sprint 0)
- **README:** §15 D7 · §7 (error → HTTP)

## Context

An order placed after 10:00 is refused. It could be reported as `409 Conflict` or `422 Unprocessable Content`, and the choice sets the pattern for every other refusal.

## Decision

A broken **business rule** is `422` (`ErrorType.BusinessRule`): orders closed, cancel window closed, too early for a no-show, a dish not on the menu. `409` is kept for **conflicts with the current state**: concurrency, sold out, slot full, an invalid state transition, a duplicate. Validation is `400` and a missing resource `404`.

## Consequences

- One mapping, `ErrorHttpMapping`, from `ErrorType` to the status; README §7 lists every error code under its status.
- A client can tell "choose something else or try again" (409) from "this request cannot succeed" (422).
