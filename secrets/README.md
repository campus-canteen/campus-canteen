# Shared development secrets (D76)

`dev.enc.env` holds the secrets that real email and Stripe's test mode need on a developer's machine. Only the values are encrypted (SOPS with age keys); the names are readable. The repository is public, so **nothing goes in this folder unencrypted**: `.gitignore` lets in only this file and `*.enc.env`, and CI fails on a value that is not encrypted.

| Name | What it is |
| --- | --- |
| `Email__From` | the team account's address |
| `Email__Gmail__ClientId`, `Email__Gmail__ClientSecret` | the Google OAuth client (D56) |
| `Email__Gmail__RefreshToken` | the token that lasts 7 days (D56) |
| `Stripe__SecretKey` | the team's test-mode key, `sk_test_…` (D67) |

`Stripe:WebhookSecret` is not here: each person's `stripe listen` prints their own, and it stays in their user secrets.

- **Run the API with them** (Git Bash): `tools/with-secrets.sh dotnet run --project src/CampusCanteen.Api --launch-profile http-live-mail`
- **Change a value:** the two commands in README §17, *Shared secrets*, then a PR. No decrypted copy is written.
- **Who can read it:** the public keys in `.sops.yaml`.

Setting up a key: README §17 (`docs/readme/17-getting-started.md`).
