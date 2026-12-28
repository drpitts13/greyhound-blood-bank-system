---
slug: facility-policies
title: Facility policy
order: 250
chapter: Rules and safety
summary: Set specimen windows, dual verification, electronic crossmatch, inventory receipt, and retention. Each edit requires a reason.
routes:
  - /admin/facility-policies
---

![Facility policy](figures/admin-facility-policies.png)

**Facility Policy** holds the parameters that drive clinical behavior: how long a specimen is valid, when a second person must verify, whether electronic crossmatch is allowed, how inventory receipt works, and how long records are retained. The page groups them by category. Filter by name, key, or citation.

Each row shows the current value and the citation the parameter was written against. Select the row to edit. Boolean parameters are true or false. Numeric parameters show the allowed range. A value outside the range is rejected. Every save requires a reason.

> Facility policy. Electronic crossmatch stays off until you set the policy that allows it. Turning it on does not by itself make any patient eligible. Antibody history, open workups, and the minimums in Crossmatch Settings still apply.

A parameter marked legal hold should not be edited to satisfy a convenience. The badge is there so you see the hold before you save.

Links on this page open [Crossmatch settings](crossmatch-settings) and [Compatibility tables](compatibility-rules). Those are separate catalogs. A change here does not edit the ABO table.

The bench feels a policy change on the next action. It does not reprint old issues. Say in the reason which procedure version you are implementing.

Three operational settings ship off or at a default that only warns. **Block results when reagent QC is open** stays off, so patient resulting continues while the reagent worklist has overdue, failed, or unreviewed rows. **Final disposition due hours** ships at 24 and only fills the warning board. **Require supply lot** stays off, so a modification can be saved without a lot.

## Facility time zone

**Facility time zone** sets the clock for every screen, printout, and typed time. Pick it before you go live. It starts as UTC, and the clock in the top bar always names the zone in use.

- Stored times do not change. Only how they are shown and typed changes, including on older records.
- Days in reports, trends, and schedules start at midnight on this clock.
- When clocks go back, the repeated hour is read as the first one.
- HL7 messages and SQL reports stay in UTC. Report files show times ending in `Z`, which means UTC.

> Warning. A unit received with only an expiration date before the zone was set was stored as the end of that day in UTC. After you choose a zone it shows a different hour. Check those units against their labels.

## Consent, platelets, laboratory values, and specimens

- **Tell staff when no transfusion consent is on file** controls only the missing notice. A refusal always shows.
- **Platelet response cutoffs** start at 0, which marks nothing as poor. Enter the values your medical director approves for early and later counts.
- **Laboratory values to keep** lists the codes your laboratory sends, each with the name to show, such as `HGB=Hemoglobin, PLT=Platelet count`.
- **Hours ahead to list specimens about to expire** feeds [Specimen follow-up](specimen-follow-up) and its alert.

## Unit holds

- **Hours a unit is held for a patient** starts at 72. After that the hold is listed for staff to keep or release. 0 means holds do not end.
- **Hours ahead to list a hold that is about to end** starts at 12.
- **Release held units when the hold ends** starts off. When it is on, the system releases them.

## Shifts

**Hours at which shifts start** is 7, 15, 23 until you change it. The [Workload](workload) report uses it.
