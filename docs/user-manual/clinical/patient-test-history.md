---
slug: patient-test-history
title: Test history
order: 110
chapter: Patients and orders
summary: Review verified, corrected, and invalidated results in the order they were recorded.
routes:
  - /patients/{id}?tab=test-history
---

![Test history](figures/patient-test-history.png)

**Test History** is the longitudinal record. It shows what was verified, what was later corrected, and what was invalidated. Current blood type and antibody history on the overview are derived from this record. They are not a separate notepad.

Use this tab when a result on the overview surprises you, when you are investigating a discrepancy, or when a clinician asks what the previous type and screen showed.

Each version keeps who entered it, who verified it, and when. A correction does not remove the earlier version. If you need to explain a change, open the version rather than relying on memory.

> Warning. An ABO or Rh discrepancy between the current result and history blocks routine issue until it is resolved with Retain or Replace. Test History is where you see both values.

## Antibody titers

**Antibody titers** keeps each titer as a doubling dilution and shows the change from the last one for the same antibody. Void a wrong titer with a reason. It stays visible and is left out of the comparison.
