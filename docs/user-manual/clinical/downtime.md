---
slug: downtime
title: Downtime snapshot
order: 400
chapter: Supervision
summary: After the system returns, review interface errors, open issues, and retrospective crossmatches that still need to be entered from paper.
routes:
  - /downtime
  - /downtime/patients
---

![Downtime snapshot](figures/downtime.png)

**Downtime Snapshot** is the recovery checklist inside the application. It counts unresolved interface errors, failed instrument messages not yet replayed or resolved, outbound HL7 that is still pending, open issues, paper issues you have back-entered whose transfusion (and ward receipt) are still to be entered, results entered and waiting for verification (and how many must be verified before their specimen expires), reservations past their end time that still hold a unit, retrospective crossmatches that are due, and the status of the audit chain. You need audit read permission. The screen does not import paper forms and it does not scan them.

## Record the outage

**Outages**, at the top of Downtime Snapshot, keeps a record of each time the system was down, so nobody has to remember the window afterwards. You need the *issue.create* permission to see it and to record or end one.

- **Record an outage** takes the time it started, the time it ended (leave it blank while the system is still down), and what was down, for example "LIS upgrade" or "Network outage". You can record it as it starts, or afterwards from the paper log.
- While an outage is open it stands out at the top of the card. When the system is back, **End outage** closes it; the time defaults to now and you can change it.
- An outage left open shows as **Outage still open** on the home screen of everyone who issues and on the shift handoff, until someone ends it.
- An outage cannot start or end in the future, must end after it starts, and cannot overlap another outage. Only one can be open at a time.
- Each outage lists the paper issues back-entered with an issue time inside it, and how many of those still have their transfusion to enter (linked to **Issued units**).
- It also lists the **paper results entered**: hand-entered results whose time tested falls inside the outage (not invalidated or replaced), and how many still wait for verification (linked to **To verify**), so the paper log can be checked against what was entered.

Recording and ending an outage are written to the audit trail with who did it.

## Before an outage: print the patient summary

Open **Downtime patient summary** from the link on Downtime Snapshot (or go to /downtime/patients) before a planned outage, or as soon as an unplanned one starts, and keep the printout at the issue bench. You need the *issue.create* permission. It lists every patient the blood bank is working for now: anyone with a specimen that has not expired, a unit reserved, a unit issued and still out, or a massive transfusion protocol still active. For each patient it shows:

