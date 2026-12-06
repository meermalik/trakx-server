# Identity

Independent authentication service. Must not reference any `TrakX.*` Platform project.

| Project | Layer | Responsibility |
|---|---|---|
| `TrakX.Identity.Domain` | Domain | Users, credentials, tokens, rules. No dependencies. |
| `TrakX.Identity.Application` | Application | Use cases (login, refresh, logout, password reset), abstractions. |
| `TrakX.Identity.Infrastructure` | Infrastructure | Persistence in the `identity` schema, password hashing, key management. |
| `TrakX.Identity.Api` | Host | HTTP endpoints, JWKS endpoint, cookies. |

Token issuing, JWKS and refresh use **OpenIddict** (decision recorded in the architecture doc). It lives only in Infrastructure/Api; Domain and Application must not reference it.

Design and compatibility constraints: [docs/architecture.md](../../docs/architecture.md).
