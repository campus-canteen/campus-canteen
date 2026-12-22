# ADR-076: Shared development secrets, encrypted in the repository

- **Status:** Accepted
- **Date:** 2026-12-22 (Sprint 9, item 7; the choices made by M1 on 2026-12-20)
- **README:** §15 D76 · §17 · §8.2 · §13 · §12 Sprint 9 item 7
- **Amends:** [D56](056-gmail-api-instead-of-smtp.md) and [D67](067-card-top-up-through-stripe-test-mode.md) (where the values are kept)

## Context

Real email (D56) and Stripe's test mode (D67) need five secrets: `Email:From`, `Email:Gmail:ClientId`, `ClientSecret` and `RefreshToken`, and `Stripe:SecretKey`. Each machine keeps its own copy in user secrets, so the copies drift. The Gmail token lasts 7 days, and a renewed one reaches nobody but the person who renewed it.

## Decision

1. The five values are committed in `secrets/dev.enc.env`, encrypted with **SOPS** and **age** keys. Only the values are encrypted, so a diff still shows which one changed.
2. **All five team members can decrypt**, each with their own age key. `.sops.yaml` lists the public halves; a private key never leaves its owner's machine.
3. The API runs with them through `tools/with-secrets.sh`, which calls `sops exec-env`: the values go into the process's environment, never into a file. Environment variables override user secrets in ASP.NET Core, so an old user secret cannot win.
4. Each person's `Stripe:WebhookSecret` stays in their user secrets, since their own `stripe listen` makes it.
5. CI fails when a value under `secrets/` is not encrypted. It names the file and line only, never the content, because its log is public.
6. The keys are classic X25519 ones (`age-keygen -pq=false`).

## Consequences

- A renewal is a small PR, and a `git pull` brings it to everyone.
- **The repository is public (D79), so anyone can download the encrypted file, and its old versions stay in the history.** A leaked private key opens every version that was encrypted for it. The answer to a leaked key, or to someone leaving the team, is to replace every value at its source (Google, Stripe); removing the key from `.sops.yaml` is not enough.
- Only development secrets go in this file: a test-mode Stripe key (the API refuses a live one, D67) and the credentials of an account made for the project.
- On Windows `sops` sees `secrets\dev.enc.env`, so the rule in `.sops.yaml` accepts both separators. With `/` alone no rule matches and `sops` refuses to encrypt.
- Item 6 (D75) can decrypt the same file in its deploy with one more key.
- Rejected: a shared password manager (values are still copied by hand onto each machine); a hosted service such as Doppler, Infisical or Azure Key Vault (one more account and service for five values); GitHub's own secrets (people cannot read them back, only workflows can); age's default post-quantum keys (about 1,950 characters each, unreadable in a file reviewed by people, for values that are replaced often).
