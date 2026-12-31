---
slug: patient-chart
title: The patient chart
order: 60
chapter: Patients and orders
summary: The chart is the hub for identity, blood type, antibodies, special requirements, and every later step of the workup.
routes:
  - /patients/{id}
  - /patients/{id}/antibody-card
---

![Patient chart overview](figures/patient-overview.png)

Open a patient from **Patients**. The overview is the default tab. The ribbon across the chart shows where this patient is in the transfusion workflow and jumps to the tab for that step.

## What the overview shows

The header shows the current name, MRN, date of birth, and sex, and the current visit: its number (open it for that visit's orders), patient type, location, and attending. When more than one visit is open it says so ("+1 more open"), so check which visit the work belongs to; "No open visit" means the patient has none. Below that, the overview summarizes the facts the rest of the system will enforce:

**Lookback.** If you work lookback (permission *lookback.manage*) and the patient received a unit from a recalled donation whose recipient notification is still open (pending or attempted), the header says so: each unit, its donation identification number and the notification's status, with a link to Lookback to record the notification. It goes away once the notification is completed or marked not applicable.

- Current ABO and Rh, and whether history disagrees with it. A supervisor can record a type by hand with a reason; ABO and Rh(D) start at **— Select —** and must be chosen. Say where it came from: **Previous blood bank system** or **Documented outside source** (name the record or report), or **Not documented**. Only a documented type counts as one of the two ABO/Rh determinations needed for red-cell issue; an undocumented one is recorded but does not count. The blood type history says where each type came from and who recorded it, crosses out a retired type (its result was invalidated or corrected) with the reason, and marks a type that does not count as a determination.
- **Under QC review** under the blood type when the patient's ABO/Rh was tested with a reagent lot whose QC later failed and the result is not yet reviewed (it names the lot). Review it on Reagent QC before relying on the type; the mark goes once it is reviewed. It changes no gate.
- Antibody history, including antibodies that are no longer detectable. A deactivated antibody still counts as history. The warning at the top of the chart names each one, marks one no longer detectable as "historical / currently undetectable", and one known only from another hospital's report as "reported by" that facility with the date identified, and whether it is "not yet confirmed here" or "confirmed here". The **Source** column says where each came from: **Outside report** with the facility and date for an antibody another hospital reported, or recorded or identified here. To record an outside report (an antibody card, a transfer letter), choose the antibody under **Add antibody**, fill **Reported by another facility** and, if known, **Identified there on**. Then say how the report is documented (OCD-073):
  - **A copy kept** (a card or letter): say what the copy is and where it is kept.
  - **A phone report**: record who called (name, role and number). The chart records you as the person who took it.

  The antibody can't be added without this. An outside report counts for product selection at once, like any other antibody, and shows **Not yet confirmed here** until this laboratory confirms it. When your own testing confirms it, use **Confirm** on its row and name the testing (for example the panel or the antibody ID workup). The row then says who confirmed it and when, and the chart warning reads "confirmed here". Confirming is audited and needs *immuno.record*. An antibody identification workup here that identifies the same antibody confirms it for you: when the reviewed workup is completed, the outside report reads "Identified on antibody-identification workup #n, accepted on review", with no second history row.
- Special requirements that are still active.
- Whether electronic crossmatch can be considered. Eligibility is calculated. It is not a checkbox you tick. When your facility has electronic crossmatch switched off, the header shows "Off at this facility" (hover for the reason) and no warning, because it is off for every patient; when it is on, a patient who is not eligible gets a warning with the reason. The Overview lists every criterion either way; while electronic crossmatch is off at the facility the list is folded under **Show the checklist**, since every patient fails its first item.

Use the tabs for the detail: Visits, Orders, Specimens, Tests, Test History, DAT / Elution, Care, RhIG, Products, and Product History. The [Timeline](patient-timeline) tab lists everything recorded for the patient. Each tab has its own topic in this guide. On Tests, a result waiting for verification whose specimen expires soon shows **Verify before** and the time, as on the test worklist.

> Reaction under investigation. While a transfusion reaction investigation for the patient is open or under review, the chart header says so in red on every tab, including the one units are issued from, with the investigation number and when it was reported: issuing or starting another unit needs an override with the reason and who authorized it, reviewed by a supervisor (OCD-078). Once it is closed the header says only that the patient has a recorded transfusion reaction.

> No current specimen. When the patient has no accepted specimen, or the current one has expired, the header says so in red: the issue gate reads that specimen. If a newer tube has already been drawn and is on its way, or received and waiting to be accepted, the warning names it and links to Pending specimens: receive or accept that tube rather than drawing again. It becomes the current specimen once it is accepted.

## Transplant patients

Record a transplant on the overview with the recipient and donor ABO/Rh and the phase. You choose the phase; the system never changes it.

- **Before transplant:** products must suit the recipient type.
- **Transition:** products must suit both types.
- **Donor type established:** products must suit the donor type.

A product that does not suit the phase stops allocation and issue until an authorized person overrides it with a reason. The usual ABO and Rh stops against the current type still apply. Choose **End phase checks** when they are no longer needed.

## Mother and infant

On a newborn's chart (under one year old) with no mother linked, the header says *No mother linked: her ABO/Rh and antibodies are not shown for this infant.*, for everyone who reads the chart. **Link mother** opens a patient picker: search by name or MRN and choose her (*Gravid, Elena (MRN0007) · Inpatient · L&D 2 · no type on file*), then **Link** (you need patient registration permission). The picker lists female patients, and those with sex unknown, born before the infant and not merged into another chart; it suggests no one, you choose. The infant's chart then shows **Mother** with her ABO/Rh and antibodies, and a note when she has antibodies on record, since maternal antibodies can be present in the infant's blood. The mother's chart lists her linked **Infants** with their birth dates and types, which helps with her RhIG decision. The mother must be another chart, born before the infant. **Remove link** asks why (for example, linked to the wrong chart); the earlier link stays in the audit trail. If the mother's chart is merged into another, her infants are linked to the surviving chart. When the EHR sends the mother's MRN with a newborn's registration, the charts are linked for you. The link is information only: it changes no testing or product rule. Neonatal policies are your medical director's (OCD-074).

When a pregnancy or a transfusion within your facility's look-back period puts the patient's new specimens on the shorter alloimmunization-risk window, the header says so for everyone who reads the chart, with the facility's look-back and hours: *Transfused 2026-11-06 (within 90 days): new specimens expire 72 h after collection.*, or *Recent pregnancy 2026-10-07 …*, or both. The pregnancy date itself is recorded on the Overview tab.

While the patient has a massive transfusion protocol open, the header says so in red, for everyone: *Massive transfusion protocol #1 active: called 2026-11-06 09:05 by Dr. Demo Trauma, open 13 d.*, with **Open Issue & Transfuse**, where units are issued under it and it is closed.

When the mother has a clinically significant antibody (one the antigen catalog marks clinically significant) and the infant has no antigen-negative requirement for it yet, and no such antibody of their own, the note offers **Add K-negative requirement** (one button per antigen; you need permission to record immunohematology). It adds an antigen-negative special requirement to the infant, with the reason *Maternal anti-K (mother MRN …)*, enforced at unit selection and issue like any other; end it under Special requirements when it no longer applies. The note confirms it was added; if units are already reserved for the infant that do not meet it, Special requirements names them, as when a requirement is added there. Nothing is added unless you choose it. Demo: DEMO-MATAB, Baby Boy Lena (MRN0029), whose mother MRN0028 has anti-K.

> Demo data. In a development database, MRN0027 (newborn) is linked to the RhIG demo mother MRN0025.

## Antibody card

**Antibody card** in the chart header shows a wallet-size card for the patient to carry: name, date of birth, MRN, blood type, the active antibodies (one known only from another facility's report says "reported by" that facility); when the ABO/Rh is under QC review (see the blood type above) the page says so before you print, without stopping you, and the special requirements in effect, with the instruction to show it to the blood bank before any transfusion. **Print card** prints it; the print is recorded in the audit trail with what the card carried. A patient with no antibody and no special requirement on file has nothing to carry, so no card is printed. The card does not replace a pretransfusion sample.

## Changing identity

Update demographics from the chart when your permission allows it. Race and ethnicity are chosen from the lists on the edit form, or left *Not recorded*; they usually arrive from the EHR by ADT and go back on results, charges, and dispense messages. A name change asks for a reason. The previous name stays on the chart as an alias so old paperwork still finds the patient.

Merging is for a confirmed duplicate. It requires supervisor permission. You merge into the surviving chart. **Compare records** shows both records side by side, what will move, and anything that stops the merge, before you can confirm. The losing MRN remains as a pointer and cannot be used for new work. Unmerge is available only when nothing has been recorded on the surviving chart because of the merge. If orders, results, or issues exist after the merge, do not unmerge. Correct the clinical record instead, and record a deviation if the merge was wrong.

The merge moves the duplicate chart's records to the surviving chart: visits, orders, specimens, results, types and antibodies, requirements, reservations, issues and transfusions, reaction investigations, RhIG evaluations, and also its lookback recipient notifications, massive transfusion activations and special-order lines on supplier orders. Undoing the merge moves each back unless it has changed since. A patient has one active massive transfusion protocol, so a merge is refused while both charts have one active: close the one opened on the duplicate chart first.

> Hard stop. Work entered on a merged-away MRN is rejected. Reprint labels and requisitions so the surviving MRN is what the bench and the ward scan.

## Special requirements

Choose a requirement from the list, grouped by table: unit typings, unit modifications, informational, and issue procedures. Typings and modifications name the unit category they apply to, for example "Irradiated red cells – RBC". Give a **start date** (today unless you change it) and, if it is temporary, an **end date**. The requirement applies from the start of the start date and no longer applies on and after the end date. Dates are facility days, and the end date must come after the start. Typings and modifications are enforced for units of their category when a unit is selected and issued. Informational requirements are not enforced: each one shows as a blue banner at the top of the chart and on the issue desk. **End date** on an active requirement ends it now, with a reason. Adding or ending one is audited. A requirement added from a reaction investigation shows which investigation it came from. The catalog of requirement types is maintained in Administration.

## After a merge

When a merge succeeds the merge panel closes and the chart says "Duplicate merged into this patient"; the duplicate's MRN is kept on the chart as a prior MRN.

## Possible duplicate chart

When another chart may be the same person (the same name and date of birth, or the same identifier from another system), the chart says so at the top, links to it, and gives the blood bank history it holds (type and antibodies). If they are the same person, merge the charts before testing or issue so the history is in one place; if not, dismiss the pair on Possible duplicates and the warning goes.

**The antibody card names the blood bank.** The card prints the blood bank's name and telephone, so another hospital knows whom to call to confirm the history. They come from the server settings *Facility:Name* and *Facility:Phone*; while either is missing, the screen says so above the card (the warning is not printed).

## Who this is, always in view

When you scroll down the chart, a narrow band stays at the top with the name, MRN, birth date, blood type, and antibodies. Notices are together under the heading, the most serious first.

## Notes and files

**Pin a note** puts a short message at the top of the chart for everyone who opens it, such as "Call the ward before issue". Set a last day, or choose **Take down** when it no longer applies. No safety check reads a note, so record antibodies, special requirements, and other clinical facts in their own places.

The same button is on a unit's page. On the **Orders** tab, choose **Notes** under an order.

**Files** on the Overview tab keeps outside reports and letters with the chart: PDF, PNG, JPG, Word, Excel, CSV, or text, up to 10 MB each. Opening a file is written to the audit trail. **Remove** needs a reason and hides the file; it is not erased. When two charts are merged, notes and files move with the patient.

## Red cell genotype

On the Overview tab, choose **Enter a report** and add each antigen the report predicts. A second person with permission to record immunohematology then accepts or rejects it.

Accepting adds only antigens the chart does not have yet, with the method **Genotype**. If the chart already says the opposite, it is left as it is and named in the review note, so that a person settles it.
