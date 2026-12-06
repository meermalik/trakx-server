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
- Legacy Mobile API auth routes are served by Identity (`Compatibility/LegacyAuthMiddleware.cs`), translating onto the OpenIddict endpoints: `POST /mobile/auth/login` (JSON `username`, `password`, `rememberMe`), `POST /mobile/auth/refresh` (refresh cookie, rotates the token), `POST /mobile/auth/logout` (revokes the refresh token, clears cookies). Responses use the `ApiResponse` envelope with `AuthResponse` data. In production route `/mobile/auth/*` to Identity at the reverse proxy.
- **Assumptions, unconfirmed against the live system:** cookie names (`access_token`, `refresh_token`; configurable under `Identity:LegacyAuth`), cookie flags (HttpOnly, SameSite=Lax, refresh cookie path `/mobile/auth`), `expiresIn` as ISO duration, `refreshTokenExpiresIn` as whole days, 401 for failures, and `rememberMe` currently has no effect.
- Not done yet: roles/claims parity and user migration.

Design and compatibility constraints: [docs/architecture.md](../../docs/architecture.md).
