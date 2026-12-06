# Devices (pluggable protocols)

Each protocol is its own class library that references **only** `TrakX.Devices.Abstractions`. The Gateway discovers protocols through DI.

| Project | Protocol | Spec |
|---|---|---|
| `TrakX.Devices.Abstractions` | `IDeviceProtocol`, `IDeviceProtocolSession`, normalized `DeviceMessage` types | n/a |
| `TrakX.Devices.Gt06` | GT06 family (`78 78` / `79 79`) | [gt06-family.md](../../docs/protocols/gt06-family.md) |
| `TrakX.Devices.Jt808` | JT/T 808-2013 (`0x7E`) | [jt808.md](../../docs/protocols/jt808.md) |
| `TrakX.Devices.Ais140` | AIS-140 ASCII (`$...*`) | [ais140.md](../../docs/protocols/ais140.md) |

To add a vendor, version or model, follow "Adding a new GPS device" in [docs/architecture.md](../../docs/architecture.md). Parsers are not implemented yet and need real device captures for fixtures.
