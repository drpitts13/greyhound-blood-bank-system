# Improvement backlog

Fifty recommendations from a survey of the code on 2026-12-27. The product owner picks the items to build.
The product owner picked all 50 on 2026-12-27. Status values: Proposed, Picked, Done, Declined.

"Decision" marks an item with a clinical or policy choice. It ships as a facility setting or facility-entered
content, never as an invented threshold. Scope decisions in `COMPETITOR_GAP_QUEUE.md` (no donor module, FHIR,
email/SMS alerts, RhIG candidacy, or multi-facility database) still hold.

| # | Area | Improvement | Size | Status |
|---|---|---|---|---|
| 1 | Navigation | Scan-anywhere search box: MRN, name, accession, unit number, or order opens the right record | M | Done |
| 2 | Navigation | Recently opened patients and units, per user | S | Done |
| 3 | Navigation | Keyboard shortcuts for main screens and common actions, with a help overlay | S | Done |
| 4 | Navigation | Role-based home screens for bench tech, supervisor, and administrator | M | Done |
| 5 | Navigation | Per-user preferences: saved filters, default location, default printer | M | Done |
| 6 | Navigation | Dark theme and larger-text option | M | Done |
| 7 | Navigation | Warn before leaving a form with unsaved entries | S | Done |
| 8 | Navigation | Live-updating dashboard, worklists, and alert badge without a page refresh | M | Done |
| 9 | Patient | Single patient timeline of specimens, results, products, reactions, and alerts | M | Picked |
| 10 | Patient | Possible-duplicate patient finder feeding the existing merge | M | Picked |
| 11 | Patient | Side-by-side merge preview showing conflicts and what will move | M | Picked |
| 12 | Patient | Historical record import (type, antibodies, requirements) from a legacy system, with review | L | Picked |
| 13 | Patient | Transplant record with donor and recipient ABO phases driving product choice (Decision) | L | Picked |
| 14 | Patient | Printable patient antibody card and letter | S | Picked |
| 15 | Testing | Batch result entry grid for many specimens on one test | L | Picked |
| 16 | Testing | Batch verification of selected results, keeping self-verify rules | M | Picked |
| 17 | Testing | Antibody titer results with prior-titer comparison and trend | M | Picked |
| 18 | Testing | Reference laboratory send-out tracking: sent, due, received, result | M | Picked |
| 19 | Testing | Specimen storage: rack and position, retrieval, and discard-due list | M | Picked |
| 20 | Testing | Turnaround-time targets, overdue flags on worklists, and a report (Decision) | M | Picked |
| 21 | Testing | Critical result notification log with read-back (Decision) | M | Picked |
| 22 | Testing | Printable bench worksheets from the pending test worklist | S | Picked |
| 23 | Orders | Order sets, such as pre-op or transfusion reaction workup | M | Picked |
| 24 | Orders | Surgical blood schedule: expected case date, units needed, and readiness (Decision) | L | Picked |
| 25 | Orders | Worklist assignment: claim, assign, and release a task | M | Picked |
| 26 | Issue | Massive transfusion event board with pack rounds, timers, and running totals (Decision) | L | Picked |
| 27 | Issue | Issue several units to one patient in one pass, each through the full issue gate | M | Picked |
| 28 | Issue | Blood pickup request queue with requester, destination, and status | M | Picked |
| 29 | Issue | Cooler tracking: contents, validated time, return due, and overdue alert | M | Picked |
| 30 | Issue | Structured transfusion vital signs in place of free-form data | M | Picked |
| 31 | Inventory | Unit search by antigen-negative profile and special attribute | M | Picked |
| 32 | Inventory | Physical inventory count by scanning, with missing and unexpected units reconciled | M | Picked |
| 33 | Inventory | Batch transfer, quarantine, and discard for selected units | M | Picked |
| 34 | Inventory | Recall by a pasted or imported list of donation numbers | M | Picked |
| 35 | Inventory | Oldest-first suggestion that explains why each compatible unit was ranked | M | Picked |
| 36 | Inventory | Usage-based demand forecast that suggests par levels | M | Picked |
| 37 | Inventory | Derivatives by lot and quantity, such as albumin and factor products | L | Picked |
| 38 | Quality | Deviation CAPA: owner, root cause, tasks, due dates, and effectiveness check | M | Picked |
| 39 | Quality | Equipment register with maintenance and calibration due dates | M | Picked |
| 40 | Quality | Staff competency and training records with expiry alerts | M | Picked |
| 41 | Quality | Reagent QC trends and lot-to-lot comparison | M | Picked |
| 42 | Quality | Quality indicator dashboard: wastage, C:T, deviations, turnaround, reactions | M | Picked |
| 43 | Quality | Hemovigilance summary export of reactions, with facility-entered categories | M | Picked |
| 44 | Reports | Scheduled reports kept as dated files in the app | M | Picked |
| 45 | Interfaces | Automatic retry with backoff for failed outbound HL7, plus a queue health view | M | Picked |
| 46 | Interfaces | Downtime packet: printable patient histories and blank forms, refreshed on a schedule | M | Picked |
| 47 | Security | Audit hash-chain verification on demand and on schedule, with an alert on a break | M | Picked |
| 48 | Security | Self-service password change, password rules, and an active session list with revoke | M | Picked |
| 49 | Platform | Server-side paging and search for patients and other full-table lists | L | Picked |
| 50 | Platform | Browser end-to-end tests, a CI workflow, health checks, and structured logs | L | Picked |

## Decisions made by the product owner (2026-12-27)

Each ships as an editable setting or facility-entered content, with the decision as the default.

- **13 Transplant phases:** a product that does not match the phase warns and needs an override reason and signature. The existing ABO hard stops still apply on top.
- **20 Turnaround targets:** STAT 60 minutes, routine 4 hours, from receipt to verified. Active at once.
- **21 Critical results:** the list starts with positive antibody screen, positive DAT, incompatible crossmatch, and ABO discrepancy.
- **24 Surgical schedule:** a case is ready with an accepted, unexpired specimen that covers the case date, a completed antibody screen, and the requested units allocated.
- **26 Massive transfusion packs:** the facility enters pack contents and timers. None are shipped.
