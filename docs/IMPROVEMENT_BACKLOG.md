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
| 9 | Patient | Single patient timeline of specimens, results, products, reactions, and alerts | M | Done |
| 10 | Patient | Possible-duplicate patient finder feeding the existing merge | M | Done |
| 11 | Patient | Side-by-side merge preview showing conflicts and what will move | M | Done |
| 12 | Patient | Historical record import (type, antibodies, requirements) from a legacy system, with review | L | Done |
| 13 | Patient | Transplant record with donor and recipient ABO phases driving product choice (Decision) | L | Done |
| 14 | Patient | Printable patient antibody card and letter | S | Done |
| 15 | Testing | Batch result entry grid for many specimens on one test | L | Done |
| 16 | Testing | Batch verification of selected results, keeping self-verify rules | M | Done |
| 17 | Testing | Antibody titer results with prior-titer comparison and trend | M | Done |
| 18 | Testing | Reference laboratory send-out tracking: sent, due, received, result | M | Done |
| 19 | Testing | Specimen storage: rack and position, retrieval, and discard-due list | M | Done |
| 20 | Testing | Turnaround-time targets, overdue flags on worklists, and a report (Decision) | M | Done |
| 21 | Testing | Critical result notification log with read-back (Decision) | M | Done |
| 22 | Testing | Printable bench worksheets from the pending test worklist | S | Done |
| 23 | Orders | Order sets, such as pre-op or transfusion reaction workup | M | Done |
| 24 | Orders | Surgical blood schedule: expected case date, units needed, and readiness (Decision) | L | Done |
| 25 | Orders | Worklist assignment: claim, assign, and release a task | M | Done |
| 26 | Issue | Massive transfusion event board with pack rounds, timers, and running totals (Decision) | L | Done |
| 27 | Issue | Issue several units to one patient in one pass, each through the full issue gate | M | Done |
| 28 | Issue | Blood pickup request queue with requester, destination, and status | M | Done |
| 29 | Issue | Cooler tracking: contents, validated time, return due, and overdue alert | M | Done |
| 30 | Issue | Structured transfusion vital signs in place of free-form data | M | Done |
| 31 | Inventory | Unit search by antigen-negative profile and special attribute | M | Done |
| 32 | Inventory | Physical inventory count by scanning, with missing and unexpected units reconciled | M | Done |
| 33 | Inventory | Batch transfer, quarantine, and discard for selected units | M | Done |
| 34 | Inventory | Recall by a pasted or imported list of donation numbers | M | Done |
| 35 | Inventory | Oldest-first suggestion that explains why each compatible unit was ranked | M | Done |
| 36 | Inventory | Usage-based demand forecast that suggests par levels | M | Done |
| 37 | Inventory | Derivatives by lot and quantity, such as albumin and factor products | L | Done |
| 38 | Quality | Deviation CAPA: owner, root cause, tasks, due dates, and effectiveness check | M | Done |
| 39 | Quality | Equipment register with maintenance and calibration due dates | M | Done |
| 40 | Quality | Staff competency and training records with expiry alerts | M | Done |
| 41 | Quality | Reagent QC trends and lot-to-lot comparison | M | Done |
| 42 | Quality | Quality indicator dashboard: wastage, C:T, deviations, turnaround, reactions | M | Done |
| 43 | Quality | Hemovigilance summary export of reactions, with facility-entered categories | M | Done |
| 44 | Reports | Scheduled reports kept as dated files in the app | M | Done |
| 45 | Interfaces | Automatic retry with backoff for failed outbound HL7, plus a queue health view | M | Done |
| 46 | Interfaces | Downtime packet: printable patient histories and blank forms, refreshed on a schedule | M | Done |
| 47 | Security | Audit hash-chain verification on demand and on schedule, with an alert on a break | M | Done |
| 48 | Security | Self-service password change, password rules, and an active session list with revoke | M | Done |
| 49 | Platform | Server-side paging and search for patients and other full-table lists | L | Done |
| 50 | Platform | Browser end-to-end tests, a CI workflow, health checks, and structured logs | L | Done |

