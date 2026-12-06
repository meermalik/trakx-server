# Identity

Independent authentication service. Must not reference any `TrakX.*` Platform project.

| Project | Layer | Responsibility |
|---|---|---|
| `TrakX.Identity.Domain` | Domain | Users, credentials, tokens, rules. No dependencies. |
| `TrakX.Identity.Application` | Application | Use cases (login, refresh, logout, password reset), abstractions. |
| `TrakX.Identity.Infrastructure` | Infrastructure | Persistence in the `identity` schema, password hashing, key management. |
| `TrakX.Identity.Api` | Host | HTTP endpoints, JWKS endpoint, cookies. |

Design and compatibility constraints: [docs/architecture.md](../../docs/architecture.md).
