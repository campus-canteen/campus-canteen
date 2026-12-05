# ADR-057: The UI in Romanian, English and French

- **Status:** Accepted
- **Date:** 2026-12-03 (Sprint 7, item 1)
- **README:** §15 D57 · §3 · §12 Sprint 7 (item 1) · later §8.5 and §11 in the item's PRs
- **Amended by:** [ADR-060](060-the-cart-in-the-database.md) (the cart for a new order is kept in the database, per student and menu day, instead of `sessionStorage`; a change of a placed order in progress stays in `sessionStorage`)

## Context

Every word the web UI shows is English, written straight into the templates and the TypeScript (`api-error.ts`'s messages among them). `index.html` says `lang="en"` and dates are formatted with `en-GB` in `core/time/canteen-time.ts`. The canteen serves a Romanian faculty with Erasmus students. M1 asked on 2 Dec 2026 for the application in more than one language, and chose the languages, the scope and the switching mechanism that day.

Two ways to translate an Angular application were weighed:

- **Angular's own i18n (`@angular/localize`)**, first-party: texts are marked in the templates (`i18n`) and in code (`` $localize`…` ``), extracted with `ng extract-i18n`, and translated in one file per language. By default Angular builds one copy of the app per language, each served from its own folder (`/ro/`, `/en/`, `/fr/`); the translations can also be loaded **at run time**, before the app starts, into one build.
- **A translation store of our own** (signals and a dictionary, no dependency), which switches without reloading.

M1 chose Angular's own i18n, accepting that changing the language reloads the app, on condition that the cart survives the reload.

## Decision

Chosen by M1 on 2 Dec 2026 (the languages, what is translated, the switch with a reload and the cart kept, the language on a first visit, the emails' language), with the run-time loading, the storage and the checks recommended by Claude:

- **Three languages: Romanian (`ro`), English (`en`) and French (`fr`).** English stays the source language: the templates keep their English text, marked for translation, and `frontend/src/locale/messages.ro.json` and `messages.fr.json` (Angular's JSON format) hold the translations. Claude writes them; **the French is checked by a reader of French before the `v1.0.0` release**, and README §12 records whether that happened.
- **Everything the UI itself says is translated:** every page, button, label, hint, empty state, message and error message (each code's message in `api-error.ts`, and a message of our own, with the API's numbers, wherever the UI showed the API's English words: `Forecast.NotEnoughHistory`, `Report.PeriodTooLong`), the allergen names, the CSV exports' column headers, and the page titles. Dates, times, numbers and RON amounts take the language's format from Angular's locale data (`ro`, `en-GB`, `fr`). **Not translated:** what people typed (dish names, descriptions, account names, and a dish category, except that the four the canteen starts with, exactly *Soup*, *Main*, *Side* or *Dessert*, are shown in the language while the data, the API and the exports keep the typed word; amended 5 Dec 2026, M1), the CSV file names, and the API's own `detail` texts, which stay English for API clients (Postman, logs).
- **One build, translations loaded at start.** `main.ts` picks the language, loads its file with `loadTranslations` before `bootstrapApplication`, registers its locale data and provides `LOCALE_ID`, and sets `<html lang>`. English needs no file. One build, one dev server and one set of end-to-end tests stay as today; Angular's build-per-language would need a server that picks a folder per language and a run of the tests per build.
- **Which language:** the one the person chose, kept in `localStorage`; on a first visit, the first of the browser's languages (`navigator.languages`) that is Romanian, English or French, else **English**.
- **The switch:** a language control (*Română*, *English*, *Français*, each named in its own language) on the sign-in and register pages, in the student's *Me* and in the staff rail. Choosing a language stores it and **reloads** the page. *Amended 5 Dec 2026 (M1, step L2):* each name follows its flag (Romania, the United Kingdom for British English, France), drawn as an SVG file and hidden from screen readers; the name stays the button's label. Not emoji: Windows shows a flag emoji as two letters.
- **The cart survives the reload:** `CartStore` keeps its state in `sessionStorage` (this tab only, gone when the tab closes) and reads it back at start; signing out still empties it. A change of order in progress (R20) is kept the same way. *(Amended by D60, 5 Dec 2026: the cart for a new order is kept in the database instead; the change in progress stays here.)*
- **Emails in the page's language:** a request that sends an email (the sign-up code, D53; the password-reset code, D58) carries `language` (`ro`, `en` or `fr`; anything else or none is English), and the API writes the message, its subject and its HTML part in that language. These three message texts are the only translated text in the API.
- **Checks:** CI fails when a text marked for translation has no Romanian or French translation (`ng extract-i18n`, then a comparison of the message ids with both files), so a new text cannot ship untranslated. The specs and the end-to-end tests run in English; one end-to-end test switches the language and checks the page and the kept cart.

## Consequences

- Every component's template and every user-facing string in code change once, mechanically: marking texts does not change what an English user sees.
- `@angular/localize` becomes a dependency (first-party, the same version as Angular). The bundle grows by the Romanian and French locale data; each translation file loads only for its language.
- A language switch reloads the app: a half-typed form is lost (the cart is not). The canteen clock and the session come from the API again on the reload, as on any page load.
- `canteen-time.ts` stops formatting with a fixed `en-GB` and uses the app's `LOCALE_ID`.
- `SendRegistrationCode` takes an optional `language` (no breaking change: none is English); its Postman requests and tests gain the field.
- `DESIGN.md`'s words (labels, empty states) stay the English source; the translations follow them.
- Not done: right-to-left languages, per-account language (the choice is per browser), translated dish names.
