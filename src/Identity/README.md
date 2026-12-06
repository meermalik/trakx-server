# Identity

Independent authentication service. Must not reference any `TrakX.*` Platform project.

| Project | Layer | Responsibility |
|---|---|---|
| `TrakX.Identity.Domain` | Domain | Users, credentials, tokens, rules. No dependencies. |
| `TrakX.Identity.Application` | Application | Use cases (login, refresh, logout, password reset), abstractions. |
| `TrakX.Identity.Infrastructure` | Infrastructure | Persistence in the `identity` schema, password hashing, key management. |
| `TrakX.Identity.Api` | Host | HTTP endpoints, JWKS endpoint, cookies. |

Token issuing, JWKS and refresh use **OpenIddict** (decision recorded in the architecture doc). It lives only in Infrastructure/Api; Domain and Application must not reference it.

## Run locally (Docker)

```bash
cp .env.example .env            # then edit the password
docker compose up -d --build    # PostgreSQL (+PostGIS) and Identity on http://localhost:5155
curl -X POST localhost:5155/connect/token -d grant_type=password -d client_id=trakx-mobile \
  -d username=admin@trakx.local --data-urlencode 'password=<seed password>' -d scope=offline_access
```

- Endpoints: `POST /connect/token` (password and refresh_token grants), `GET /.well-known/openid-configuration`, `GET /.well-known/jwks`, `GET /health`.
- Public client `trakx-mobile` and the optional seed user (`IDENTITY_SEED_ADMIN_*`) are created at startup.
- Migrations apply automatically in Development only (`Identity:ApplyMigrationsOnStartup`). Elsewhere apply them as a deployment step.
- New migration: `dotnet ef migrations add <Name> --project src/Identity/TrakX.Identity.Infrastructure --startup-project src/Identity/TrakX.Identity.Api --output-dir Migrations`
- Development signing keys are ephemeral (tokens die on restart). Outside Development, `Identity:SigningCertificatePath` and `Identity:EncryptionCertificatePath` (PKCS#12, plus `...Password`) are required or startup fails.
- Token lifetimes are placeholders (`Identity:Tokens:AccessTokenMinutes` 15, `RefreshTokenDays` 30) until the current system's values are known.
- Tests (`dotnet test tests/TrakX.Identity.Tests`) start a throwaway PostgreSQL container, so Docker must be running.
- Standard OAuth 2.0 URLs only (the old `/mobile/auth/*` routes were removed by decision): login = `POST /connect/token` with `grant_type=password`; refresh = `POST /connect/token` with `grant_type=refresh_token` (rotates the token); logout = `POST /connect/revoke` with `token=<refresh token>&client_id=trakx-mobile` (RFC 7009). All are form-encoded. Tokens are returned in the JSON body, no cookies. Existing Flutter clients calling `/mobile/auth/*` must be changed (approved).
- Not done yet: roles/claims parity and user migration.

## Rate limiting and brute-force protection

- `POST /connect/token` and `/connect/revoke` are rate limited (sliding window) per client IP and, for password grants, per username. Excess requests get `429` with `Retry-After` and `{"error":"too_many_requests"}`.
- Settings (`Identity:RateLimit:*`, defaults are unmeasured placeholders): `IpPermitLimit` 20 / `IpWindowSeconds` 60, `UsernamePermitLimit` 10 / `UsernameWindowSeconds` 300.
- Account lockout: 5 failed passwords lock the account for 15 minutes. A locked account, a wrong password and an unknown user all return the same `invalid_grant` message, and unknown users incur a dummy password hash so response times match.
- Limits are in-memory per instance. Behind a reverse proxy set `Identity:UseForwardedHeaders=true` only for a trusted proxy, otherwise `X-Forwarded-For` can be spoofed to dodge the IP limit. Multi-instance deployments need a shared limiter (not built).

Design and compatibility constraints: [docs/architecture.md](../../docs/architecture.md).
