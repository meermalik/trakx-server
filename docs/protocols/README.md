# Device protocols: overview

Source: 9 vendor documents (BY-GT06 V3.0.11, S15 PROTOCOL V3, ET06 Communication Protocol V1.8, ET06 command list V2, OBD protocol, GT10 JT/T 808-2013, Markon AIS-140 NIC V1.0, S15 user manual, C036 datasheet). All were read in full (C036 is a scanned PDF, read via OCR).

> **Rule:** vendor documents contain typos and bad printed CRCs. Never copy a sample CRC into a test. Compute it. Treat documented samples as *documentation samples*, not captures from installed devices.

## Protocol detection (first bytes of a TCP connection)

| First bytes | Protocol | Doc |
|---|---|---|
| `78 78` / `79 79` | GT06 family | [gt06-family.md](gt06-family.md) |
| `7E` | JT/T 808-2013 (GT10) | [jt808.md](jt808.md) |
| `$` | AIS-140 ASCII (Markon NIC) | [ais140.md](ais140.md) |

Model-to-protocol mapping for the installed fleet is **unknown**; see [../open-questions.md](../open-questions.md). Datasheet facts: [device-datasheets.md](device-datasheets.md).

## Rules that apply to every protocol

1. Identify a device by the IMEI (GT06, AIS-140) or phone number + auth code (JT808). **Never by IP.**
2. Store `gps_time` (device) and `received_at` (server) separately, both UTC. JT808 times are GMT+8 and must be converted. GT06 devices report UTC unless `GT06GPRSGMT=1` (keep it 0).
3. Heartbeats and status packets are **not** location points.
4. Re-upload / blind-area / history data goes to history only. It must **never** update the latest-location table. Latest is updated only for a valid fix with a newer GPS time.
5. Do not drop unchanged or duplicate-looking points (full-resolution history is required). Serial numbers are not unique identities.
6. Respect device ACK deadlines (about 5 s for GT06 login/heartbeat). The ACK point must fit the durability promise.
7. Unknown or unprovisioned IMEIs must still get login/heartbeat ACKs (the device would otherwise reconnect in a loop and burn data), then be quarantined and their data ignored.
8. Parsers must handle partial reads and multiple frames per read.
9. Alarm codes and command grammars differ per model. Use per-model catalogs.
10. Audit every command, especially engine cut/restore.
