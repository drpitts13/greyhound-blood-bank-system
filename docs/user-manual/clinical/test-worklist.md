---
slug: test-worklist
title: Test worklist
order: 150
chapter: Testing
summary: Work pending specimens and results in priority order, and verify, correct, or hold them under the result rules.
routes:
  - /test-worklist
---

![Test worklist](figures/test-worklist.png)

The **Test Worklist** is the bench queue for specimens and results. It opens when you have permission to enter results. Rows are ordered so STAT and ASAP work is visible, and blocked rows stay visible with the reason rather than disappearing. When the facility sets a *STAT test turnaround target* (Facility Policies), a rush test not yet verified that has waited longer than the target since it was ordered shows a red **Past the 60 min target: waiting 2 h 15 min** badge under its priority and comes first, the longest waiting first; otherwise each row says how long it has waited since it was ordered (*waiting 10 d*); the **Pending tests** card on the home page counts them. While no target is set, the Pending tests list says so when rush tests are listed (*4 rush tests are listed, and none is marked past a turnaround target: the STAT test turnaround target is not set …*), so check each one's wait yourself. A result waiting for verification whose specimen expires within the facility near-expiry window comes next, with a **Verify before** time: after the specimen expires that result can no longer be verified. The supervisor queue lists those first among results to verify.

## Specimens on the worklist

The specimen side lists collected specimens waiting to be received and received specimens waiting to be accepted. Receive, then accept, before you result. Opening Specimens (from its tab or the home card) puts the cursor in the scan field, and so does choosing Receive or Accept, so the next tube can be scanned straight away. When you reject a tube, the list says the patient needs a new specimen and offers **Collect a new specimen**, which opens that patient's accession form. Choosing **Reject** puts the cursor on the rejection reason. In a development database, ACC-DEMO-RCV1 (Demo-Multi, Riley) is a tube waiting for receipt. To receive, scan the tube into **Scan tube to receive**: the scan picks the specimen by its accession or label barcode, so the tube in hand is the one received, and the field clears for the next tube. A tube that is not on the list, or is already received, is refused with its accession named. Typing in the field filters the list; Receive on a row still works, unless your facility has turned on *Receive specimens by scan only* (Facility Policies). Then rows say **Scan to receive** and a receipt from a row is refused, so every tube is received by scanning it. To accept received tubes by scan, choose **Accept** next to the field (the label changes to "Scan tube to accept"); switch back to **Receive** when you are done. Each row shows how long the tube took from draw to receipt, or how long it has been waiting since draw. Reject from here when the specimen cannot be tested. A tube that expired while waiting says **Expired: reject it** in place of Receive or Accept, because it can no longer be received or accepted; reject it and request a new specimen. The patient's chart updates with the same status.

## Enter a result

When your facility blocks patient resulting while reagent QC is open, and daily QC is overdue, failed, or not yet reviewed, a red notice at the top of the worklist says so and lists each open item. **Open Reagent QC** takes you to the QC page. Results cannot be saved until it clears, so deal with the QC first instead of keying results that will be refused.

Open the row, enter the values the test definition asks for, and save. From the keyboard, press **J** for the next test and **K** for the previous one (outside a text field): the row opens with the cursor in its first result field. A key never saves or verifies; that stays a click. Entry and verification are separate steps. You can enter a result you cannot verify. Another qualified person verifies it. A row whose result is already entered and waiting says **Verify**, whether a colleague, an instrument, or the interface entered it; open it and verify the value without re-keying it. The prompt says where the value came from. **To verify** above the list shows only the rows you can verify now; your own ABO/Rh entries are left out because someone else verifies them. **All** shows the whole list again.

**Verify several results at once** opens [Batch results](batch-results), where one person can verify any results that are waiting and that someone else entered. Each is checked exactly as a single verification would check it. **Recollect** appears when lines wait for a new specimen because their tube was rejected or cancelled; it lists just those, each with **Accession**. **No specimen** appears when ordered lines have no tube yet; it lists them STAT and urgent first, then oldest first, so you can call for the draw or accession the tube.

