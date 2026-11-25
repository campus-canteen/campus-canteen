# ADR-049: Dish descriptions and allergens in scope

- **Status:** Accepted
- **Date:** 2026-11-25 (Sprint 6 planning)
- **README:** §15 D49 · §3 · §12 Sprint 6 (item 5)

## Context

Since Sprint 0, README §3 listed "allergens and nutrition data" as out of scope, to protect the deadline. Sprint 5 finished every slice of the brief and put each one in the UI, and M1 chose Sprint 6 to improve the application and add features. A student choosing a dish today sees its name, category and price only: nothing says what is in it, and a student with an allergy has to ask at the counter. The brief does not mention allergens either way, so the line in §3 is our plan and a decision can change it.

Allergen information is a safety matter: a missing or wrong allergen can harm someone. In the EU, food served to the public must name the 14 allergens of Regulation (EU) No 1169/2011, Annex II; a canteen in Romania follows that list.

## Decision

Chosen by M1 on 25 Nov 2026: dish descriptions and allergens come into scope in Sprint 6 (item 5). Nutrition data stays out.

- A dish (`MenuItem`) gets an optional **description** (a short text in words: what the dish is, its main ingredients) and a set of **allergens** taken from a **fixed list of the EU's 14** (cereals containing gluten, crustaceans, eggs, fish, peanuts, soybeans, milk, nuts, celery, mustard, sesame, sulphites, lupin, molluscs). No free-text allergen, so every dish uses the same names.
- The manager sets both when adding or editing a dish; the domain validates them (the description's length, allergens only from the list) and the rules get the next R numbers in the step that adds them.
- Students see the description and the allergens on every dish, with "No allergens listed" when the manager set none, and a standing note that the canteen enters this information and that students with an allergy should check at the counter. The UI never says a dish is safe.
- The schema change is a migration M1 creates (the project rules).
- Seeded dishes stay **SYNTHETIC**, their allergens included.

## Consequences

- README §3 moves allergens into *In scope*; *Out of scope* keeps payments, notifications, nutrition data and more than one canteen. `PRODUCT.md` says the same.
- "No allergens listed" means the manager entered none, not that the dish has none; the wording on every screen keeps that difference.
- A filter by allergen for students is not part of this decision; it can come later on the same data.
