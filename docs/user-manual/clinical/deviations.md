---
slug: deviations
title: Deviations
order: 290
chapter: Quality and operations
summary: Record a nonconformance, link it to the patient, unit, or order it affects, and track it to closure.
routes:
  - /deviations
---

![Deviations](figures/deviations.png)

**Deviations** is the quality record for something that did not follow procedure: a wrong unit selected and caught, a labeling error, a temperature excursion, a missed retrospective crossmatch, an interface result filed on the wrong patient. You need permission to manage deviations.

## Write the record

Describe what happened, when it was discovered, and what the immediate risk is. Link the patient, specimen, unit, order, or issue that is involved so the next person can open the chart without searching. From a unit page or a patient chart, **Record deviation** in the **Deviations** panel opens this form already linked to that unit or patient, and the panel lists the deviations linked to it. On the form itself, scan or type the unit's DIN, the patient's MRN, the tube's accession, or the order number in **Related record** and press Enter: one exact match is linked and named; when several match, choose one. For an issue, a result, or an HL7 message, choose the type and enter its id. The link is a reference. It does not by itself quarantine a unit or invalidate a result. Do those actions in Inventory or on the result, and cite the deviation.

A deviation the system writes (for example a temperature excursion) saves its times in UTC, so the record reads the same on any workstation. On screen they are shown in local time, as the **Reported** column is (*read 8.5 °C at 2026-11-12 11:43*); the saved text is unchanged.

Status moves from open toward closure as the corrective action is done. Closure requires the outcome, not a blank completion: **Save** stays disabled for Closed until **Corrective action** says what was done, or why no action is needed. A corrective action once recorded can be edited but not emptied. Reopening a closed deviation clears who closed it and when; the audit trail keeps the earlier close.

The list shows open deviations first, most severe first, then the oldest. Each row shows the description, any corrective action, who reported it and when, and how long it has been open. The record stays in the audit trail. You cannot delete a deviation to remove an uncomfortable event.

Use a deviation in addition to an issue override, not instead of it. The override explains why the gate allowed the issue. The deviation explains the process failure if there was one.

## Corrective action plan

Choose **Open** on a deviation to see its plan.

- **Owner**, **Finish by**, and **Root cause** describe the plan.
- **Tasks** give one step to one person with a due date. Finish or cancel each with a note.
- A deviation cannot be closed while a task is open.
- **Did it work?** is recorded after closing. If it did not work, the deviation opens again so you can plan something else.

A late task, a late deviation, or a late check raises an alert.

Open a deviation to add **Files**, such as photos or letters. Only people who manage deviations can read them. Files can be PDF, picture, Word, Excel, CSV, or text, up to 10 MB.

## Raised by the system

A deviation opened by a temperature excursion shows its context as **Temperature reading**, linking to Storage temperatures. Status reads in words (Open, Under review, Closed).

The **Context** column names the related record: the unit number, the patient and MRN, the accession, or the location and reading of a temperature excursion.

## Owner and due date

**Update** records who the deviation is **Assigned to** and when it is **Due**, as your quality unit sets it; nothing sets a due date by itself. The list shows *Assigned to … · due …*, marked **Overdue** once the date has passed while the deviation is not closed, and the home card Open deviations names how many are overdue. Both are audited with the rest of the update.

## Root cause and FDA reportability

**Update** also records the **root cause** and whether the deviation is **FDA reportable** as a biological product deviation report (BPDR, 21 CFR 606.171): *Not determined* (until someone decides), *Not reportable*, or *Reportable*, with the date it was reported to the FDA and the FDA report number. A report date is accepted only for a reportable deviation and not in the future. The list shows the root cause and the determination for each deviation. A **Major** or **Critical** deviation cannot be closed until its reportability is determined, Reportable or Not reportable (OCD-090): **Save** stays disabled for Closed and says why. A Minor deviation can close with *Not determined*.
