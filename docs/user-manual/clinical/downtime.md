---
slug: downtime
title: Downtime snapshot
order: 400
chapter: Supervision
summary: After the system returns, review interface errors, open issues, and retrospective crossmatches that still need to be entered from paper.
routes:
  - /downtime
---

![Downtime snapshot](figures/downtime.png)

**Downtime Snapshot** is the recovery checklist inside the application. It counts unresolved interface errors, outbound HL7 that is still pending, open issues, retrospective crossmatches that are due, and the status of the audit chain. You need audit read permission. The screen does not import paper forms and it does not scan them.

## While the system is down

Downtime documentation is your facility's paper procedure. Capture the identifiers you will need to enter later: patient MRN and name, specimen accession and collection time, ABO and Rh, antibody screen, antibodies and special requirements, unit number or donation identification number, product, ABO and Rh, expiration, inspection, crossmatch or the emergency-release acknowledgment, and any transfusion or reaction. Number each form, and count how many you use.

## After the system returns

1. Confirm you are on the recovered database, not a partial copy.
2. Replay interface messages that failed, and watch for duplicates. A message that already filed must not be entered by hand as well.
3. Enter specimens and results in their usual screens. Then enter issues, returns, and transfusions under [Enter downtime forms](downtime-forms).
4. Complete retrospective crossmatches for emergency issues that were documented on paper.
5. Review overrides and interface errors before you call the recovery finished.

> Facility policy. The paper forms, the decision to transfuse during downtime, and the regulatory notice are your procedure. This screen only shows what is still open in the database.

## The downtime packet

The packet is a PDF with three parts: patients with a current specimen, an open order, or a reserved unit; units on the shelf, with who each held unit is for; and blank forms.

A new one is built every 12 hours, and **Build one now** makes one at once. The hours are in Facility Policy. The app keeps the last five.

> Copies in the app cannot be opened while it is down. Print one each shift, or ask your administrator to set `Downtime:PacketFolder` on the server so the newest is also saved as a file. Put that folder where you can reach it during an outage, and limit who can open it, because it holds patient information.

The packet shows the record at one moment. It does not replace any check in your downtime procedure.

## Enter the paper forms

[Enter downtime forms](downtime-forms) files what was done on paper, and shows which forms are missing, refused, or not checked yet.
