# trakx-server

Server backend for TrakX, a GPS fleet-tracking product (target: C# / ASP.NET Core / .NET 10, PostgreSQL + PostGIS, Azure). The solution is [TrakX.sln](TrakX.sln).

**Status:** discovery plus an empty, building solution scaffold (no business logic). Layout, dependency rules and the "add a new GPS device" guide: [docs/architecture.md](docs/architecture.md). Do not make broad code changes until the compatibility and gap assessment is approved.

Build: `dotnet build TrakX.sln`

| Folder | Contents |
|---|---|
| [src/Identity](src/Identity/README.md) | Independent identity service (own deployable and DB schema) |
| [src/Platform](src/Platform/README.md) | Fleet Domain/Application/Infrastructure, Api, Gateway, Worker |
| [src/Devices](src/Devices/README.md) | Pluggable GPS protocol libraries |
| `tests/` | Identity, Api and Devices test projects |

## Read this first (developers and AI assistants)

1. [.github/copilot-instructions.md](.github/copilot-instructions.md): project rules, architecture, priorities. Source of truth.
1a. [docs/architecture.md](docs/architecture.md): solution layout, dependency rules, Identity independence, adding device protocols.
2. [docs/api/mobile-api-inventory.md](docs/api/mobile-api-inventory.md): the existing Mobile API (38 paths) that must stay compatible. Raw spec snapshot: [docs/api/mobile-openapi.json](docs/api/mobile-openapi.json) (live: `https://api.trakxgps.com/v3/api-docs/Mobile`).
3. [docs/protocols/README.md](docs/protocols/README.md): GPS device protocols and cross-cutting rules for ingesting data.
4. [docs/open-questions.md](docs/open-questions.md): what is unknown. Do not guess; ask or label assumptions.
5. [docs/improvements.md](docs/improvements.md): improvement log using the team template.

## Non-negotiables

- Preserve the existing API contract and the SSE stream `GET /stream/telemetry/{vehicleId}` (URL, auth, event names/JSON, heartbeat, headers). Flutter clients must keep working unchanged.
- Enforce company and vehicle isolation server-side on every query, command and stream.
- Devices are identified by IMEI (or JT808 phone + auth code), never by IP. Unknown IMEIs still get login/heartbeat ACKs, then are quarantined.
- Store `gps_time` and `received_at` separately in UTC. Heartbeats are not locations. History/blind-area/re-upload data never updates latest location. Do not discard unchanged points.
- Validate frame length, CRC/checksum and coordinate ranges before persisting.
- Never trust CRCs printed in vendor documents; compute them. Test with real anonymised captures once available.
- No secrets in source or logs.

## Device protocol families

| Start bytes | Protocol | Reference |
|---|---|---|
| `78 78` / `79 79` | GT06 family (S15, ET06, OBD, BY-GT06, probably C036) | [gt06-family.md](docs/protocols/gt06-family.md) |
| `7E` | JT/T 808-2013 (GT10) | [jt808.md](docs/protocols/jt808.md) |
| `$` | AIS-140 ASCII (Markon NIC) | [ais140.md](docs/protocols/ais140.md) |

Datasheet facts and reporting rates: [device-datasheets.md](docs/protocols/device-datasheets.md).

## Mobile API areas

Auth, users/profile/notification mute, vehicles (live map, snapshot, trips, GPS details, alert settings, parking alarm, mileage, driver assignment), drivers, geofences, reports, engine-lock command, FCM tokens, system types, videos, Cloudinary signature, and the SSE telemetry stream. Details: [inventory](docs/api/mobile-api-inventory.md).

## Next steps

1. Obtain items in [open-questions.md](docs/open-questions.md) (database schema, Flutter source, device captures, model-to-protocol mapping).
2. Produce the compatibility and gap report and phased roadmap.
3. Implement after approval, with contract tests, protocol fixtures and quality gates.
