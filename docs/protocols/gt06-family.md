# GT06 family (BY-GT06, S15, ET06, OBD, likely C036)

All values big-endian. Sources: BY-GT06 V3.0.11, S15 V3, ET06 V1.8, ET06 command list, OBD protocol.

## Frame

```
78 78 | len(1) | proto(1) | content | serial(2) | CRC(2) | 0D 0A
79 79 | len(2) | proto(1) | content | serial(2) | CRC(2) | 0D 0A   (extended)
```

- `len` = proto + content + serial + CRC (= 5 + content length). Total packet = 10 + content bytes.
- CRC-ITU (CRC-16/X-25): over `len` through `serial`; init `0xFFFF`, `fcs=(fcs>>8)^tab[(fcs^b)&0xFF]`, result `~fcs`. Bad CRC: drop.
- In `79 79` frames proto is **0x94** and the first content byte is a sub-type: `0x0A` ICCID (IMEI 8 + IMSI 8 + ICCID 10), `0x00` external voltage.

## Protocol numbers

| No. | Meaning | Server reply |
|---|---|---|
| 0x01 | Login | Yes (always) |
| 0x12 | Location V1.8 (`GT06SEL=0`) | Doc-dependent |
| 0x22 | Location V3 (`GT06SEL=1`) | Doc-dependent |
| 0xA0 | Location 4G (`GT06SEL=2`) | Unknown |
| 0x32 | Location V4 (`GT06SEL=3`) | Unknown |
| 0x13 | Heartbeat | Yes (always) |
| 0x36 | Expanded heartbeat | Yes |
| 0x15 | Terminal string reply to a command | No |
| 0x16 | Alarm (ET06, OBD) | Yes, `78 78 05 16 <serial> <crc> 0D 0A` |
| 0x26 | Alarm (S15, BY-GT06) | Yes |
| 0x1A | Address query by phone | 0x17 (Chinese) / 0x97 (English) |
| 0x80 | Server command | n/a |
| 0x94 | Extended info (`79 79`) | Check per doc |

ET06 also lists LBS-only, LBS-complete (neighbour cells) and satellite-SNR packets; their numbers are not in the text.

## Login 0x01

- ET06/OBD: 8-byte BCD IMEI only (len `0x0D`).
- S15/BY-GT06: IMEI(8) + type code(2) + timezone/language(2) (len `0x11`).
  - Type: `0x2000` has fuel cut, `0x2001` none (docs also say "fixed 0x0100").
  - Timezone/language: bits 15-4 = zone x100, bit 3 = 0 East / 1 West, bits 1-0 language. `0x3200` = GMT+8.
- IMEI: 15 digits as BCD with a leading 0 nibble.
- Reply: `78 78 05 01 <serial> <crc> 0D 0A` (echo proto + serial).

## Connection and timing

- Reply to login/heartbeat within **5 s** or the device drops and reconnects.
- 3 failures cause a timed reboot (10 or 20 min depending on document).
- First heartbeat about 3 min after login (ET06/OBD), 5 min (S15/BY-GT06).
- Blind-area: location with no ACK for 180 s is stored (up to 600). It is resent after the heartbeat is answered, up to 10 records per packet, 3 resends at 4 s intervals, then cleared. Lost on power reset.
- Serial: increments per message; first is 0 (S15/BY-GT06) or 1 (ET06/OBD). Documents conflict on persistence across resets. Not unique.

## Location (0x12 / 0x22 / 0xA0 / 0x32)

Order after proto: datetime(6, UTC, YY MM DD hh mm ss) | satellite byte (hi nibble = GPS info length, lo = satellite count) | lat(4) | lon(4) | speed(1, km/h) | course+status(2) | MCC(2) | MNC(1) | LAC(2) | CellID(3) | then variant fields | serial | CRC.

- Degrees = raw / 1,800,000 (raw = minutes x 30000). Valid range: lat 0-162,000,000, lon 0-324,000,000 (some docs misprint).
- Course/status byte 1: bit 5 differential GPS, **bit 4 GPS positioned (valid fix)**, bit 3 `1`=West, bit 2 `1`=North (`0`=South), bits 1-0 + byte 2 = 10-bit course (0x154C = N, E, 332 deg).
- **0x22** adds: ACC(1), upload mode(1), **real-time/re-upload flag(1) (0x00 realtime, 0x01 blind re-upload)**, mileage(4, km).
  - Upload modes: 0 timed, 1 distance, 2 inflection, 3 ACC change, 4 last point when stationary, 5 first valid point after network recovery/power-on.
  - "06 series" devices lack ACC/mode/re-upload. BY-GT06 appends a TLV voltage field (`len(2)=0003 id(2)=00C6 val(1)`).
- **0xA0 (4G)**: MCC bit 15 = 1 means 2-byte MNC; LAC 4 bytes; CellID 8 bytes; more upload modes (0x06-0x0E); optional mileage; external voltage (2 bytes, 0.01 V). **Read layout from the length byte.**
- **0x32 (V4)**: CellID 4 bytes; after mileage: ext. voltage(2, 0.01 V), ACC-on time(4, s), 2 reserved.
- Valid fix only if status bit 4 = 1. Reject out-of-range coordinates and impossible timestamps.
- Sample (documentation): `78 78 22 22 0F 0C 1D 02 33 05 C9 02 7A C8 18 0C 46 58 60 00 14 00 01 CC 00 28 7D 00 1F 71 00 00 01 00 08 20 86 0D 0A`.