## Decisions made by the product owner (2026-12-27)

Each ships as an editable setting or facility-entered content, with the decision as the default.

- **13 Transplant phases:** a product that does not match the phase warns and needs an override reason and signature. The existing ABO hard stops still apply on top.
- **20 Turnaround targets:** STAT 60 minutes, routine 4 hours, from receipt to verified. Active at once.
- **21 Critical results:** the list starts with positive antibody screen, positive DAT, incompatible crossmatch, and ABO discrepancy.
- **24 Surgical schedule:** a case is ready with an accepted, unexpired specimen that covers the case date, a completed antibody screen, and the requested units allocated.
- **26 Massive transfusion packs:** the facility enters pack contents and timers. None are shipped.

## Second set: 50 more recommendations (2026-12-28)

The product owner picked all 50 on 2026-12-28. Status values and the "Decision" mark are the same as above.

| # | Area | Improvement | Size | Status |
|---|---|---|---|---|
| 51 | Everyday use | Show every date and time in the facility's own time zone (62 screens show UTC) | M | Done |
| 52 | Everyday use | Sort any table by column and export what is shown to CSV | M | Done |
| 53 | Everyday use | Pinned notes on patients, units, and orders, with an expiry date | S | Done |
| 54 | Everyday use | Staff announcements that each person must acknowledge | S | Done |
| 55 | Everyday use | Personal task list: assigned follow-ups with due dates and links to the record | M | Done |
| 56 | Everyday use | File attachments on patients, send-outs, deviations, and equipment | L | Done |
| 57 | Everyday use | Wall display for the lab: urgent orders, pickups, coolers, and overdue work, without patient names | M | Done |
| 58 | Everyday use | Sound and color feedback when a scan is accepted or refused | S | Done |
| 59 | Everyday use | Tablet layout with large targets for scanning at the refrigerator | M | Done |
| 60 | Patient | Transfusion consent and refusal record, shown at allocation and issue (Decision) | M | Done |
| 61 | Patient | Link mother and newborn charts, with a cord blood workup | L | Done |
| 62 | Patient | Red cell genotype results that feed the antigen profile, with review | M | Done |
| 63 | Patient | Platelet response: before and after counts, corrected count increment, and trend (Decision) | M | Done |
| 64 | Patient | Laboratory values from HL7, such as hemoglobin and platelets, shown beside the order | M | Done |
| 65 | Patient | Care plan for patients with long-term transfusion needs: products, schedule, and next due date | M | Done |
| 66 | Testing | Adsorption workup alongside the DAT and elution workup | M | Done |
| 67 | Testing | Specimen rejection report by reason, location, and collector, with recollection follow-up | S | Done |
| 68 | Testing | List of specimens about to expire for patients who still have units held or orders open | S | Done |
| 69 | Issue | Enter downtime paper records in one guided pass: issues, returns, and transfusions, with a reconciliation list | L | Done |
| 70 | Issue | Product preparation board: thaw, wash, irradiate, and divide requests with timers and ready times | M | Done |
| 71 | Issue | Read-only status page for wards: specimen, crossmatch, and units ready | M | Done |
| 72 | Issue | Allocation expiry: list of holds about to lapse, with extend and automatic release (Decision) | M | Done |
| 73 | Issue | Supervisor review queue for every override and emergency release, with sign-off | M | Done |
| 74 | Issue | Print labels and forms for many units or specimens at once | S | Done |
| 75 | Inventory | Shelf and position for each unit, with a printed location barcode | M | Done |
| 76 | Inventory | Short-dated units offered for transfer to another hospital or return to the supplier | M | Done |
| 77 | Inventory | Delivery discrepancies and supplier credit claims, with a supplier scorecard | M | Done |
| 78 | Inventory | Standing supplier orders by weekday, turned into drafts | S | Done |
| 79 | Inventory | Unit cost entered by the facility, with inventory value and cost of wastage | M | Done |
| 80 | Inventory | Supplies inventory: reagents, bags, and filters, with lots and reorder points | M | Done |
| 81 | Inventory | Import refrigerator and freezer readings from a monitoring system file | M | Done |
| 82 | Inventory | Irradiation and thaw run log: device, load, units, and operator in one entry | M | Done |
| 83 | Quality | Controlled procedures: versions, approval, review dates, and read-and-sign | L | Done |
| 84 | Quality | Proficiency testing: surveys, due dates, results, and follow-up | M | Done |
| 85 | Quality | Inspection checklists entered by the facility, with findings that open deviations | M | Done |
| 86 | Quality | Facility targets on quality indicators, with an alert when one is missed | S | Done |
| 87 | Quality | Transfusion report for each provider and service, ready to print | M | Done |
| 88 | Quality | Workload by hour, shift, and test, for staffing | M | Done |
| 89 | Administration | Second-person approval before a clinical setting takes effect (Decision) | L | Done |
| 90 | Administration | Move configuration between test and production, with a comparison before import | L | Done |
| 91 | Administration | Setup checklist that shows what is missing before go-live | M | Done |
| 92 | Administration | Training mode banner, and demo accounts hidden and refused outside training | S | Done |
| 93 | Security | Patient record access log and report: who opened which chart | M | Done |
| 94 | Security | Access review: unused accounts, last sign-in, and signed periodic review of roles | M | Done |
| 95 | Security | Quick lock and unlock for shared workstations without losing unsaved work | M | Done |
| 96 | Security | Keys for connected systems, with limited permissions, expiry, and rotation | M | Done |
| 97 | Interfaces | HL7 test bench: try a message against the mappings without saving anything | M | Done |
| 98 | Platform | Scheduled restore test that proves a backup can be opened and read | M | Done |
| 99 | Platform | Automated accessibility checks on every page, and fixes for what they find | M | Done |
| 100 | Platform | Installation package and upgrade guide, with a check before the database is updated | L | Done |

