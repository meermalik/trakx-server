# Open questions and missing information

Do not guess these. Obtain them or label any assumption clearly.

## Devices and protocols
1. Which installed model uses which protocol (S15, ET06, OBD, C036, GT10, Markon AIS-140, other)?
2. Real raw packet captures (hex) per model: login, heartbeat, location, alarm, command and reply. Vendor samples are not captures from installed devices.
3. Does each firmware expect an ACK for location packets? Docs conflict (ET06/OBD: none; S15 example: yes).
4. Protocol numbers for ET06 LBS-only, LBS-complete and SNR packets.
5. Does any installed device use the "06 series" 0x22 layout (no ACC/mode/re-upload fields)?
6. Alarm code 0x44 on S15: fence in or emergency acceleration? (Docs differ between S15 and BY-GT06.)
7. AIS-140 checksum algorithm and exact PVT reply.
8. Real reporting rates and online-device count, to size the system.

## Backend and data
9. Existing database schema, migrations and a data sample (or read-only access). The OpenAPI spec has no storage details.
10. Existing backend source, if any, and deployment configuration.
11. Authentication internals: JWT claims, lifetimes, refresh rotation/revocation, cookie names and flags, password hash format.
12. Role, company and vehicle access rules.
13. Report types, columns and calculation rules (`POST /mobile/reports/{reportType}`).
14. Trip detection rules (stop threshold, ignition handling).
15. SSE contract details: event names, heartbeat interval, ordering, reconnect behaviour.
16. Alert trigger rules and FCM payloads; Firebase credentials (as secrets).
17. Engine-lock: supported models, synchronous vs asynchronous confirmation.
18. External integrations: YouTube source for `/mobile/videos`, Cloudinary credentials, reverse-geocoding provider.

## Learned from the OpenAPI `FilterParams` schema (need rules)
- `viewMode` is `HIERARCHY` (lower-level entities) or `CREATED_BY` (default): what is the user hierarchy and how does it combine with company isolation?
- `state` filters vehicles by `MOVING`, `IDLE`, `STOPPED`, `OFFLINE`: what are the thresholds (speed, ignition, last-packet age)? Note power-saving devices go offline when parked by design.
- `entityType` (`all`, `USER`, `VEHICLE`, `DEVICE`) implies a recycle bin / soft delete: which endpoints use it, and what are the restore and retention rules?
- Search covers device `imei`, `simNumber`, `firmwareVersion`, so the device table holds these. The full schema is still needed.

## Identity (independent service)
- Existing JWT details to preserve: signing algorithm, claim names, access/refresh lifetimes, cookie names and flags, refresh rotation/revocation.
- Password hash format and how existing users migrate into the `identity` schema.
- Who owns roles and the user hierarchy (`HIERARCHY` / `CREATED_BY` view modes): Identity or Platform? The recommendation is Platform, with Identity holding only credentials and sessions.
- Should `/mobile/auth/*` stay served at the same URL by the Platform (delegating to Identity) or be routed by a reverse proxy?

## Clients
19. Flutter Mobile and Web source: real API usage and workflows (authoritative together with the spec).

## Decisions pending
- ACK point per protocol (durability vs the 5 s deadline).
- Unknown-IMEI policy (quarantine and ACK is recommended).
- Topology and cost: do not promise < INR 2000/month at full load.
