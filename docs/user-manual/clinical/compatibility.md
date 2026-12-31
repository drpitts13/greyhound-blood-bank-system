---
slug: compatibility
title: Compatibility testing
order: 250
chapter: Compatibility and issue
summary: Record a serologic or electronic crossmatch and reserve the unit to the patient.
routes:
  - /compatibility
---

![Compatibility testing](figures/compatibility.png)

**Compatibility Testing** is the desk for crossmatch and reservation when you are not already on the patient's Products tab. Identify the patient by MRN or name and the specimen by accession. The specimen must be current and must belong to that patient.

## Record the crossmatch

Choose the unit and the method. Expired specimens are not offered. To crossmatch on an expired specimen, first extend its expiration on the chart's Specimens tab (**Extend**, with the medical director's approval), accept it again, and come back. A crossmatch on an expired specimen is refused with the specimen named and the same next step. Until **Record crossmatch** can be used, the note beside it says what is still to choose (*Choose a specimen and a unit first.*). When the patient's specimens are all expired, it names the latest and when it expired, says to extend it on the chart or collect a new one, and offers **Extend on chart · Specimens**. A facility can turn on *Retrospective crossmatch on the expired pre-transfusion specimen* (Facility Policies › Compatibility, off by default). Then the retrospective crossmatch after emergency release also offers the expired pre-transfusion specimen. The form asks for the exception reason and who authorized it, records the crossmatch, and sends the exception to supervisor review. A specimen collected after the unit was issued is still refused. When a reserved unit's crossmatch has expired, its row on the Products tab reads **Crossmatch expired** and offers **Crossmatch** again.

**Serologic** crossmatch asks for the crossmatch test and the reactions (the phases your test definition includes). Record what you saw. The result starts at **— Select —**, never Compatible, and a positive counted reaction (check cells aside) cannot be saved as Compatible. Incompatible is a result you can record. It does not become compatible because the patient is urgent.

**Electronic** crossmatch is available only when all of the following are true:

- Facility policy has electronic crossmatch turned on. It is off until an administrator enables it; while it is off, **Method** shows *Electronic (off at this facility)* and it cannot be chosen.
- The patient has a current ABO and Rh and a negative antibody screen that meets the visit, specimen, and test minimums in Crossmatch Settings.
- The specimen you crossmatch against is accepted, in date, and has its own verified negative antibody screen.
- The patient has no antibody history of any kind. A deactivated antibody and an antibody marked currently undetectable still count.
- No antibody-identification workup is open.

If you opened the screen and someone else posted an antibody before you saved, the electronic crossmatch is refused. Record a serologic crossmatch instead.

> Hard stop. Electronic crossmatch is refused when policy disables it, when any antibody history exists, or when an identification workup is open.

### Patient and unit side by side

The patient and the unit are shown next to each other above the form, so you can compare blood type and antibodies with the unit. This only shows what is on file. The system still makes its own checks when you save.

## Reserve the unit

After a compatible crossmatch, allocate the unit to the patient's product order. Allocation warns when the unit is not antigen-negative for a requirement the patient has, and when a red cell has not been retyped. Those warnings are there so you pick a different unit before issue, not so you can click past them without reading them. For a patient with no ABO/Rh on file (a newborn or a new admission not yet typed), only group O red cells or whole blood and group AB or A plasma can be reserved; another group of red cells or plasma is refused (*The patient has no ABO/Rh on file, so only group AB or A plasma can be reserved. This unit is group B.*) until the patient's type is recorded. Platelets and other components are not affected. For such a patient the unit picker offers just those units, each marked *Suits any recipient (patient not typed)*, and the note above it says the patient has no ABO/Rh on file (before, the picker fell back to every unit in stock). A unit still reserved for another patient is never offered, even if its status reads Available; the patient it is reserved for still sees it.

The note above the unit picker counts the units compatible with the patient's type, special requirements and antibodies, by product. Units that match the type and requirements but are not confirmed antigen-negative for an antibody the patient has (not tested, or antigen-positive) are counted apart, for example *6 more match the type and special requirements but are not confirmed antigen-negative for the patient's antibodies (not tested): 6 Red Blood Cells, Leukoreduced*: type them first, or reserve one only with an authorized override. The Record crossmatch picker offers the reserved units and the units in stock of a compatible type, tested or not, since a crossmatch is how an untested unit is checked.

When you choose the patient, their special requirements appear above the form: requirements in effect as a warning, informational notes below it. A unit that does not meet a requirement (for example a group A red cell for "Group O red cells only", or a unit that is not irradiated) is refused when you reserve it, the same as on the chart and at issue. Choose a unit that meets them. Once the patient is chosen, the unit list offers only units compatible with their type, special requirements, and antibodies, and says how many there are; **Show all available units** lists the rest (Reserve still checks whichever you pick). If the patient has no current ABO/Rh, every available unit is shown and the reason is given. **Record crossmatch** works the same way: once the patient is chosen, its unit list offers the units already reserved for them and the compatible units in stock, says how many of each, and **Show all units** lists the rest. A retrospective crossmatch opened from the issuing board keeps every unit, because its unit was already issued. Opened from a patient's chart, the cursor is already in the crossmatch **Unit number**, so the unit can be scanned straight away.

An emergency or massive-transfusion issue that still needs a retrospective crossmatch can open this screen with the patient and unit already filled in. Record the crossmatch against the specimen you actually tested. The retrospective queue on the issue desk clears only when that crossmatch is filed. An incompatible result shows a warning on this screen, raises a critical alert, and opens a critical deviation, because the unit may already be at the bedside or transfused.

Crossmatch from the chart uses the same rules in a dialog. See [Products on the chart](patient-products).

## Which units are offered

Above the unit box, the note counts the available units compatible with the patient's type, special requirements and antibodies, by product, for example "6 available units are compatible …: 6 Fresh Frozen Plasma". When no red cell is listed, none in stock meets the patient's requirements: order one from the supplier. Each unit in the list shows its product.

## Crossmatching a unit reserved here

A unit reserved on this page is not on a blood order. When its crossmatch is recorded with cell reactions, it joins the patient's open blood order if there is exactly one. With none, order the units on the chart (Orders) first; with several, reserve the unit from the order it is for (chart › Products). The reservation names the unit by its number.

**Reserve unit** links the reservation to the patient's open order for that product (the order with an active line for it), as the chart's Allocate does, so cancelling that order sees the reserved unit.
