---
slug: patient-chart
title: The patient chart
order: 60
chapter: Patients and orders
summary: The chart is the hub for identity, blood type, antibodies, special requirements, and every later step of the workup.
routes:
  - /patients/{id}
---

![Patient chart overview](figures/patient-overview.png)

Open a patient from **Patients**. The overview is the default tab. The ribbon across the chart shows where this patient is in the transfusion workflow and jumps to the tab for that step.

## What the overview shows

The header shows the current name, MRN, date of birth, and sex. Below that, the overview summarizes the facts the rest of the system will enforce:

- Current ABO and Rh, and whether history disagrees with it.
- Antibody history, including antibodies that are no longer detectable. A deactivated antibody still counts as history.
- Special requirements that are still active.
- Whether electronic crossmatch can be considered. Eligibility is calculated. It is not a checkbox you tick.

Use the tabs for the detail: Visits, Orders, Specimens, Tests, Test History, DAT / Elution, Products, Product History, and Timeline. Most tabs have their own topic in this guide.

**Timeline** lists everything recorded for the patient, newest first: orders, specimens, results, products, reactions, and changes to blood type, antibodies, and requirements. Use the buttons to show one kind or only flagged entries.

## Transplant patients

Record a transplant on the overview with the recipient and donor ABO/Rh and the phase. You choose the phase; the system never changes it.

- **Before transplant:** products must suit the recipient type.
- **Transition:** products must suit both types.
- **Donor type established:** products must suit the donor type.

A product that does not suit the phase stops allocation and issue until an authorized person overrides it with a reason. The usual ABO and Rh stops against the current type still apply. Choose **End phase checks** when they are no longer needed.

## Antibody card

**Antibody card** opens a letter with a wallet card for the patient. It lists identified antibodies, including past ones, and active requirements. Suspected antibodies are left out. Write in your blood bank's phone number before you hand it over.

## Changing identity

Update demographics from the chart when your permission allows it. A name change asks for a reason. The previous name stays on the chart as an alias so old paperwork still finds the patient.

Merging is for a confirmed duplicate. It requires supervisor permission. You merge into the surviving chart. **Compare records** shows both records side by side, what will move, and anything that stops the merge, before you can confirm. The losing MRN remains as a pointer and cannot be used for new work. Unmerge is available only when nothing has been recorded on the surviving chart because of the merge. If orders, results, or issues exist after the merge, do not unmerge. Correct the clinical record instead, and record a deviation if the merge was wrong.

> Hard stop. Work entered on a merged-away MRN is rejected. Reprint labels and requisitions so the surviving MRN is what the bench and the ward scan.

## Special requirements

Active special requirements (irradiated, antigen-negative, and the others your laboratory defined) are enforced when a unit is selected and issued. An end-dated requirement is inactive. Adding or ending one is audited. The catalog of requirement types is maintained in Administration.

## Notes and files

**Pin a note** puts a short message at the top of the chart for everyone who opens it, such as "Call the ward before issue". Set a last day, or choose **Take down** when it no longer applies. No safety check reads a note, so record antibodies, special requirements, and other clinical facts in their own places.

The same button is on a unit's page. On the **Orders** tab, choose **Notes** under an order.

**Files** on the Overview tab keeps outside reports and letters with the chart: PDF, PNG, JPG, Word, Excel, CSV, or text, up to 10 MB each. Opening a file is written to the audit trail. **Remove** needs a reason and hides the file; it is not erased. When two charts are merged, notes and files move with the patient.

## Red cell genotype

On the Overview tab, choose **Enter a report** and add each antigen the report predicts. A second person with permission to record immunohematology then accepts or rejects it.

Accepting adds only antigens the chart does not have yet, with the method **Genotype**. If the chart already says the opposite, it is left as it is and named in the review note, so that a person settles it.
