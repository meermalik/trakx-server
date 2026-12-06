# Platform

The fleet product. Validates Identity tokens locally (JWKS); does not reference Identity projects.

| Project | Layer | Responsibility |
|---|---|---|
| `TrakX.Domain` | Domain | Vehicles, devices, trips, geofences, alerts, rules. No dependencies. |
| `TrakX.Application` | Application | Use cases, interfaces, ingestion entry point taking `DeviceMessage`s. |
| `TrakX.Infrastructure` | Infrastructure | PostgreSQL/PostGIS, bulk GPS inserts, FCM, Cloudinary, archival. |
| `TrakX.Api` | Host | Mobile API (`/mobile/**`) and SSE. Must stay compatible with [the API inventory](../../docs/api/mobile-api-inventory.md). |
| `TrakX.Gateway` | Host | TCP listener, protocol detection, ACKs, hands decoded messages to Application. |
| `TrakX.Worker` | Host | Background and scheduled jobs. |

Rules: [docs/architecture.md](../../docs/architecture.md). Keep endpoints thin; no EF entities in API DTOs.
