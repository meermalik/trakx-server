# Device datasheets

## S15 (GPS+GSM tracker with 10000 mAh battery)

Manual: SMS/GPRS, TCP. Uses the GT06-family protocol (see [gt06-family.md](gt06-family.md)).

- SMS server setup: `<SPBSJ*P:BSJGPS*T:ip,port*A:APN*N:phone*C:interval*3P:XTTTT>`. Interval 3-10800 s; `3P:X` is `0` continuous or `1` dormancy timing (TTTT minutes, 10-720).
- Modes: real-time (`<SPBSJ*P:BSJGPS*3P:0>`), deep power-saving (`...3P:110`, wake and upload every 10-720 min), smart power-saving (`...3P:2`, offline when parked, online on vibration).
- Default tracking: upload when the device moves over 50 m within 30 s; turning-point upload; blind-area store 600 records; EPO assisted positioning; light-sensor alarm.
- **Devices in power-saving modes go offline when parked. Offline is not a fault.**
- LEDs: GSM red (flash init, slow flash normal, steady = GPRS online), GPS yellow (flash searching, steady = fixed), charge red/green.

## C036 4G car charger (datasheet V1.0, 2022-11-04; scanned PDF, read via OCR)

- SIMCOM 7670G (4G) / Quectel M25 (2G); GPS + BDS + LBS (AT6558R); 9-32 V, 50 mAh backup; 3-axis sensor; SOS button; nano SIM.
- Reporting: **ignition on and stationary: every 5 minutes; ignition on and moving: every 20 seconds.**
- Alarms: vibration, overspeed, removal, power off; geofence; SMS/call to guardian on alarm; blind-area retransmission; remote upgrade/configuration; AGPS.
- Protocol is not in the datasheet. Probably GT06 family (4G `0xA0` or V3 `0x22`). **Unconfirmed.**
- Note: the datasheet's Chinese-to-English translation is loose ("demolition alarm" = removal/tamper alarm).

## Reporting rates in the documents (capacity planning)

| Device | Rate |
|---|---|
| ET06 | `TIMER` 5-60 s ACC on, 5-1800 s ACC off |
| S15 | about 30 s default; distance/turn based; power-saving up to 720 min |
| C036 | 20 s moving, 5 min stationary |
| JT808 | parameter 0x0029 default interval (value not given) |

The documents do not support a universal 5 s per device assumption. Measure actual rates.