**Scan a tube to work its tests** (its label barcode or its accession number) shows only the tests on the tube in your hand and opens the first one that can take a result; save it and the next test on the same tube opens. **Show all tubes** clears it. When you finish the last test on a tube that has not been put away, a note offers **Store tube**, which opens Store tubes with that tube ready; scan its place and press Enter in Tube. A test added by a reflex rule carries a **Reflex from** badge with the result that added it; when your verify adds one, a note at the top names it. If the result that added it is later corrected or invalidated so it no longer matches, the badge turns amber and the row asks you to check whether the test is still needed. Transfusion reaction workup tests are Stat orders on the pre- and post-transfusion tubes, marked **Reaction workup** (the badge opens the investigation, which closes only when they are verified); **Result on bench** on the investigation opens the worklist on its tube. On the Specimens tab, accepting a tube says how many tests are waiting on it; **Start testing** takes you straight to them. When the patient has test orders still waiting for a tube that this one suits (its type and visit), the accept also offers **Link them**: one click links the tube to those orders (each link is audited) and their tests join the list. **Not now** leaves them for the Orders tab.

For a **numeric** test, the units fill in from the test, and the reference range shows under the value. A value outside the reportable range, or with more decimals than the test allows, is refused; a value outside the reference range shows **L** or **H**, and beyond a critical limit **LL** or **HH** with a warning to confirm and notify as your procedure requires.

For a **titer**, choose the reaction at each dilution, from the first, until the first negative one (you may read further). The endpoint (for example **Titer 1:32**) and, when the test is scored, the score appear as you go. A reaction recorded after a negative dilution is saved with a warning to check for a prozone or an entry error.

For patient ABO and Rh, the person who entered the result cannot verify it; for them the row says **Review**.

Every required reaction starts blank (**—**): choose the reaction you read for each one. An optional reaction starts as **NT** (not tested) until you tick **Performed**. Saving with a required reaction still blank is refused, and the message names the ones to enter ("Enter a reading for Anti-B, Anti-D before saving."). A reaction is never recorded as negative unless you chose it.

When you enter cell reactions for an ABO/Rh, a crossmatch, or a test made of subtests (such as the antibody screen), the interpretation fills in from the reactions as you go: the ABO and Rh(D) type, Compatible or Incompatible, or the panel interpretation. Check cells and phases left out of interpretation are not counted. A crossmatch is Incompatible as soon as any counted reaction is positive, and Compatible once every counted reaction is entered and negative. When the reactions are incomplete, mixed field, or match no single interpretation (an ABO discrepancy, for example), your current choice is left as it is and a note says so. Resolve a discrepancy before you save. Always check the interpretation before you save. The interpreted ABO and Rh(D) start at **— Select —** too (never O / Positive), and a check-cells reading is never counted toward the crossmatch result. The crossmatch result starts at **— Select —**, never Compatible: it fills in from the reactions, or you choose it, and a save without one is refused. A crossmatch with a positive counted reaction cannot be saved as Compatible; the message names the reaction (for example "Immediate spin 2+"). Record it as Incompatible.

> Hard stop. Verify is refused when the specimen is rejected or expired (a correction of an already verified result is the exception and can be verified after expiry, OCD-051), when the order is on hold, or when you are verifying your own patient ABO or Rh entry.

### Entry beside the list

On a wide screen the entry opens beside the list, so you keep your place. Turn this off or on with the button above the list. On a narrow screen the entry opens under its row.

### A result tested earlier

When the test was read earlier than you are entering it (results read on paper during an outage, entered once the system is back), open **Tested earlier (paper or downtime result)?** under the entry and give the **Time tested**. The result keeps it with its source, and the worklist shows it beside the source as *tested 2026-11-12 04:00 (entered later)*; the entry time is still recorded as when it was entered. A time in the future, or before the specimen was collected, is refused. Leave it blank when testing now.

