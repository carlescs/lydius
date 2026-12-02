# Secrets fixtures

`app/` is a small repository template. Values such as `{{github-token}}` are placeholders that the
tests replace with fake secrets generated at run time (`tests/Shared/FakeSecrets.cs`), so nothing
secret-shaped is committed. `dot-gitignore` becomes `.gitignore` in the copy (a real `.gitignore`
here would hide `local.secrets` from this repository).

Expected findings: `config/appsettings.json` (generic password, AWS key ID and secret),
`deploy/deploy-key.pem` (private key) and `src/PaymentClient.cs` (Stripe key). Not reported:
`local.secrets` (git-ignored), `samples/**` (allow-listed), the Slack token (inline `lydius:allow`)
and the documentation examples in `docs/setup.md`.
