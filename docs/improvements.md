# Engineering Improvement Hub

Central place to record, discuss and track improvements. Process: Identify, Discuss, Evaluate, Prioritise, Create Jira ticket, Implement, Validate, Close. Priority reflects impact, not ease. Explain the problem before the solution; link evidence, Jira and PRs.

## Entry template

```
#### [Improvement Title]
Project / Solution:
Category: (Architecture, Code Quality, Performance, Database, Security, UX, Integrations, Infrastructure/DevOps, Testing, Technical Debt, Process, Monitoring)
Suggested By:
Date:
Priority: High / Medium / Low
Status: Proposed / Under Investigation / Approved / In Progress / Completed

1. Current Situation
2. Area for Improvement
3. Proposed Solution (and alternatives)
4. Expected Benefits
5. Potential Risks / Dependencies
6. Estimated Effort: Small / Medium / Large
7. Related References (Jira, docs, PR, discussions)
```

## Overview

| ID | Project | Improvement | Category | Priority | Status | Reference |
|---|---|---|---|---|---|---|
| IMP-001 | Gateway | Verify GT06 and other parsers against real device captures before declaring compatibility | Testing | High | Proposed | [protocols](protocols/README.md) |
| IMP-002 | Gateway | Per-model alarm and command catalogs instead of a single alarm map | Architecture | High | Proposed | [gt06-family](protocols/gt06-family.md) |
| IMP-003 | Gateway | Define ACK point per protocol (durable acceptance within the 5 s device deadline) | Architecture | High | Proposed | [open-questions](open-questions.md) |
| IMP-004 | Gateway | Always ACK login/heartbeat for unknown IMEIs, then quarantine (prevents reconnect storms and data burn) | Security | High | Proposed | [protocols](protocols/README.md) |
| IMP-005 | Tracking | Keep history-only paths (blind-area, re-upload, AIS `H`, JT808 0x0704 type 1) from touching latest location | Database | High | Proposed | [protocols](protocols/README.md) |
| IMP-006 | Capacity | Measure real reporting rates and online devices; vendor docs show 5 s to 5 min, not a universal 5 s | Performance | Medium | Proposed | [datasheets](protocols/device-datasheets.md) |
| IMP-007 | API | Create contract tests from the OpenAPI snapshot and Flutter client usage | Testing | High | Proposed | [api inventory](api/mobile-api-inventory.md) |
| IMP-008 | Gateway | Engine-lock command audit trail and confirmation from heartbeat terminal-info bit 7 | Security | High | Proposed | [gt06-family](protocols/gt06-family.md) |
| IMP-009 | Observability | Metrics for connected devices, packet validity, CRC failures, unknown IMEIs and ACK latency | Monitoring | Medium | Proposed | project instructions |