**When the specimen has expired since it was tested** (OCD-091), the entry still opens, saying so, with **Time tested** and **Why enter it now** both required. The time tested must be before the specimen expired. A patient test (ABO/Rh, antibody screen, DAT and the like) must also have been tested during an outage recorded on the Downtime page. A crossmatch is not entered this way by default: the line says to extend the specimen's expiration on the chart's Specimens tab first, and then the crossmatch is entered as usual (Facility Policies › Result can allow it). The reason is kept with the result (*tested … (entered later; specimen expired since: …)*), and the result is verified on the same terms. Nothing new can be done on the expired specimen. **When the specimen is a type the test does not accept** (not its preferred or an accepted type on Admin › Tests, or a type that excludes the test, OCD-095), the entry opens with the mismatch written above it and asks for the **Reason** and who **Authorized by**. Both are kept with the result as an override, and the result can then be verified. A correction of that result needs no new reason. When the facility turns this off (Facility Policies › Result), the line is blocked instead. A line whose results cannot be entered yet shows **Blocked** with the reason written under it (for example *No specimen is linked to this order*), here and on the chart's Tests tab. An ABO/Rh result that disagrees with the patient's history is marked **Discrepancy**, with how it disagrees written under it. On the worklist, an expired specimen's date reads *· expired* as well as being red, and a test on it with no result entered says **Specimen expired: collect a new specimen to test**, except a transfusion reaction workup test, which may be tested on its expired tube (OCD-058) and says so. A result entered while the specimen was in date (shown as Entered) can still be verified (OCD-093).

## Discrepancies

If the ABO or Rh does not match history, verification stops. A supervisor chooses **Retain** (keep the historical type and do not replace it with this result) or **Replace** (accept the new type), with an electronic signature. Each signature works once: if the override is refused, sign again. Do not verify around the delta by editing history.

A manual ABO or Rh override, when policy allows one, is an immunohematology override. It also requires the override permission and a signature. It is not the same action as ordinary verification.

## Interface and retype rows

Results that arrived from an instrument wait for the same verification. The row marks them so you know you did not type them. Read the values.

The product retype tab of the worklist lists units that still need a front type, in the same order as the Retype board in Inventory: units reserved for a patient first (**Reserved for** and the patient), then soonest-expiring; each row says how long the unit has waited and when it expires. Recording the retype is the same action as the retype board in Inventory. A match can release the unit. A mismatch quarantines it. An outdated unit that matches is expired rather than made available.

A unit whose donation has a lookback notification still open (Pending or Attempted) says **Lookback open: DIN …**: check it under your lookback procedure before retyping it into stock (Lookback / Trace has the donation and its recall).

## Correct or invalidate

After verification, a wrong result is corrected or invalidated. Correction requires a signature. You can correct a verified result, and verify the correction, after its specimen has expired: the correction fixes the record of a test already done. A new result on an expired specimen is still refused. Invalidation keeps the prior result visible and removes it from current history. Both are audited. The supervisor queue shows verifications that are waiting when your role is the one who verifies.

For a result from an instrument or the interface, **Source** also shows what came with it: the analyzer, when it completed the test (by the instrument's clock), and any instrument flag or differing readings left for the verifier, for example "Source: Instrument · M0002 · completed 2026-11-12 20:16 (instrument clock)".

After a result is saved, the next test opened is one still open on the same tube, else for the same patient, else the next row below, so a patient's tests (for example a reaction workup) are finished before the list moves on.

**Save comment** is available only when the comment differs from the one saved; clearing it and saving says *Comment removed*.

**Equipment needing attention.** When equipment used for a test on the list (Equipment › *Used for tests*) is out of service or has a check failed or overdue, a warning above the list names it, the tests and the problem. It does not block result entry.

## Claim, filter, and print

Tick rows and choose **Claim** to show that you are doing them, or **Release** to give them back. A person who can verify can also assign tests to someone else. A claim does not stop anyone from entering a result.

Use **Test** and **Whose** to narrow the list to one test, your tests, tests nobody claimed, or overdue tests. **Print worksheet** makes a PDF with blank boxes for the pending tests, or for the one test you chose. It is a working paper. The result is what you enter here.
