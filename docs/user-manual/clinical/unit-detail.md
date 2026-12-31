---
slug: unit-detail
title: The unit chart
order: 230
chapter: Inventory
summary: Open one unit to see status, attributes, history, retype, and the actions that status allows.
routes:
  - /inventory/units/{unitId}
  - /inventory/units/{unitId}?tab=actions
  - /inventory/units/{unitId}?tab=attributes
  - /inventory/units/{unitId}?tab=history
  - /inventory/units/{unitId}?tab=retype
---

![Unit chart](figures/unit-detail.png)

**Location** is where the unit is stored. A unit that has left the blood bank (issued, transfusing, transfused, shipped out, returned to the supplier, discarded, missing, or used in a modification) reads *Not in storage (issued) · last stored at …*, so the last shelf is not taken for where the bag is now; for an issued unit, the issue line above gives where it went. Inventory lists units the same way.

Open a unit from Inventory, from a delivery, or from a patient's product row. The header shows the facility unit number, product, ABO and Rh, expiration, and status.

## Where the unit is

The strip under the unit number shows the steps from expected to final disposition, with the present one marked, and says what usually comes next. A unit set aside, such as one in quarantine, is off that path and its status says why.

## Tabs

**Overview** shows where the unit is, why it is quarantined or on hold if it is, and the receipt inspection (appearance, temperature, visual notes).

**Actions** are the moves that are legal from the current status: quarantine, hold, release, transfer to another location, allocate to a patient order, discard, return to the supplier, or mark missing or damaged. Each action asks for the reason the rule requires. **Unit located** asks where and how the missing unit was found, and **Inspect into quarantine** asks what the inspection of a damaged unit showed; the note is kept with the earlier missing or damaged reason, and the unit goes to quarantine for review. Discard and some releases need a higher permission than everyday receive and transfer. If the button is disabled, you either lack the permission or the unit status does not allow the move. For an issued unit, **Change status** offers Available only when the unit is still inside the facility return window, or is stored in a location exempt from it; otherwise it offers Quarantine. An issued unit that never reached the ward (for example missing from its cooler when the cooler was checked) can be marked missing too, with a reason: it then leaves In transit and the overdue final-disposition board, and waits on the supervisor queue as a missing unit.

**Discard** asks for a coded reason from the list an administrator keeps in Admin › Discard Reasons, plus an optional comment. A code marked comment required, such as Other, needs the comment before Discard is enabled. The unit stores the code, and the **Wastage by product and reason** report counts discards by month, product, and code.

**Issued to.** When the unit is out of the bank, a banner names the patient, the destination, when and by whom it was issued, the cooler, and where it stands: in transit, received on the ward, or transfusing. It offers the next step: **Receive on ward**, **Start / document transfusion**, or **Complete transfusion**, and **Return** until the transfusion starts. Each opens Issue & Transfuse on that unit.

**Reserved for.** When the unit is reserved for a patient, a banner under the header names the patient and the crossmatch. **Issue** opens the Issue form with the unit and patient filled, so a scan in the search bar can go straight to issuing. When routine issue is not yet possible, the banner says why (for example a second ABO/Rh or a crossmatch) and links to Ready to issue.

**Lookback open.** When a recipient lookback notification for the unit's donation (its DIN) is still Pending or Attempted, a banner says so and how many are open, so the unit is checked under your lookback procedure before it is retyped, released or issued. **Open the DIN lookback** opens Lookback / Trace on that donation. The banner needs lookback access; nothing is blocked.

**Attributes** lists antigens and modifications (irradiated, leukoreduced, and the others recorded on the unit). Antigen typing you performed is recorded with [Unit antigen typing](unit-antigen-typing) or on the retype tab.

**Unit tests** on the same tab records tests done on the unit after it arrived, such as CMV or HbS. Enter the test code and Negative or Positive. The latest result for each test is the unit's result. A patient requirement for CMV- or HbS-negative units is met by a Negative here or by the product code, so a later Positive takes the unit out of selection for that patient. Changing a recorded result keeps the earlier one, shown as Corrected, and asks for the reason. Recording the same result again is refused.

**History** is the status log. It is append-only. You cannot delete a prior status to tidy the story. Each reservation reads "Reserved for {patient} · {what became of it}": still reserved, issued, released with the reason, or ended when the unit expired.

**Retype** records the front type. The form starts with nothing chosen: the interpreted ABO and Rh(D) are not copied from the label you are confirming, and every reading is blank until you choose the reaction you read. Recording with a reading or the type missing is refused and names what is missing. A mismatch quarantines the unit. Do not release a mismatch from this tab. Release, if your medical director allows it at all, is a quarantine-release on the supervisor queue with the second verifier.

## Allocate

Allocation from the unit asks for the patient order. The order must be an open product order for a patient who may receive this unit. Autologous and directed units only allocate to the intended patient. The screen warns when the unit is not typed for an antigen the patient must avoid, and when a red cell has not been retyped.

Printing a component label is available from the unit when you have print permission. Reprinting asks for a reason.
