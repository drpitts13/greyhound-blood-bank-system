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

Numeric results show their units and, when outside the test's ranges, **L**, **H**, **LL**, or **HH**. A titer shows as its endpoint (for example 1:32), and a later titer of the same test says how it changed, for example "2 dilutions higher than 1:8 on 2026-10-01". That is information only: what change matters is your medical director's decision.

Each version keeps who entered it, who verified it, and when. **Entered / verified** shows the person who entered the result (hover for the time), how it arrived (**Manual**, **Instrument**, **Interface**, or **Calculated**), who verified it, and who invalidated it. A correction does not remove the earlier version. To explain a change, tick **Corrected or invalidated only**: every version of each changed result is listed together, by tube and test, newest first, with the reason on each row. The accession opens that tube's history on Specimens, and the order number opens Orders showing that order.

**Correcting a result.** If you may correct results, the current verified version of each result has a **Correct** button. It opens the tube's results on **Specimens** with that result's correction form open: enter the new value and the reason, then **Save correction**. The earlier version stays here, marked prior. Earlier versions, corrected or invalidated rows, and results not yet verified have no Correct button; a result not yet verified is changed where it is entered.

> Warning. An ABO or Rh discrepancy between the current result and history blocks routine issue until it is resolved with Retain or Replace. Test History is where you see both values.

## Antibody titers

**Antibody titers** keeps each titer as a doubling dilution and shows the change from the last one for the same antibody. Void a wrong titer with a reason. It stays visible and is left out of the comparison.

**QC review.** A result tested with a reagent lot whose QC then failed, and not yet reviewed, is marked **QC review** beside its status; hover to see the lot, and open Reagent QC to review it. The mark goes once the result is reviewed.