## Heartbeat 0x13 / 0x36

Content: terminal info(1), voltage level(1), GSM level(1), alarm/language(2). Len `0x0A`.

- Terminal info: bit7 fuel/electricity cut, bit6 GPS positioned, bits5-3 alarm (000 normal, 001 vibration, 010 power cut, 011 low battery, 100 SOS; S15/BY-GT06 also 101 fatigue, 110 overspeed), bit2 charging, bit1 ACC, bit0 armed.
- Voltage level 0-6 (0 off ... 6 very high). GSM 0-4.
- 0x36 appends modules `id(2) len(1) data`; `0x0027` = external voltage / 100 (`00 27 02 05 46` = 13.5 V).

## Alarm packets (0x16 / 0x26)

Content: datetime, GPS block, LBS len(1)=0x08, MCC, MNC, LAC, CellID, terminal info, voltage, GSM, alarm/language(2). Byte 1 of the last field is the alarm code; low nibble of byte 2 is language (1 Chinese, 2 English), bit 4 light sensor. Illegal removal (0x0C) has top priority.

| Code | S15 | BY-GT06 | ET06 | OBD |
|---|---|---|---|---|
| 0x01 | SOS | SOS | SOS | SOS |
| 0x02 | Power cut | Power cut | Power cut | Power cut |
| 0x03 | Vibration | Vibration | Vibration | Shock |
| 0x04 | Fence in | Fence in | Fence in | - |
| 0x05 | Fence out | Fence out | Fence out | - |
| 0x06 | Overspeed | Overspeed | - | Overspeed |
| 0x09 | Displacement | Displacement | - | Fence out |
| 0x0A | Pseudo base station | Pseudo base station | - | - |
| 0x0B | - | Fake base station | - | - |
| 0x0C | Illegal removal | Illegal removal | - | - |
| 0x0D | Collision | Collision | - | - |
| 0x0E | Illegal start | Illegal start | - | Ext. low voltage |
| 0x0F | Car search | Car search | - | - |
| 0x13 | - | - | - | Remove |
| 0x14 | - | - | - | Car door |
| 0x19 | - | - | - | Battery low |
| 0x29 / 0x30 | Rapid accel / decel | - | - | - |
| 0x40 | - | External over-voltage | - | - |
| 0x41-0x43 | - | Slight / medium / severe collision | - | - |
| 0x44 | - | Emergency accel | - | - |
| 0x45 | - | Emergency decel | - | - |
| 0x46 | - | Sharp turn | - | - |
| 0x47 | - | Roll-over | - | - |
| 0x4C | Sharp turn | - | - | - |
| 0xF0 / 0xF1 / 0xF2 | - | - | - | Rapid accel / decel / collision |
| 0xFE / 0xFF | - | - | - | ACC on / off |

Note the same code can differ per model, so use a per-model map. (The S15 text lists 0x44 as fence in in one place; confirm with captures.)

## Commands

Server `0x80`: cmd length(1) = 4 + M | server flag(4) | ASCII command | language(2) | serial | CRC. Device replies `0x15` echoing the server flag, then a text result (ASCII, or GBK Chinese). **Correlate on server flag.**

| Model | Engine cut | Restore | Query |
|---|---|---|---|
| S15 / BY-GT06 | `RELAY,1#` | `RELAY,0#` | `RELAY#` |
| ET06 / OBD | `DYD,000000#` | `HFYD,000000#` | `DWXX#` |

- Cut is refused without a GPS fix or above about 20 km/h (`DYD=Unvalued Fix`, `DYD=Speed Limit...`).
- Other replies: `DYD=Success!`, `HFYD=Success!`, `HFYD=Fail!`, "Already in the state of ..." (state already set).
- Confirm the effect from heartbeat terminal-info bit 7. Audit every command.
- Config commands (ET06): `HBT,T1,T2#` (60-300 s ACC on / 60-300 min ACC off), `TIMER,T1,T2#` (location interval 5-60 s ACC on, 5-1800 s ACC off), `SERVER,0,ip,port,0#`, `APN#`, `STATUS#`, `VERSION#`, `WHERE#`, `PARAM#`, `RESET#`, `SZCS#GT06SEL=A`, `SZCS#GT06GPRSGMT=A` (keep 0), `SZCS#GT06ICCID=1`, `SZCS#GT06IEXVOL=A`, `SZCS#GT06METER=1`, `SPDADD`, `SPDSUBB`, `SZCS#PZ_WARN`. Commands must use English symbols; SMS or platform transparent transmission.

## Address query 0x1A

datetime(6), GPS block, phone(21 bytes ASCII zero padded), language(2), serial, CRC. Reply 0x17 (Chinese, 1-byte lengths) or 0x97 (English, 2-byte lengths): `ADDRESS&&<UCS-2 address>&&<phone>##`. Needs reverse geocoding.

## Known documentation errors

- Printed CRCs wrong in several samples; serial mismatches (70D8 vs 70DB); satellite byte `0xCF` vs `0xCC`; "3000" multiplier in the ET06 coordinate example; speed range "0-225" with 0xFF = 255; a stray `0D 00` stop bit in one table.
