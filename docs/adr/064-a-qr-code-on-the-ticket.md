# ADR-064: A QR code on the ticket, scanned at the counter

- **Status:** Accepted
- **Date:** 2026-12-07 (Sprint 7, item 12)
- **README:** §15 D64 · §12 Sprint 7 (item 12) · later §6, §8.5, §11 and `DESIGN.md` in the item's PR

## Context

At the counter, staff find a student's order on today's list by typing part of the student's name in a search box, then press *Picked up*. At lunch the queue moves faster if the student's phone shows a code the counter reads. M1 took Claude's suggestion on 7 Dec 2026, with Claude's recommendation.

## Decision

Chosen by M1 on 7 Dec 2026 (all as recommended):

- **The student's ticket shows a QR code holding the order's id only**, prefixed so the counter knows it is ours (`campuscanteen:order:<id>`). The id is not a secret: only signed-in counter staff can act on an order, and only on its own day (R16, R7). Drawn as SVG in the browser by the `qrcode` package; nothing is added to the API.
- **The counter's *Scan* button opens the camera** (`getUserMedia`, the back camera on a phone) **and decodes with the `jsQR` package.** The browser's own `BarcodeDetector` is not used: Chrome and Edge on Windows do not have it. A camera needs a secure origin; `localhost` is one, which is how the app runs (a hosted deployment is out).
- **A scan selects the order, it never marks it:** the scanner closes, the order's row is shown and highlighted, and the focus goes to its *Picked up*; staff still press it. A wrong scan therefore changes nothing. An id that is not on today's list (another day, cancelled, not ours) says so in a sentence and marks nothing.
- **Typing stays:** the search box is unchanged, and it is the way when there is no camera, the camera is refused, or a phone's screen is cracked.
- The scanner is a dialog (`cc-dialog`, D58's PW3) with the video, a *Close* button and a line saying what to do; reduced motion changes nothing in it.

## Consequences

- No API change, no migration: the counter's day list (route 27) already holds every order's id.
- Two npm packages, both permissively licensed (`qrcode` MIT, `jsQR` Apache 2.0), loaded only by the pages that use them (the ticket, the counter's scanner), so the first page does not grow.
- jsdom has no camera: the specs fake the video and the decoder behind a token; the end-to-end test feeds a QR image through Chromium's fake camera (`--use-file-for-fake-video-capture`), if it works with Edge's channel, else the scan is covered by specs and the ticket's code by an e2e that reads it back.
- Not done: a scan that marks the order at once, a code signed by the API, scanning on the student's side.