- name, MRN, and date of birth
- ABO/Rh on file, and **No second determination on file** when the second ABO/Rh that issue requires is missing
- **Under QC review** beside the ABO/Rh when it was tested with a reagent lot whose QC then failed and the result is not yet reviewed, naming the lot (*tested with ANTI-D lot AD-24092, whose QC failed; result not yet reviewed*)
- For an infant linked to its mother, **Maternal:** with her MRN and active antibodies, which may be present in the infant (*Mother MRN0028: anti-K*)
- active antibodies
- special requirements in effect, with informational notes below them
- **Massive transfusion protocol active** while one is open: its number, when it was called and by whom, and where (*MTP #1, called 2026-11-06 09:05 by Dr. Demo Trauma (Trauma Bay 1)*)
- prior transfusion reactions, newest first: type, severity, the date reported, and **investigation open** while the workup is not closed
- current specimens with their expiration
- reserved and issued units: unit number, product, ABO/Rh, unit expiration, and when the reservation ends
- blood orders still to prepare: order, priority, products, how many units are still needed, and the needed-by time (a patient whose only open work is such an order is on the sheet too)

**Print** records who printed it and which patients it carried in the audit trail before the print dialog opens.

For one patient, use **Print summary** in the chart header (for example before a planned outage, a procedure, or a transfer). It opens the same sheet for that patient only, even if nothing is current for them, and **Back to chart** returns you. The sheet is accurate only as of the time printed on it. It does not replace your facility's downtime procedure; check identity and unit labels at issue as usual.

## While the system is down

Downtime documentation is your facility's paper procedure. Capture the identifiers you will need to enter later: patient MRN and name, specimen accession and collection time, ABO and Rh, antibody screen, antibodies and special requirements, unit number or donation identification number, product, ABO and Rh, expiration, inspection, crossmatch or the emergency-release acknowledgment, and any transfusion or reaction. Number each form, and count how many you use.

## After the system returns

1. Confirm you are on the recovered database, not a partial copy.
2. Replay interface messages that failed, and watch for duplicates. A message that already filed must not be entered by hand as well.
3. Enter the paper record into the chart, the specimen, the result, and the issue screens. Use the same identity checks you use for any issue. The first electronic issue after downtime is not a shortcut. On the chart's issue form, set **Date/time of issue** to the time on the paper form; the form then asks for a **Late entry reason** (for example "Issued on paper during downtime"). The record keeps the paper time, the time you entered it, and your reason. The safety checks still run when you enter it.

   Enter issues, returns, and transfusions under [Enter downtime forms](downtime-forms), where a second person checks each one against the paper. Anyone who may issue can enter them. A unit or specimen that has expired since it was issued on paper is judged as of the paper time. A specimen marked Expired since then does not count by default: extend its expiration on the patient's chart first (OCD-091, revised 2026-12-20; Facility Policies › Result can let it count when it was acceptable at the paper time). Patient test results read on paper on such a specimen are entered on the Test worklist with the time tested and a reason. Enter the time on the paper record and the unit number as written on it; no scan is needed, because the bag is usually gone. A paper time outside every recorded outage needs a reason, which is kept on the issue and in the audit trail (OCD-081). Expiration is checked as of the paper time, so a unit or specimen that was in date then is accepted, and one that had already expired then is still refused. Every other check still runs, and warnings that applied at the paper time (for example a unit near expiry) still need an override. The issue is marked as a downtime back-entry. To record its ward receipt and transfusion afterwards, open **Entered from a paper form: no bag to scan** under the scan panel on Ward receipt or the transfusion desk and type the same unit number. Ward receipt also asks for the receipt time written on the paper record; it cannot be before the issue or in the future, and it is the time the receipt is recorded at. Until then, In transit shows the issue as **Back-enter receipt** rather than overdue. This works only for an issue entered as a downtime back-entry, and only with the same permission. It does not count as electronic identification, so a second verifier is still needed where your facility requires one.
4. Complete retrospective crossmatches for emergency issues that were documented on paper. Have a second person verify the results entered from paper (**Open To verify**), starting with those due before their specimen expires, and release or issue reservations that ended during the outage (**Open Ready to issue**).
5. Review overrides and interface errors before you call the recovery finished.

> Facility policy. The paper forms, the decision to transfuse during downtime, and the regulatory notice are your procedure. This screen only shows what is still open in the database.

## The downtime packet

The packet is a PDF with three parts: patients with a current specimen, an open order, or a reserved unit; units on the shelf, with who each held unit is for; and blank forms.

A new one is built every 12 hours, and **Build one now** makes one at once. The hours are in Facility Policy. The app keeps the last five.

> Copies in the app cannot be opened while it is down. Print one each shift, or ask your administrator to set `Downtime:PacketFolder` on the server so the newest is also saved as a file. Put that folder where you can reach it during an outage, and limit who can open it, because it holds patient information.

The packet shows the record at one moment. It does not replace any check in your downtime procedure.

## Enter the paper forms

[Enter downtime forms](downtime-forms) files what was done on paper, and shows which forms are missing, refused, or not checked yet.

## Antigen-negative requirements on the sheet

Special requirements on the downtime patient summary, and **Requires** on the antibody card, include the antigen-negative red cells the issue check asks for: one line for each clinically significant antibody on the patient's history, current or historical, for example "K-negative red cells (anti-K on file)". During downtime, select units to meet them.

The **ABO/Rh** column also names an ABO/Rh result that has been entered but not verified and disagrees with the type on file ("ABO/Rh discrepancy: ACC-DEMO-RCV1 reads A+, not yet verified, against O+ on file"): resolve it before relying on the type on file. A reservation whose end has passed reads **ended … (lapsed)**. A reserved unit whose ABO/Rh retype is not confirmed (still Received) reads **ABO/Rh retype not confirmed: retype before issue**: do not issue it on paper as routine stock. Order priorities read in words (for example *Emergency release*); a needed-by time is given in UTC, as it says.
