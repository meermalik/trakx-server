# Architecture

Status: scaffold only. Projects, references and the device-protocol contract exist; no business logic is implemented yet.

## Solution layout

```
src/
  Identity/                       independent service (own deployable, own DB schema)
    TrakX.Identity.Domain
    TrakX.Identity.Application
    TrakX.Identity.Infrastructure
    TrakX.Identity.Api            issues and refreshes JWTs, publishes JWKS
  Platform/                       fleet product
    TrakX.Domain
    TrakX.Application
    TrakX.Infrastructure
    TrakX.Api                     Mobile API (/mobile/**) and SSE (/stream/telemetry/{vehicleId})
    TrakX.Gateway                 persistent TCP connections, protocol detection, ACKs
    TrakX.Worker                  background jobs: archival, reports, scheduled work
  Devices/                        pluggable GPS protocols
    TrakX.Devices.Abstractions    IDeviceProtocol + normalized messages (no platform dependency)
    TrakX.Devices.Gt06            78 78 / 79 79
    TrakX.Devices.Jt808           0x7E
    TrakX.Devices.Ais140          $...*
tests/
  TrakX.Identity.Tests  TrakX.Api.Tests  TrakX.Devices.Tests
```

Shared build settings are in [Directory.Build.props](../Directory.Build.props) (net10.0, nullable, warnings as errors).

## Dependency rules (enforced by project references)

```
Identity.Api -> Identity.Application, Identity.Infrastructure
Identity.Infrastructure -> Identity.Application -> Identity.Domain

Api / Worker -> Application, Infrastructure
Gateway -> Application, Infrastructure, Devices.Abstractions, Devices.* (composition root only)
Infrastructure -> Application -> Domain, Devices.Abstractions
Devices.Gt06 / Jt808 / Ais140 -> Devices.Abstractions
```

- Domain depends on nothing. Application never references Infrastructure.
- **Identity and Platform never reference each other.** No shared project: if something must be shared, it is a published contract (token claims, JWKS), not a code reference.
- Only the Gateway references concrete protocol libraries. Application and Domain see only the normalized `DeviceMessage` types.
- Do not put every packet through MediatR or a generic repository; the ingestion path stays direct.

## Identity independence

- Separate process and deployment. Own PostgreSQL **schema** (`identity`) on the shared server; the Platform has its own schema and never queries `identity` tables.
- Identity issues JWTs signed with an asymmetric key and exposes a JWKS endpoint. The Platform API validates tokens **locally** from the public keys (cached), with no runtime call to Identity. If Identity is down, existing tokens keep working until expiry; only login/refresh are unavailable.
- **Decision: Identity uses OpenIddict** (with ASP.NET Core Identity or a custom user store on EF Core/Npgsql in the `identity` schema) for token issuing, JWKS and refresh handling. Layering is kept: Domain/Application hold our user and credential rules; OpenIddict stays in `Identity.Infrastructure`/`Identity.Api` and is never referenced by inner layers. Condition: it must reproduce the existing JWT claims, lifetimes and refresh-token cookie behaviour exactly; if it cannot, extend it with custom handlers rather than change the clients. Verify against a sample token before building login/refresh.
- Platform authorization data (company, vehicle access, role hierarchy) lives in the Platform. Identity answers "who is this", the Platform answers "what may they see". Tenant and vehicle checks stay server-side in the Platform.
- **Compatibility constraint:** the existing clients rely on `POST /mobile/auth/login|refresh|logout` (JWT and refresh-token cookies) and the existing claims. Those routes must keep working unchanged, so the Platform (or a gateway route) must expose them while delegating to Identity. How the existing users and password hashes migrate is an open question ([open-questions.md](open-questions.md)).
- Open item: signing algorithm, key rotation, token lifetimes, claim names (must match what the clients and old backend use).

## Adding a new GPS device or protocol version

1. **New firmware or model of a known protocol:** add a variant inside that protocol library (for example a new location layout in `TrakX.Devices.Gt06`), selected by the device's model/`GT06SEL` setting. No other project changes.
2. **New vendor or protocol:**
   1. Create `TrakX.Devices.<Name>` referencing only `TrakX.Devices.Abstractions`.
   2. Implement `IDeviceProtocol` (`Probe` on first bytes, `CreateSession` for per-connection state) and `IDeviceProtocolSession` (`TryDecode` with partial and multi-frame handling, `EncodeCommand`).
   3. Map the vendor data to the normalized messages (`LoginMessage`, `HeartbeatMessage`, `LocationMessage`, `AlarmMessage`, `CommandResponseMessage`). Mark blind-area / re-upload data `IsHistorical`. Convert timestamps to UTC.
   4. Keep the model's alarm table and command grammar inside the plugin.
   5. Add `Add<Name>Protocol()` and call it from the Gateway composition root.
   6. Add fixtures to `TrakX.Devices.Tests` using real anonymised captures (compute CRCs; never trust printed ones).
3. Protocol reference material is in [protocols/](protocols/README.md).

## Process boundaries

| Process | Purpose | Scales by |
|---|---|---|
| Identity.Api | Login, refresh, JWKS | HTTP instances |
| Api | Mobile API and SSE | HTTP instances |
| Gateway | Device TCP ingestion | Own instance(s), sticky by connection |
| Worker | Background jobs | Own instance |

Start as separate processes on one host to keep cost low; split further only when measurements justify it.

## Not decided yet

Persistence model and migrations, how the Gateway hands data to ingestion (durability and ACK point), SSE fan-out across instances, deployment topology. See [open-questions.md](open-questions.md) and [improvements.md](improvements.md).
