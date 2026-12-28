---
slug: alerts
title: Alerts
order: 35
chapter: Getting started
summary: The in-app alert inbox for excursions, expired units, minimum stock shortfalls, near-expiry units, and reagent QC work.
routes:
  - /alerts
---

**Alerts** collects conditions that need someone to look. The **Alerts** button in the top bar shows how many are open. It turns red when there is at least one and refreshes when you move between pages and every minute.

An alert's note shows its times in local time, as **Raised** does, even when the note was saved with UTC times.

Alerts come from 39 places:

- **Temperature excursion**: a storage reading outside the location range. Critical.
  When units are quarantined automatically after a long excursion, one alert per refrigerator, freezer or incubator says how many are still held there (*1 unit(s) still quarantined at FRIDGE-1*); a later quarantine in the same excursion updates that alert instead of raising another, and it closes once none is held.
- **Incompatible after release**: a retrospective crossmatch for a unit released as an emergency or under MTP came back incompatible. Critical. Tell the clinical team at once; the unit may already be transfusing. A critical deviation is opened for it too, and the alert gives its number.
- **Units expired**: the scheduled expiration sweep moved units to Expired. Remove them from storage: the alert opens **Discard expired**, where each unit is scanned and discarded. If any were reserved for patients, the alert is critical and names each unit and patient MRN (the first five, then how many more); those reservations have ended, so reserve replacement units. It then opens **Blood orders to prepare**, where those orders need units again.
- **Below minimum stock**: a product is under its minimum stock level.
- **Near expiry**: a unit is inside the near-expiry window. When the unit is reserved for a patient, the alert is a warning that names the patient: issue it first or reserve a replacement.
- **Reagent QC**: QC is overdue, failed (critical), or waiting for review. A failed reading still to review, after the lot's QC has passed again, is titled *Reagent QC unreviewed (failed): lot …*, so it is not grouped with the passing QC to review.
- **Transfusion not completed**: a transfusion was started at the bedside and not finished within the facility reminder hours. Warning. Ask the ward to document the stop.
- **Massive transfusion protocol still open**: a protocol is open with no unit issued under it for the facility reminder minutes (Facility Policies › *Massive transfusion protocol open reminder*, 240 by default, OCD-076). While it is open, massive-transfusion issue stays available for the patient: close it from the banner if the bleeding is controlled. The alert clears when it is closed or another unit is issued under it. A reminder only: nothing is closed for you.
- **Duplicate test ordered by the EHR**: an order received from the EHR repeats a test the patient already has open on another order. Warning. Nothing is blocked or cancelled, because a repeat can be intended (a second ABO/Rh, a new specimen after a rejection); open the order from the alert and cancel it if it was a mistake, since one result can serve the open order. The acknowledgment sent back to the EHR says the same.
- **Date of birth or sex changed by the EHR**: an ADT update (or an edit on the chart, with its reason) changed the date of birth or sex of a patient the blood bank holds. Warning. The date of birth is the second identifier on every tube label and at issue, so the alert names the patient's current tubes, labelled before the change: check each label against the chart before testing or issue, and recollect if they disagree. Nothing is changed or blocked.
- **Patient recorded as deceased by the EHR**: an ADT message recorded the patient's death (PID-30 Y, or a PID-29 date/time). Warning when units are still reserved for the patient, naming them so you can release them to stock if they are no longer needed; information when none is. The chart header shows **Deceased** with the time. Nothing is released or blocked by it.
- **Backup failed** and **Backup overdue**: the database backup did not succeed, or has not run within its schedule. Critical. Tell your system administrator.
- **Test overdue**: an ordered test is past its turnaround target. Critical for a rush order, otherwise a warning.
- **Critical result not called**: a result on the critical list has no recorded call. Critical.
- **Reference lab report overdue**: a sample sent out has passed its report due time.
- **Cooler overdue**: a cooler of issued units is past its receipt time. Critical. Find the cooler and record what happened to the units.
- **Blood pickup late**: a pickup request has passed the time the blood was needed.
- **Derivative low**: a derivative product is under its minimum on hand.
- **Corrective action overdue**: a deviation, one of its tasks, or its effectiveness check is past due.
- **Equipment check due**: a check on a piece of equipment is due or past due.
- **Competency due**: a person's competency is due soon or has passed its date.
- **Scheduled report failed**: the last scheduled run of a report did not finish.
- **Interface stopped**: an HL7 interface looks stopped or has messages waiting too long.
- **Staff task late**: a task given to someone is past its due time. Information.
- **Audit trail check failed**: the audit trail did not match its own chain. Critical. Tell your system administrator.
- **Specimen about to expire**: a specimen with open orders is close to its expiry.
- **Unit hold ending**: a reserved unit is near the end of its hold (information) or past it (warning).
- **Supply low**: a supply item is at or under its reorder point.
- **Standing order to check**: a standing order made a draft that needs checking, signing, and submitting. Information.
- **Procedure review overdue**: a written procedure is past its review date.
- **Procedure not signed**: not everyone who must read a procedure has signed it. Information.
- **Proficiency survey due**: a survey is due soon, or past due (critical).
- **Inspection overdue**: an inspection form is past its next date.
- **Quality target missed**: a quality indicator missed its target last month.
- **Change waiting for approval**: a settings change is held until a second person approves it. Information.
- **Access review due**: the review of who has access is overdue.
- **Access key ending**: an access key is close to its last day, or past it (critical).
- **Restore test failed**: a backup could not be restored. Critical. Tell your system administrator.

Three or more open alerts of one kind and severity raised together (for example seven reagent lots overdue for QC, or eight units near expiry) are shown as one row naming each lot or unit, each linked. **Acknowledge all** acknowledges every alert in the row with the note you type, each recorded with your name as if acknowledged alone; if one cannot be acknowledged the page names it. **Show each** lists them one per row. Critical alerts are always listed one per row.

Below minimum stock, near expiry, reagent QC, transfusion not completed, and backup overdue alerts close on their own once the condition clears, as does every alert listed above from test overdue on. While the condition holds, the alert keeps saying what is true now: a below minimum stock alert names what is on order, and drops from a warning to information when orders that are still on time cover the shortage; it becomes a warning again if such an order is late. It stays one alert with its first raised time, and an acknowledgement stands, unless the condition becomes more severe: an alert you acknowledged as information comes back open as a warning (a new alert, raised now), and the one you acknowledged is closed with your acknowledgement kept. The system checks every five minutes by default. The alert raised when units are quarantined automatically after an excursion (*30 unit(s) quarantined at FRIDGE-1*) is rechecked too: it says how many units at that location are still held for the excursion (*1 unit(s) still quarantined at FRIDGE-1*) and closes once none is. So is the expiry sweep's alert (*8 unit(s) expired … Remove them from storage*): once some of those units have been discarded or otherwise dealt with it reads *2 of 8 expired unit(s) still to remove*, and it closes when none of them is still marked Expired. Other temperature excursion, incompatible after release, and backup failed alerts stay open until someone acknowledges them.

When more than one kind is open, the buttons above the list show one kind at a time, with a count each, most severe first. Under each raised time, **open** says how long the alert has waited.

**Acknowledge** records your name, the time, and an optional note, and moves the alert to the closed list. It does not change the unit, deviation, or QC row. Open the alert's link to do the work. An acknowledged condition alert is not raised again while the condition lasts.

Alerts appear in the app only. Nothing is emailed or texted.