### Decisions for the second set (2026-12-28)

- **60 Consent:** missing consent at issue warns and never blocks. A recorded refusal always shows. Facility Policy setting.
- **63 Platelet response:** the app calculates and trends the corrected count increment. It flags a poor response only after the facility enters its own cutoffs.
- **72 Unit holds:** lapsing holds are listed with an alert, and staff extend or release them. Automatic release is a setting that starts off.
- **89 Second-person approval:** covers clinical rules, tests, products, and policies. It is a setting that starts off.

## Third set: 50 user experience recommendations (2026-12-30)

From a survey of the code and the running screens. The product owner picked all 50 on 2026-12-30. Status values and the "Decision" mark are the same as above.

| # | Area | Improvement | Size | Status |
|---|---|---|---|---|
| 101 | Getting around | Stay signed in after a page reload or in a new tab, until the usual idle limit (Decision) | M | Picked |
| 102 | Getting around | One-row top bar; today it takes three rows on a common screen width | S | Picked |
| 103 | Getting around | Narrow menu that folds to icons and remembers which sections were open | M | Picked |
| 104 | Getting around | Star screens to pin them at the top of the menu | S | Picked |
| 105 | Getting around | Type to filter the menu | S | Picked |
| 106 | Getting around | Command box (Ctrl+K): type an action or screen name and go there | M | Picked |
| 107 | Getting around | One account menu in place of four links under the menu | S | Picked |
| 108 | Getting around | Live counts beside menu items, such as results to verify and pickups waiting | M | Picked |
| 109 | Getting around | Going back to a list restores its filters, page, and scroll position | M | Picked |
| 110 | Getting around | Links to the next likely step after finishing an action | M | Picked |
| 111 | Messages and feedback | Save messages that stay in view wherever the page is scrolled, and are read out by screen readers | M | Picked |
| 112 | Messages and feedback | Placeholder shapes while a list loads, in place of "Loading..." | S | Picked |
| 113 | Messages and feedback | Buttons show that they are working and ignore a second click | M | Picked |
| 114 | Messages and feedback | Errors shown beside the field they belong to, with required fields marked | L | Picked |
| 115 | Messages and feedback | One consistent confirmation window in place of browser pop-ups, naming what will happen | M | Picked |
| 116 | Messages and feedback | Unavailable buttons look unavailable and say what is missing | S | Picked |
| 117 | Messages and feedback | Clear error, not-found, and lost-connection screens; the error bar close button now shows "??" | S | Picked |
| 118 | Messages and feedback | Undo for simple non-clinical actions, such as taking down a note or finishing a task | M | Picked |
| 119 | Messages and feedback | Recover long unsaved notes after a lost connection or sign-out (Decision) | L | Picked |
| 120 | Messages and feedback | Empty lists say what to do next, with a button | M | Picked |
| 121 | Lists and tables | Saved filters on every main list; today only Inventory and Audit have them | M | Picked |
| 122 | Lists and tables | Choose, order, and remember the columns of a list | L | Picked |
| 123 | Lists and tables | Table headings and the first column stay in view while scrolling | S | Picked |
| 124 | Lists and tables | Active filters shown as removable chips, with Clear all | M | Picked |
| 125 | Lists and tables | Side preview of a patient or unit without leaving the list | L | Picked |
| 126 | Lists and tables | Less-used row buttons move into a More menu | M | Picked |
| 127 | Lists and tables | Select several alerts or tasks and handle them together | M | Picked |
| 128 | Lists and tables | Choose rows per page and jump to a page | S | Picked |
| 129 | Lists and tables | Lists turn into cards on phones and small tablets | L | Picked |
| 130 | Lists and tables | Times also shown as "in 5 h" or "2 d ago", with overdue in color | S | Picked |
| 131 | Forms and entry | One date and time box with Now, quick choices, and typed entry (31 screens) | L | Picked |
| 132 | Forms and entry | The same scan-ready patient, unit, and specimen picker everywhere, showing who or what was picked | L | Picked |
| 133 | Forms and entry | Save bar that stays in view on long forms | S | Picked |
| 134 | Forms and entry | Guided issue screen: one step at a time, with a final summary | L | Picked |
| 135 | Forms and entry | Guided delivery receiving: scan, check, and finish, with running totals | M | Picked |
| 136 | Forms and entry | Remember the last non-clinical choices, such as printer and location | S | Picked |
| 137 | Key screens | Patient name, MRN, birth date, type, and antibodies stay in view on the whole chart | M | Picked |
| 138 | Key screens | Patient chart notices grouped into one panel, most serious first | M | Picked |
| 139 | Key screens | Test worklist with the list and the result entry side by side | L | Picked |
| 140 | Key screens | Stock grid by product and blood type at the top of Inventory, with a tidier heading | M | Picked |
| 141 | Key screens | Supervisor queue grouped by kind, with short details that expand; today it is over 10 screens long | M | Picked |
| 142 | Key screens | Alerts grouped by severity and area, with the reason and action on one line | M | Picked |
| 143 | Key screens | Compatibility shows the patient and the unit side by side before a crossmatch is recorded | M | Picked |
| 144 | Key screens | Unit chart opens with a strip showing where the unit is in its life | M | Picked |
| 145 | Key screens | Facility Policy with a section list, plain wording, and one setting open at a time; today it is 26 screens long | L | Picked |
| 146 | Key screens | Dashboard cards each person can add, hide, and arrange | L | Picked |
| 147 | Look and accessibility | Icons and one set of status colors on every screen, with a legend | L | Picked |
| 148 | Look and accessibility | Compact or roomy spacing, chosen by each person | M | Picked |
| 149 | Look and accessibility | High-contrast theme and colors that work for color-blind staff | M | Picked |
| 150 | Look and accessibility | Short guided tour for new staff, and a What is new panel after an update | M | Picked |

### Decisions for the third set (2026-12-30)

- **101 Stay signed in:** a page reload or a new tab in the same browser keeps the sign-in until the usual idle limit, sign-out, or the browser closes. A locked screen stays locked.
- **119 Unsaved notes:** kept on the server for 24 hours, shown only to the person who typed them, and deleted once saved. Nothing about patients stays on the workstation.
