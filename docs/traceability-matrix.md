# Blood Bank LIS — Requirements Traceability Matrix

Status: Living matrix. Historical `R-*` rows below predate the `URS-BB-*` /
`FRS-BB-*` IDs. Formal `TEST-BB-*` IDs for Cycles 1–9 are in
[`docs/validation/TEST_CATALOG.md`](validation/TEST_CATALOG.md). Update this
file whenever a rule, use case, or test is added (see `validation-plan.md`).

Layers: D = Domain.Tests, A = Application.Tests, H = HL7.Tests, I = Integration.Tests.

| Req ID | Requirement | Design reference | Test (planned) | Layer | Regulatory note |
|---|---|---|---|---|---|
| R-PT-01 | Patient demographics + MRN + alternate identifiers | erd.md Patients/PatientIdentifiers | CRUD + unique MRN | I | AABB two identifiers |
| R-PT-02 | Encounter/visit support | erd.md Encounters | Encounter create + visit uniqueness | I | |
| R-PT-03 | ABO/Rh history append-only | erd.md PatientBloodTypeHistory; safety-rules 6/7 | History append + IsCurrent flip | A,I | 21 CFR 606.160 |
| R-PT-04 | Antibody history | erd.md AntibodyHistory; safety-rules 6 | Manual add/deactivate; verified ABID posts catalog/free-text specificities | D,A,I | 21 CFR 606.151 |
| R-PT-05 | Special transfusion requirements | erd.md SpecialRequirementDefinitions / SpecialTransfusionRequirements; IssueGate ISS-SPECIAL-REQ; XM-EC-EXTXM | Catalog-defined types; clinically active rows enforced at issue / XM | D,A,I | AABB special needs; computer check |
| R-SP-01 | Specimen accessioning + barcode | workflows 2; erd.md Specimens | Accession + unique accession no. | A,I | AABB 5.11 two identifiers |
| R-SP-02 | Specimen expiration logic | safety-rules 2 | 3-day vs standard window | D,I | AABB 3-day when transfused/pregnant 3 mo |
| R-SP-03 | Specimen rejection/cancellation | workflows 2 | Reject sets status + reason | A | |
| R-TS-01 | ABO/Rh, antibody screen, DAT, antigen typing result entry | erd.md Tests/TestResults | Result entry per test type | A | 21 CFR 606.151 |
| R-TS-02 | Result verification | workflows 3 | Verify sets verifier/utc; optional RES-SELF-VERIFY; instrument/interface start pending verification | A,I | CLIA/AABB self-verify control |
| R-TS-03 | Result correction (versioned) | safety-rules 6 | Correction creates new version | A | 21 CFR 606.160 |
| R-TS-05 | Result invalidation | safety-rules 6; FRS-BB-077 | Invalidate retains original; reason + privilege | D,I | 21 CFR 606.160 |
| R-TS-06 | Result source provenance | FRS-BB-079; FRS-BB-089 | Manual/instrument/interface/calculated; panel/catalog logic tags Calculated | D,I | RISK-BB-059 |
| R-TS-04 | Delta check vs history | safety-rules 6 | ABO/Rh delta raises warning | D,A | |
| R-IN-01 | Blood unit intake | workflows 1; erd.md BloodProducts | Intake into Quarantine | A,I | 21 CFR 606.165 |
| R-IN-02 | Inventory search | erd.md indexes | Search by unit/status/expiry | I | |
| R-IN-03 | Status transitions guarded | safety-rules 4 | Allowed/disallowed transitions | D | |
| R-IN-04 | Location transfers | workflows; erd.md InventoryStatusHistory | Transfer writes history | A | |
| R-IN-05 | Expiration enforcement | safety-rules 4 | Expired blocks allocate/issue | D | |
| R-IN-06 | Discard workflow | workflows 8; safety-rules 5 | Discard requires reason + audit | A | |
| R-IN-07 | Product modification (divide/pool/irradiate/thaw/volume-reduce/leukoreduce) | workflows 8a; safety-rules 4a; erd.md ModificationRules/UnitModifications/UnitModificationUnits | Rule eligibility + capped expiration + Modify audit for all six types | D,A,I | |
| R-CM-01 | ABO/Rh compatibility matrix | safety-rules 3 | Full matrix truth table | D | 21 CFR 606.151 |
| R-CM-02 | Crossmatch records | erd.md Crossmatches | Crossmatch create + expiry | A | |
| R-CM-03 | Allocation/reservation | erd.md Allocations | One active allocation per unit | A,I | |
| R-CM-04 | Issue gate (all checks) | safety-rules 1; workflows 5 | Each ISS-* rule pos/neg; computer-evaluated identity/product/ABO | D,A,I | 21 CFR 606.151 |
| R-CM-05 | Emergency release | workflows 6; safety-rules 5 | Override + signature required; tests-incomplete banner | A | 21 CFR 606.151(b) |
| R-CM-06 | Retrospective crossmatch follow-up | RetrospectiveCrossmatchPendingRule ISS-RETRO-XM-PENDING; IssuingService worklist; CompatibilityService close | Pending queue until post-issue compatible XM; incompatible stays open; return drops | D,A,I | 21 CFR 606.151(b); AABB emergency release; SoftBank/SafeTrace |
| R-CM-06 | Return to inventory | workflows 7; RET-REISSUE | Temperature/seal/visual/time enforced | D,A | AABB return policy |
| R-CM-07 | P-tag data generation | printing-billing A.4 | P-tag model reflects issue | A | |
| R-CM-08 | Electronic XM two ABO/Rh determinations | ElectronicCrossmatchEligibilityRule | Second concordant ABO required | D,A,I | AABB computer XM |
| R-TX-01 | Transfusion documentation | erd.md TransfusionEvents | Start/stop/volume/disposition | A | |
| R-TX-02 | Reaction investigation | erd.md ReactionInvestigations; 21 CFR 606.170 | Auto-open, AABB workup checklist, remainder quarantine, fatality due dates | A,I | 21 CFR 606.170 |
| R-TX-03 | Dual identification at issue/transfusion | DualIdentificationRule TX-DUAL-ID | Distinct second verifier or electronic ID | D | AABB administration |
| R-TX-04 | Second verifier is a directory user; ISBT scan at issue/bedside | SecondVerifierDirectoryRule TX-SECOND-USER; ComponentScanVerifier; issue/transfusion UI | Unknown verifier HardStop; VerifiedScan/BedsideScan posted from Web | D,A,I | AABB PPID; SoftBank/SafeTrace two-person check |
| R-TX-05 | Ward/remote-issue receipt before transfusion | WardReceiptRule TX-WARD-RECEIPT; IssuingService.RecordWardReceiptAsync; Issues.WardReceivedUtc | HardStop until receiving location acknowledges; return allowed without receipt | D,A,I | AABB chain of custody; SoftBank remote issue |
| R-TX-06 | Cooler / in-transit worklist | InTransitPendingRule ISS-IN-TRANSIT; IssuingService.ListInTransitAsync; Issues.CoolerId, InTransitDueUtc | Issued units stay in transit until ward receipt or return; overdue after Issue.InTransitDueHours (default 4) | D,A,I | SoftBank cooler checkout; AABB chain of custody |
| R-TX-07 | ISBT scan at ward receipt | ComponentScanVerifier; IssuingService.RecordWardReceiptAsync; Issues.WardScanJson | Fresh scan required when ComponentIdentity is set; mismatch HardStop; HL7 BPAM implicit receipt skips scan | D,A,I | AABB PPID; SoftBank remote-issue ward scan |
| R-TX-08 | Coded appearance catalog at issue | IssueAppearanceRule ISS-APPEAR; Issues.IssueAppearance | Defect codes HardStop; Acceptable stored on the issue | D,A,I | SoftBank/SafeTrace coded appearance at issue; AABB product integrity |
| R-TX-09 | Coded appearance catalog at ward receipt | WardAppearanceRule TX-WARD-APPEAR; Issues.WardAppearance | Defect codes HardStop; Acceptable stored on the issue; return to blood bank | D,A,I | SoftBank/SafeTrace remote-issue appearance; AABB product integrity |
| R-INV-01 | Two-person quarantine release | QuarantineReleaseVerifierRule INV-Q-RELEASE-2ND; SecondVerifierDirectoryRule; InventoryService.ReleaseFromQuarantineAsync | Distinct directory user required; same-user and unknown verifier HardStop | D,A,I | AABB quality release; SoftBank/SafeTrace dual control |
| R-INV-02 | Visual inspection at receive | ReceiveVisualInspectionRule INV-RCV-VISUAL; ReceiveUnitAsync; ISBT receive | Failed appearance HardStop; no unit created; notes stored on pass | D,A,I | AABB receipt inspection; SoftBank/SafeTrace appearance check |
| R-INV-05 | Coded appearance catalog at receive | ReceiveAppearanceRule INV-RCV-APPEAR; BloodUnit.ReceiveAppearance | Defect codes HardStop; Acceptable stored on the unit | D,A,I | SoftBank/SafeTrace coded appearance |
| R-INV-09 | Receipt temperature at consignee receive | ReceiveTemperatureRule INV-RCV-TEMP; BloodUnit.ReceiveTemperatureCelsius | Missing or out-of-range (1–10 °C) HardStop; no unit created; value stored on pass | D,A,I | SoftBank/SafeTrace cooler temp at receive; AABB product integrity |
| R-INV-03 | Expected inbound / packing-list units | InventoryService.ExpectUnitAsync; ReceiveExpectedUnitAsync; UnitStatus.Expected | ASN creates Expected; arrival visual gate; cancel to CancelledAssignment | D,A,I | SoftBank/SafeTrace expected inventory; 21 CFR 606.165 |
| R-INV-13 | Overdue expected inbound worklist | ExpectedArrivalPendingRule INV-EXPECT-OVERDUE; InventoryService.ListExpectedAsync; BloodUnit.ExpectedArrivalDueUtc | Expected units stay on the worklist until arrival, cancel, or supplier return; overdue after Inventory.ExpectedArrivalDueHours (default 24) | D,I | SoftBank/SafeTrace ASN follow-up; 21 CFR 606.165 |
| R-INV-14 | Near-expiry inventory worklist | BloodUnitExpirationRule UNIT-NEAR-EXPIRY; InventoryService.ListNearExpiryAsync | On-hand units expiring within Inventory.NearExpiryWarningHours (default 24); packing-list and already-expired excluded | D,I | SoftBank/SafeTrace FIFO outdate; AABB expiration |
| R-INV-15 | Coded quality-quarantine disposition | QuarantineReasonRule INV-Q-REASON; BloodUnit.QuarantineReasonCode; InventoryService.QuarantineAsync, ListQuarantineAsync | Unspecified HardStop; Other requires notes; worklist GET /api/inventory/units/quarantine | D,A,I | SoftBank/SafeTrace coded quarantine; 21 CFR 606.165 |
| R-INV-04 | Two-person receive | ReceiveVerifierRule INV-RCV-2ND; ReceiveUnitAsync; ReceiveExpectedUnitAsync; ISBT receive | Distinct directory user required; same-user and unknown verifier HardStop | D,A,I | AABB receipt dual control; SoftBank/SafeTrace two-person check |
| R-INV-06 | Two-person discard | DiscardVerifierRule INV-DISC-2ND; SecondVerifierDirectoryRule; InventoryService.DiscardAsync | Distinct directory user required; same-user and unknown verifier HardStop | D,A,I | AABB disposition dual control; SoftBank/SafeTrace two-person discard |
| R-INV-07 | Missing unit / locate | InventoryService.MarkMissingAsync, LocateMissingAsync; UnitStatus.Missing | Reason required; not issuable; locate enters Quarantine for inspection | D,I | AABB 21 CFR 606.165; SoftBank/SafeTrace inventory discrepancy |
| R-INV-08 | Damaged unit / inspect | InventoryService.MarkDamagedAsync, InspectDamagedAsync; UnitStatus.Damaged | Reason required; not issuable; inspect enters Quarantine; discard allowed | D,I | AABB product integrity; SoftBank/SafeTrace damaged disposition |
| R-INV-16 | Missing / damaged discrepancy worklist | InventoryService.ListDiscrepancyAsync | Missing and damaged units stay on GET /api/inventory/units/discrepancy with product until locate or inspect | D,I | SoftBank/SafeTrace physical inventory; 21 CFR 606.165 |
| R-INV-17 | Operational-hold worklist | InventoryService.ListOnHoldAsync | OnHold units stay on GET /api/inventory/units/on-hold with product and reason until release | D,I | SoftBank/SafeTrace operational hold; 21 CFR 606.165 |
| R-INV-10 | Return to supplier | InventoryService.ReturnToSupplierAsync; UnitStatus.ReturnedToSupplier | Reason required; terminal; not issuable; closes failed consignee receipt or unused stock | D,A,I | SoftBank/SafeTrace return-to-vendor; AABB product integrity |
| R-INV-11 | Autologous / directed recipient lock | AutologousDirectedRule INV-AUTO-DIR / ISS-AUTO-DIR; BloodUnit.DonationRestriction, ReservedPatientId | Recipient required at receive; allocate/issue to another patient HardStop | D,I | AABB autologous/directed; SoftBank/SafeTrace reserved unit |
| R-INV-12 | Directed-to-allogeneic conversion | AutologousDirectedRule INV-DIR-ALLO; DirectedConversionVerifierRule INV-DIR-CONV-2ND; InventoryAuthorizationRule INV-DIR-PERM; InventoryService.ConvertDirectedToAllogeneicAsync | Directed unused stock converts with inventory.release, reason, and second verifier; autologous HardStop; reservation statuses HardStop | D,I | AABB directed release; SoftBank/SafeTrace convert to volunteer |
| R-LB-01 | DIN lookback and recall | LookbackService; 21 CFR 610.46–47 | Recall all components; notification worklist | I | 21 CFR 610.46–47, 606.165 |
| R-LB-02 | Recipient traceback (patient → units → source DINs → co-recipients) | LookbackService.FindByRecipientAsync; 21 CFR 606.165 | Issued units, related components, co-recipients; merge follow | I | 21 CFR 606.165 bidirectional trace |
| R-QS-01 | Deviation / nonconformance | erd.md Deviations | Create + CAPA status | I | AABB Standards 7 |
| R-HL-01 | Inbound ADT | hl7-design 2.1 | ADT updates demographics only | H,A | |
| R-HL-02 | Inbound ORM/OML | hl7-design 2.2 | Order created from message | H,A | |
| R-HL-03 | Outbound ORU | hl7-design 2.3 | Verified result builds ORU | H | |
| R-HL-04 | ACK/NAK | hl7-design 3 | AA/AE/AR per outcome | H | |
| R-HL-05 | Message log + replay | hl7-design 4/5 | Replay is idempotent + audited | A,I | |
| R-HL-06 | File-drop transport | hl7-design 4; InterfaceTransport.File | Inbound poll + ACK/archive; outbound write; path required | D,I | SoftBank/SafeTrace folder interfaces |
| R-HL-07 | Inbound ORU | hl7-design 2.3a; FRS-BB-082 | Posts PendingVerification Interface source; never overwrites Verified | H,A,I | RISK-BB-052 |
| R-PR-01 | Specimen label print | printing-billing A.1 | Label renders from model | A | |
| R-PR-02 | Compatibility/P-tag print | printing-billing A.1 | Tag renders from model; incomplete-testing banner | A | 21 CFR 606.151(b) |
| R-PR-03 | Reprint audit controls | printing-billing A.3; safety-rules 5 | Reprint requires reason + audit | A | |
| R-PR-04 | Print preview | printing-billing A.2 | Preview without printing | A | |
| R-PR-05 | ISBT component / product label | ComponentLabelTemplate; PrintService.PrintComponentLabelAsync | DIN barcode + product + ABO + expiry; reprint rebuilds | A,I | SoftBank/SafeTrace unit labeling |
| R-BL-01 | Charge rules + codes | printing-billing B.1 | Trigger maps to charge code | A | |
| R-BL-02 | Charge trigger events | printing-billing B.2 | TestVerified/UnitIssued create event | A | |
| R-BL-03 | Duplicate prevention | printing-billing B.3 | Dedupe key unique | A,I | |
| R-BL-04 | Charge review queue | printing-billing B.4 | Status flow + cancel audit | A | |
| R-SE-01 | Roles/permissions | architecture 4.2; erd.md; validation-scripts S-12 | PermissionPolicy truth table; evaluator role→permission resolution; default-deny | D,I | |
| R-SE-02 | Electronic signature | erd.md ElectronicSignatures; safety-rules 5; 21 CFR Part 11 | Re-auth + unused-signature binding | I | 21 CFR Part 11 |
| R-AU-01 | Audit every clinical action | architecture 4.1; FRS-BB-078; FRS-BB-085; FRS-BB-087; FRS-BB-089; FRS-BB-093; FRS-BB-095; FRS-BB-104; FRS-BB-106; FRS-BB-109; FRS-BB-111; FRS-BB-114; FRS-BB-116; FRS-BB-119; FRS-BB-121; FRS-BB-126; FRS-BB-129; FRS-BB-131; FRS-BB-134; FRS-BB-136; FRS-BB-139; FRS-BB-141; FRS-BB-144; FRS-BB-146; FRS-BB-148; FRS-BB-149; FRS-BB-150; FRS-BB-151; FRS-BB-152; FRS-BB-153; FRS-BB-154; FRS-BB-155; FRS-BB-156; FRS-BB-157; FRS-BB-160; FRS-BB-161; FRS-BB-162; FRS-BB-163; FRS-BB-165; FRS-BB-166; FRS-BB-167; FRS-BB-168; FRS-BB-172; FRS-BB-173; FRS-BB-174; FRS-BB-175; FRS-BB-176; FRS-BB-177; FRS-BB-178; FRS-BB-179; FRS-BB-180 | Named events plus searchable who/what/when/old/new on `/audit` | A,I | 21 CFR 606.160(a) |
| R-AU-02 | No silent data change | safety-rules 7 | Corrections versioned, originals kept; append-only interceptor | A,I | 21 CFR 606.160 |
| R-AU-03 | Record retention | SystemSettings Record.RetentionYears | 10-year metadata; no purge of product/compatibility/transfusion/audit | I | 21 CFR 606.160(d) |
| URS-BB-007 / FRS-BB-041 | One active reservation and one open issue per unit | `IX_Allocations_OneReservedPerUnit`; `IX_Issues_OneOpenIssuePerUnit`; `InventoryConcurrency` | TEST-BB-026 | I | RISK-BB-006 |
| URS-BB-008 / FRS-BB-032 | Autologous/directed issue only to designated recipient | `IssueGate` + `AutologousDirectedRule` `ISS-AUTO-DIR` | TEST-BB-020; Phase 4 | D,I | RISK-BB-007 |
| URS-BB-009 / FRS-BB-033 | Electronic XM blocked by any antibody history row or an open antibody-identification workup | `ElectronicCrossmatchEligibilityService` `XM-EC-HISTORY` / `XM-EC-ABID-OPEN`; serologic `ABID-XM-OPEN` | TEST-BB-006; TEST-BB-022; `Phase4IssuingTests.RecordCrossmatch_OpenAntibodyIdWorkup_WarnsAndRecords` | I | RISK-BB-005; RISK-BB-168; RISK-BB-173; OCD-001; OCD-023 |
| URS-BB-015 / FRS-BB-003 | Merged patient record cannot be used clinically | `PatientMergeRule` `PAT-MERGED-INACTIVE`; IssueGate; CompatibilityService; SpecimenService; EncounterService; OrderService; ResultService (enter/verify/correct); ImmunohematologyService; SpecialRequirementService; `PatientMergeFollow` on ADT/ORM | TEST-BB-021; Phase 5 HL7 merge tests | D,I | RISK-BB-015; RISK-BB-010; OCD-009 |
| URS-BB-017 / FRS-BB-003 | Manual and ADT merge reassign history to the survivor | `PatientMergeService`; `POST /api/patients/{id}/merge` requires `patient.merge`; ADT A18/A40; workups reassign (`ABID-MERGE-WORKUP` / `ABID-MERGE-DUP-OPEN`) | TEST-BB-027; Phase 8 security seed tests; Phase 5 HL7 merge tests | I | RISK-BB-015; RISK-BB-017; RISK-BB-175; OCD-010 |
| URS-BB-003 / FRS-BB-010 | Expired specimen cannot establish results | `ResultService.ValidateSpecimenForEntryAsync` on enter and verify | `MergedPatientClinicalUseTests` expired-verify case | I | RISK-BB-016 |
| URS-BB-018 / FRS-BB-051 | Unit retype record confirms the supplier type and releases or quarantines immediately | `ProductRetypeService` record; no second reviewer | TEST-BB-028 | I | RISK-BB-018; OCD-011 |
| URS-BB-006 / FRS-BB-040 | Emergency/MTP issue requires a distinct privilege | `IssueAuthorizationRule` `ISS-EMERG-PERM`; `issue.emergency-release`; issue UI hides those types | TEST-BB-029; Phase 8 seed tests | D,I | RISK-BB-019 |
| URS-BB-019 / FRS-BB-021 | Manual ABO/Rh requires immuno.override in Application | `ImmunoAuthorizationRule` `IH-ABO-PERM`; `ImmunohematologyService`; `ABID-ABO-OPEN` | TEST-BB-030; Phase 3 manual ABO tests; `AntibodyIdentificationWorkupTests.RecordBloodType_OpenWorkup_WarnsAndWithdrawsInterpretation` | D,I | RISK-BB-020; RISK-BB-178 |
| URS-BB-002 / FRS-BB-002 | Antibody and antigen writes require immuno privileges in Application | `IH-AB-ADD-PERM`, `IH-AB-DEACT-PERM`, `IH-AG-PERM` | TEST-BB-030; Phase 3 antibody permission tests | D,I | RISK-BB-021 |
| URS-BB-020 / FRS-BB-022 | Patient ABO/Rh is not self-verified; current type waits for a second user | `Result.BlockAboSelfVerify`; `RES-SELF-VERIFY`; MarkComplete skip for ABORH; `ABID-ABO-OPEN` on type-changing verify | Phase 3 ABO self-verify and MarkComplete tests; RulesEngine Weak D via second user; `AntibodyIdentificationWorkupTests.VerifyAboRh_OpenWorkup_WarnsAndWithdrawsInterpretation` | D,I | RISK-BB-022; RISK-BB-180; OCD-013 |
| URS-BB-021 / FRS-BB-023 | Special-requirement writes require immuno privileges in Application | `SR-ADD-PERM`, `SR-DEACT-PERM`; `ABID-SR-OPEN` | `ImmunoAuthorizationRuleTests`; Phase 3 special-requirement permission test; `AntibodyIdentificationWorkupTests.AddSpecialRequirement_OpenWorkup_WarnsAndAdds` | D,I | RISK-BB-023; RISK-BB-179 |
| URS-BB-022 / FRS-BB-024 | Lookback DIN recall fails closed and can recall reserved units | `LK-RECALL-PERM`; reserved → Recalled transitions | `LookbackAuthorizationRuleTests`; Compliance lookback tests; `InventoryStatusTransitionTests` | D,I | RISK-BB-024; OCD-014 |
| URS-BB-023 / FRS-BB-052 | Quarantine release requires inventory.release in Application | `INV-REL-PERM`; dual verifier still applies | `InventoryAuthorizationRuleTests`; InventoryService permission test | D,I | RISK-BB-025 |
| URS-BB-024 / FRS-BB-053 | Directed-to-allogeneic conversion requires inventory.release in Application | `INV-DIR-PERM`; reason and dual verifier still apply | `InventoryAuthorizationRuleTests`; InventoryService directed-conversion permission test | D,I | RISK-BB-026 |
| URS-BB-025 / FRS-BB-054 | Operational-hold release requires inventory.release in Application | `INV-HOLD-PERM` | `InventoryAuthorizationRuleTests`; InventoryService hold-release permission test | D,I | RISK-BB-027 |
| URS-BB-026 / FRS-BB-055 | Result verify requires result.verify; unit retype record requires result.enter | `RES-VERIFY-PERM`; `RES-ENTER-PERM`; leftover retype verify still gated | `ResultAuthorizationRuleTests`; Phase 3 and ProductRetype permission tests | D,I | RISK-BB-028 |
| URS-BB-027 / FRS-BB-056 | Allocate and crossmatch require compatibility privileges in Application | `XM-ALLOC-PERM`, `XM-PERM` | `CompatibilityAuthorizationRuleTests`; PatientAllocation permission tests | D,I | RISK-BB-029 |
| URS-BB-028 / FRS-BB-057 | Issue requires issue.create in Application | `ISS-CREATE-PERM`; emergency still needs `ISS-EMERG-PERM` | `IssueAuthorizationRuleTests`; Phase 4 issue-create permission test | D,I | RISK-BB-030 |
| URS-BB-029 / FRS-BB-058 | Result enter and verified-result correction require privileges in Application | `RES-ENTER-PERM`, `RES-CORRECT-PERM` | `ResultAuthorizationRuleTests`; Phase 3 and ProductRetype permission tests | D,I | RISK-BB-031 |
| URS-BB-030 / FRS-BB-059 | Specimen accession, edit, and reject require privileges in Application | `SPEC-ACC-PERM`, `SPEC-EDIT-PERM`, `SPEC-REJ-PERM` | `SpecimenAuthorizationRuleTests`; Phase 3 specimen permission tests | D,I | RISK-BB-032 |
| URS-BB-031 / FRS-BB-061 | Patient demographic update requires patient.write in Application | `PAT-WRITE-PERM` | `PatientAuthorizationRuleTests`; PatientService permission test | D,I | RISK-BB-033 |
| URS-BB-032 / FRS-BB-062 | Product modification requires inventory.modify in Application | `INV-MOD-PERM` | `InventoryAuthorizationRuleTests`; BloodProductModificationService permission test | D,I | RISK-BB-034 |
| URS-BB-033 / FRS-BB-063 | Unit identity correction requires inventory.correct-identity in Application | `INV-ID-PERM` | `InventoryAuthorizationRuleTests`; ComponentIdentityCorrectionService permission test | D,I | RISK-BB-035 |
| URS-BB-034 / FRS-BB-064 | Allocation release requires compatibility.allocate in Application | `XM-REL-PERM` | `CompatibilityAuthorizationRuleTests`; PatientAllocation release permission test | D,I | RISK-BB-036 |
| URS-BB-035 / FRS-BB-065 | ISBT scan complete and manual entry require inventory.receive in Application | `INV-RCV-PERM` | `InventoryAuthorizationRuleTests`; ISBT manual-entry permission test | D,I | RISK-BB-037 |
| URS-BB-036 / FRS-BB-066 | Reaction investigation writes require reaction.investigate in Application | `RXN-PERM` | `ReactionAuthorizationRuleTests`; ReactionInvestigationService permission test | D,I | RISK-BB-038 |
| URS-BB-037 / FRS-BB-067 | Walk-in, expected-arrival, and normalized receive require inventory.receive in Application | `INV-RCV-PERM` | `InventoryAuthorizationRuleTests`; InventoryService receive permission test | D,I | RISK-BB-039 |
| URS-BB-038 / FRS-BB-068 | Issue return requires issue.return in Application | `ISS-RET-PERM` | `IssueAuthorizationRuleTests`; Issuing return permission test | D,I | RISK-BB-040 |
| URS-BB-039 / FRS-BB-069 | Transfusion documentation requires transfusion.document in Application | `TXN-DOC-PERM` | `IssueAuthorizationRuleTests`; Issuing transfusion-document permission test | D,I | RISK-BB-041 |
| URS-BB-040 / FRS-BB-071 | Ward receipt requires transfusion.document in Application | `TXN-WARD-PERM` | `IssueAuthorizationRuleTests`; Issuing ward-receipt permission test | D,I | RISK-BB-042 |
| URS-BB-041 / FRS-BB-072 | Discard requires inventory.discard in Application | `INV-DISC-PERM` | `InventoryAuthorizationRuleTests`; InventoryService discard permission test | D,I | RISK-BB-043 |
| URS-BB-042 / FRS-BB-073 | Location transfer requires inventory.transfer in Application | `INV-XFER-PERM` | `InventoryAuthorizationRuleTests`; InventoryService transfer permission test | D,I | RISK-BB-044 |
| URS-BB-043 / FRS-BB-074 | Direct inventory recall requires inventory.recall; lookback remains lookback.manage | `INV-RCL-PERM` | `InventoryAuthorizationRuleTests`; InventoryService recall permission tests | D,I | RISK-BB-045 |
| URS-BB-044 / FRS-BB-075 | Deviation create/close requires deviation.manage in Application | `DEV-PERM` | `DeviationAuthorizationRuleTests`; DeviationService permission tests | D,I | RISK-BB-046 |
| URS-BB-045 / FRS-BB-076 | Patient create requires patient.write in Application | `PAT-CREATE-PERM` | `PatientAuthorizationRuleTests`; PatientService create permission test | D,I | RISK-BB-047 |
| URS-BB-046 / FRS-BB-077 | Unit blood-attribute save requires inventory.receive in Application | `INV-ATTR-PERM` | `InventoryAuthorizationRuleTests`; InventoryService attribute permission test | D,I | RISK-BB-048 |
| URS-BB-048 / FRS-BB-081 | Return to supplier requires inventory.receive in Application | `INV-RTS-PERM` | `InventoryAuthorizationRuleTests`; InventoryService return-to-supplier permission test | D,I | RISK-BB-051 |
| URS-BB-049 / FRS-BB-082 | Inbound ORU posts pending interface results without overwriting verified | `RES-IFACE-OBX-STATUS` | `InterfaceResultAcceptanceRuleTests`; `Hl7MapperTests`; `Phase5Hl7Tests` inbound ORU | H,A,I | RISK-BB-052 |
| URS-BB-050 / FRS-BB-083 | Locate missing / inspect damaged require inventory.release in Application | `INV-LOC-PERM`, `INV-INSP-PERM` | `InventoryAuthorizationRuleTests`; InventoryService locate/inspect permission tests | D,I | RISK-BB-053 |
| URS-BB-051 / FRS-BB-084 | Packing-list expect and cancel require inventory.receive in Application | `INV-EXPECT-PERM`, `INV-EXPECT-CXL-PERM` | `InventoryAuthorizationRuleTests`; InventoryService expect/cancel permission tests | D,I | RISK-BB-054 |
| URS-BB-052 / FRS-BB-085 | Named clinical audit events for specimen, order, assignment, XM, emergency, transfusion, user/role | `AuditEventType` 26–37 at Application call sites | Phase 3/4/8/10 named-audit assertions | A,I | RISK-BB-055 |
| URS-BB-053 / FRS-BB-086 | Lookback notification attempt requires lookback.manage in Application | `LK-ATTEMPT-PERM` | `LookbackAuthorizationRuleTests`; Compliance lookback attempt permission test | D,I | RISK-BB-056 |
| URS-BB-054 / FRS-BB-087 | Audit trail searchable by named event, user, entity, and time; old/new visible | `AuditTrailQuery` | `AuditTrailQueryTests`; `AuditPipelineTests` named-event query | A,I | RISK-BB-057 |
| URS-BB-055 / FRS-BB-088 | Label print requires print.label; reprint requires print.reprint in PrintService | `PRT-LABEL-PERM`, `PRT-REPRINT-PERM` | `PrintAuthorizationRuleTests`; Phase 6 print permission tests | D,I | RISK-BB-058 |
| URS-BB-057 / FRS-BB-091 | Order update, cancel, and specimen-link require patient.write in OrderService | `ORD-UPD-PERM`, `ORD-CXL-PERM`, `ORD-LINK-PERM` | `OrderAuthorizationRuleTests`; `OrderServiceAuthorizationTests` | D,I | RISK-BB-059 |
| URS-BB-058 / FRS-BB-092 | Visit create/update from the workspace require patient.write in EncounterService | `ENC-CREATE-PERM`, `ENC-UPD-PERM` | `EncounterAuthorizationRuleTests`; `EncounterServiceAuthorizationTests` | D,I | RISK-BB-060 |
| URS-BB-056 / FRS-BB-089 | Calculated source for panel/catalog interpretations; TestChange on test-catalog create/update/clone | `ResultProvenanceRule`; `AuditEventType.TestChange` | `ResultProvenanceRuleTests`; `ResultLifecycleTests`; `AdminConfigTests` | D,A | RISK-BB-059 |
| URS-BB-059 / FRS-BB-093 | Manual ABO writes Override; antibody add/deactivate write Antibody | `ImmunohematologyService` named events | Phase 3 manual ABO and antibody named-audit assertions | A,I | RISK-BB-061 |
| URS-BB-060 / FRS-BB-094 | Manual quarantine, hold, mark-missing, and mark-damaged require inventory.release in Application | `INV-Q-PERM`, `INV-HOLD-SET-PERM`, `INV-MISS-PERM`, `INV-DMG-PERM` | `InventoryAuthorizationRuleTests`; InventoryService disposition permission tests | D,I | RISK-BB-062 |
| URS-BB-063 / FRS-BB-097 | Antibody-identification workup with assist-only evaluation, required technologist interpretation, and supervisor review before history post | `AntibodyIdentificationAssistEvaluator`; `AntibodyIdentificationService`; `AntibodyIdentificationHistoryPostRule`; `AntibodyIdentificationCatalogResolver`; `AntibodyIdentificationWorkupScopeRule` | `AntibodyIdentificationAssistEvaluatorTests`; `AntibodyIdentificationWorkupTests`; `AntibodyIdentificationHistoryPostRuleTests`; `AntibodyIdentificationTests`; `AntibodyIdentificationCatalogResolverTests`; `AntibodyIdentificationWorkupScopeRuleTests`; `AntibodyIdentificationWorklistRuleTests` | D,A,I | RISK-BB-065, RISK-BB-066, RISK-BB-067, RISK-BB-068, RISK-BB-069, RISK-BB-070, RISK-BB-071, RISK-BB-077, RISK-BB-078, RISK-BB-079, RISK-BB-080, RISK-BB-081, RISK-BB-082, RISK-BB-088, RISK-BB-091, RISK-BB-092, RISK-BB-093, RISK-BB-094, RISK-BB-095, RISK-BB-096, RISK-BB-097, RISK-BB-098, RISK-BB-099, RISK-BB-100, RISK-BB-110, RISK-BB-150, RISK-BB-151, RISK-BB-152, RISK-BB-153, RISK-BB-154, RISK-BB-155, RISK-BB-156, RISK-BB-157, RISK-BB-158, RISK-BB-159, RISK-BB-160, RISK-BB-161, RISK-BB-162, RISK-BB-163, RISK-BB-164, RISK-BB-165, RISK-BB-166, RISK-BB-167, RISK-BB-168, RISK-BB-169, RISK-BB-170, RISK-BB-171, RISK-BB-172, RISK-BB-173, RISK-BB-174, RISK-BB-175, RISK-BB-176, RISK-BB-177, RISK-BB-178, RISK-BB-179, RISK-BB-180, RISK-BB-181, RISK-BB-182, RISK-BB-183, RISK-BB-184, RISK-BB-185, RISK-BB-186, RISK-BB-187, RISK-BB-188, RISK-BB-189, RISK-BB-190, RISK-BB-191, RISK-BB-192, RISK-BB-193, RISK-BB-194, RISK-BB-195, RISK-BB-196, RISK-BB-197, RISK-BB-198, RISK-BB-199 |
| URS-BB-061 / FRS-BB-095 | Antigen phenotype Antibody audit with old/new; reflex lines write OrderChange | `SaveAntigenProfileAsync`; antigen `VerifyResultAsync`; antigen `InvalidateResultAsync`; antigen `CorrectResultAsync`; reflex `OrderChange`; `ABID-AG-OPEN`; `ABID-AG-INVAL`; `ABID-AG-DONE`; `ABID-TYPE-CORR`; `ABID-TYPE-PENDING` | Phase 3 antigen named-audit; `ReflexRulesTests`; `AntibodyIdentificationWorkupTests.SaveAntigen_OpenWorkup_WarnsAndWithdrawsInterpretation`; `AntibodyIdentificationWorkupTests.VerifyAntigen_OpenWorkup_WarnsAndWithdrawsInterpretation`; `AntibodyIdentificationWorkupTests.InvalidateAntigen_AfterReinterpret_WarnsAndWithdrawsInterpretation`; `AntibodyIdentificationWorkupTests.CorrectAntigen_OpenWorkup_WarnsAndDoesNotWithdraw`; `AntibodyIdentificationWorkupTests.VerifyAntigen_AfterCompletedWorkup_SameSpecimen_WarnsAndDoesNotReopen`; `AntibodyIdentificationWorkupTests.SaveAntigen_AfterCompletedUnscopedWorkup_WarnsAndDoesNotReopen`; `AntibodyIdentificationWorkupTests.SaveAntigen_AfterCompletedScopedWorkup_WarnsWhenPostedConflicts` | A,I | RISK-BB-063; RISK-BB-176; RISK-BB-181; RISK-BB-188; RISK-BB-189; RISK-BB-190; RISK-BB-192 |
| URS-BB-062 / FRS-BB-096 | Expiration sweep requires inventory.discard in Application | `INV-EXP-PERM` | `InventoryAuthorizationRuleTests`; InventoryService expire permission test | D,I | RISK-BB-064 |
| URS-BB-064 / FRS-BB-098 | Workspace patient merge requires patient.merge in Application | `PAT-MERGE-PERM` | `PatientAuthorizationRuleTests`; PatientMergeService permission tests | D,I | RISK-BB-067 |
| URS-BB-065 / FRS-BB-099 | One current result row after restoring a prior verified; prior versions visible on the patient panel | `ResultLifecycleRule.IsCurrentRow`; PatientDetail version history | `ResultLifecycleRuleTests`; `ResultLifecycleTests` restore assertion | A,I | RISK-BB-068 |
| URS-BB-066 / FRS-BB-100 | Workspace order create requires patient.write in Application | `ORD-CREATE-PERM` | `OrderAuthorizationRuleTests`; `OrderServiceAuthorizationTests` | D,I | RISK-BB-069 |
| URS-BB-067 / FRS-BB-101 | Test History includes superseded verified versions with status and reason | `PatientTestHistoryService` | `PatientTestHistoryTests` | A,I | RISK-BB-070 |
| URS-BB-067 / FRS-BB-619 | Test History names the enterer and source; corrected or invalidated chains on their own | `PatientTestHistoryService`; `PatientTestHistoryView.RevisedOnly` | TEST-BB-485 | I | |
| URS-BB-068 / FRS-BB-102 | User/role directory writes require admin.users.manage or admin.roles.manage in Application | `USR-CREATE-PERM`, `USR-UPD-PERM`, `USR-ASSIGN-PERM`, `ROLE-CREATE-PERM`, `ROLE-UPD-PERM` | `AdminAuthorizationRuleTests`; `UserAdminAuthorizationTests` | D,I | RISK-BB-071 |
| URS-BB-069 / FRS-BB-103 | Direct interface transfusion documentation requires transfusion.document in Application | `TXN-IFACE-PERM` | `IssueAuthorizationRuleTests`; `InterfaceTransfusionAuthorizationTests` | D,I | RISK-BB-072 |
| URS-BB-070 / FRS-BB-104 | Subtest, blood-attribute, and reflex-rule create/update write TestChange | `AuditEventType.TestChange` | `SubtestAndGrouperAdminTests`; `AdminCatalogTests`; `ReflexRulesTests` | A | RISK-BB-073 |
| URS-BB-071 / FRS-BB-105 | ISBT scan-session start and add-scan require inventory.receive in Application | `INV-SCAN-START-PERM`, `INV-SCAN-ADD-PERM` | `InventoryAuthorizationRuleTests`; `ScanSessionAuthorizationTests` | D,I | RISK-BB-074 |
| URS-BB-072 / FRS-BB-106 | Unit retype record writes Result, Verify, and ProductStatus | `ProductRetypeService` | `ProductRetypeServiceTests` matching-retype audit assertions | A,I | RISK-BB-075 |
| URS-BB-073 / FRS-BB-107 | User activate/lock/password-reset require admin.users.manage in Application | `USR-ACTIVE-PERM`, `USR-LOCK-PERM`, `USR-RESET-PERM` | `AdminAuthorizationRuleTests`; `UserAdminAuthorizationTests` | D,I | RISK-BB-076 |
| URS-BB-074 / FRS-BB-108 | Test-definition catalog writes require admin.tests.manage in Application | `TEST-CREATE-PERM`, `TEST-UPD-PERM`, `TEST-ACT-PERM`, `TEST-DEACT-PERM`, `TEST-CLONE-PERM` | `TestCatalogAuthorizationRuleTests`; `TestDefinitionAuthorizationTests` | D,I | RISK-BB-078 |
| URS-BB-075 / FRS-BB-109 | Exception-definition create/update write Configure; phase-definition create/update write TestChange | `ExceptionDefinitionAdminService`; `PhaseDefinitionAdminService` | `AdminCatalogTests` exception and phase audit tests | A | RISK-BB-079 |
| URS-BB-076 / FRS-BB-110 | Blood-attribute catalog writes require admin.config.edit or admin.config.activate in Application | `ATTR-CREATE-PERM`, `ATTR-UPD-PERM`, `ATTR-ACT-PERM`, `ATTR-DEACT-PERM` | `BloodAttributeAuthorizationRuleTests`; `BloodAttributeAuthorizationTests` | D,I | RISK-BB-080 |
| URS-BB-077 / FRS-BB-111 | Order/test rule-definition create/update write Configure; test-grouper create/update write TestChange | `RuleDefinitionAdminService`; `TestGrouperAdminService` | `RulesEngineTests` rule-admin audit assertions; `SubtestAndGrouperAdminTests` | A | RISK-BB-081 |
| URS-BB-078 / FRS-BB-112 | Reflex-rule catalog writes require admin.tests.manage or admin.config.activate in Application | `REFLEX-CREATE-PERM`, `REFLEX-UPD-PERM`, `REFLEX-ACT-PERM`, `REFLEX-DEACT-PERM` | `ReflexRuleAuthorizationRuleTests`; `ReflexRuleAuthorizationTests` | D,I | RISK-BB-082 |
| URS-BB-079 / FRS-BB-113 | Subtest-catalog writes require admin.tests.manage or admin.config.activate in Application | `SUBTEST-CREATE-PERM`, `SUBTEST-UPD-PERM`, `SUBTEST-ACT-PERM`, `SUBTEST-DEACT-PERM` | `SubtestCatalogAuthorizationRuleTests`; `SubtestDefinitionAuthorizationTests` | D,I | RISK-BB-083 |
| URS-BB-080 / FRS-BB-114 | Specimen-type create/update write TestChange | `SpecimenTypeAdminService` | `AdminCatalogTests` specimen-type audit tests | A | RISK-BB-084 |
| URS-BB-081 / FRS-BB-115 | Test-grouper catalog writes require admin.tests.manage or admin.config.activate in Application | `GROUPER-CREATE-PERM`, `GROUPER-UPD-PERM`, `GROUPER-ACT-PERM`, `GROUPER-DEACT-PERM` | `TestGrouperAuthorizationRuleTests`; `TestGrouperAuthorizationTests` | D,I | RISK-BB-085 |
| URS-BB-082 / FRS-BB-116 | HL7 endpoint create/update write Interface | `Hl7ConfigAdminService` | `AdminInterfaceSetupTests` | A | RISK-BB-086 |
| URS-BB-083 / FRS-BB-117 | Order/test rule catalog writes require admin.tests.manage or admin.config.activate in Application | `RULEDEF-CREATE-PERM`, `RULEDEF-UPD-PERM`, `RULEDEF-ACT-PERM`, `RULEDEF-DEACT-PERM` | `RuleDefinitionAuthorizationRuleTests`; `RuleDefinitionAuthorizationTests` | D,I | RISK-BB-087 |
| URS-BB-084 / FRS-BB-118 | Phase-catalog writes require admin.tests.manage or admin.config.activate in Application | `PHASE-CREATE-PERM`, `PHASE-UPD-PERM`, `PHASE-ACT-PERM`, `PHASE-DEACT-PERM` | `PhaseCatalogAuthorizationRuleTests`; `PhaseDefinitionAuthorizationTests` | D,I | RISK-BB-089 |
| URS-BB-085 / FRS-BB-119 | Compatibility-table version and rule create/update write Configure | `CompatibilityRuleAdminService` | `CompatibilityRuleAdminTests` | A | RISK-BB-090 |
| URS-BB-086 / FRS-BB-120 | Exception-catalog writes require admin.config.edit or admin.config.activate in Application | `EXC-CREATE-PERM`, `EXC-UPD-PERM`, `EXC-ACT-PERM`, `EXC-DEACT-PERM` | `ExceptionCatalogAuthorizationRuleTests`; `ExceptionDefinitionAuthorizationTests` | D,I | RISK-BB-092 |
| URS-BB-087 / FRS-BB-121 | Special-requirement add writes Antibody with entity id; deactivate writes Deactivate with old/new | `SpecialRequirementService` | `Phase3ServicesTests.SpecialRequirement_AddAndDeactivate_WriteNamedAudits` | A,I | RISK-BB-093 |
| URS-BB-088 / FRS-BB-122 | Specimen-type catalog writes require admin.config.edit or admin.config.activate in Application | `SPECTYPE-CREATE-PERM`, `SPECTYPE-UPD-PERM`, `SPECTYPE-ACT-PERM`, `SPECTYPE-DEACT-PERM` | `SpecimenTypeAuthorizationRuleTests`; `SpecimenTypeAuthorizationTests` | D,I | RISK-BB-094 |
| URS-BB-089 / FRS-BB-123 | Product-catalog writes require admin.products.manage or admin.config.activate in Application | `PROD-CREATE-PERM`, `PROD-UPD-PERM`, `PROD-ACT-PERM`, `PROD-DEACT-PERM` | `ProductCatalogAuthorizationRuleTests`; `ProductCatalogAuthorizationTests` | D,I | RISK-BB-095 |
| URS-BB-090 / FRS-BB-124 | Test worklist and patient Tests tab show current result source | `TestWorkItemDto.CurrentResultSource` | `TestWorklistTests.PendingWorklist_IncludesInstrumentSource` | A,I | RISK-BB-096 |
| URS-BB-091 / FRS-BB-125 | Modification-rule catalog writes require admin.modification-rules.manage or admin.config.activate in Application | `MODRULE-CREATE-PERM`, `MODRULE-UPD-PERM`, `MODRULE-ACT-PERM`, `MODRULE-DEACT-PERM` | `ModificationRuleAuthorizationRuleTests`; `ModificationRuleAuthorizationTests` | D,I | RISK-BB-097 |
| URS-BB-092 / FRS-BB-126 | Product-definition create/update write Configure | `ProductAdminService` | `ProductCatalogAuthorizationTests.CreateAndUpdate_WriteConfigure` | A | RISK-BB-098 |
| URS-BB-093 / FRS-BB-127 | Expiration-modification-code catalog writes require admin.modification-rules.manage or admin.config.activate in Application | `EXPCODE-CREATE-PERM`, `EXPCODE-UPD-PERM`, `EXPCODE-ACT-PERM`, `EXPCODE-DEACT-PERM` | `ExpirationModificationCodeAuthorizationRuleTests`; `ExpirationModificationCodeAuthorizationTests` | D,I | RISK-BB-099 |
| URS-BB-094 / FRS-BB-128 | HL7 endpoint writes require admin.hl7.manage in Application | `HL7EP-CREATE-PERM`, `HL7EP-UPD-PERM`, `HL7EP-ENABLE-PERM`, `HL7EP-DISABLE-PERM` | `Hl7EndpointAuthorizationRuleTests`; `Hl7EndpointAuthorizationTests` | D,I | RISK-BB-100 |
| URS-BB-095 / FRS-BB-129 | Expiration-modification-code create/update write Configure | `ExpirationModificationCodeAdminService` | `ExpirationModificationCodeAuthorizationTests.CreateAndUpdate_WriteConfigure` | A | RISK-BB-101 |
| URS-BB-096 / FRS-BB-130 | HL7 value-translation replace requires admin.hl7.manage in Application | `HL7XLAT-REPLACE-PERM` | `InterfaceTranslationAuthorizationRuleTests`; `InterfaceTranslationAuthorizationTests` | D,I | RISK-BB-102 |
| URS-BB-097 / FRS-BB-131 | Modification-rule create/update write Configure | `ModificationRuleAdminService` | `ModificationRuleAuthorizationTests.CreateAndUpdate_WriteConfigure` | A | RISK-BB-103 |
| URS-BB-098 / FRS-BB-132 | Charge-code catalog writes require admin.config.edit or admin.config.activate in Application | `CHG-CREATE-PERM`, `CHG-UPD-PERM`, `CHG-ACT-PERM`, `CHG-DEACT-PERM` | `ChargeCodeAuthorizationRuleTests`; `ChargeCodeAuthorizationTests` | D,I | RISK-BB-104 |
| URS-BB-099 / FRS-BB-133 | Charge-rule catalog writes require admin.config.edit or admin.config.activate in Application | `CHGRULE-CREATE-PERM`, `CHGRULE-UPD-PERM`, `CHGRULE-ACT-PERM`, `CHGRULE-DEACT-PERM` | `ChargeRuleAuthorizationRuleTests`; `ChargeRuleAuthorizationTests` | D,I | RISK-BB-105 |
| URS-BB-100 / FRS-BB-134 | Ward receipt writes Transfusion | `IssuingService.RecordWardReceiptAsync` | `IssuingReturnAuthorizationTests.WardReceipt_WithoutTransfusionDocument_IsHardStopped` | A | RISK-BB-106 |
| URS-BB-101 / FRS-BB-135 | Product-billing catalog writes require admin.config.edit or admin.config.activate in Application | `PRODBILL-CREATE-PERM`, `PRODBILL-UPD-PERM`, `PRODBILL-ACT-PERM`, `PRODBILL-DEACT-PERM` | `ProductBillingAuthorizationRuleTests`; `ProductBillingAuthorizationTests` | D,I | RISK-BB-107 |
| URS-BB-102 / FRS-BB-136 | Directed-to-allogeneic conversion writes ProductStatus | `InventoryService.ConvertDirectedToAllogeneicAsync` | `InventoryServiceTests.ConvertDirected_FromQuarantine_ClearsReservation` | A | RISK-BB-108 |
| URS-BB-103 / FRS-BB-137 | Test/service-billing catalog writes require admin.config.edit or admin.config.activate in Application | `TSBILL-CREATE-PERM`, `TSBILL-UPD-PERM`, `TSBILL-ACT-PERM`, `TSBILL-DEACT-PERM` | `TestServiceBillingAuthorizationRuleTests`; `TestServiceBillingAuthorizationTests` | D,I | RISK-BB-109 |
| URS-BB-104 / FRS-BB-138 | Ordering-provider catalog writes require admin.config.edit or admin.config.activate in Application | `ORDPROV-CREATE-PERM`, `ORDPROV-UPD-PERM`, `ORDPROV-ACT-PERM`, `ORDPROV-DEACT-PERM` | `OrderingProviderAuthorizationRuleTests`; `OrderingProviderAuthorizationTests` | D,I | RISK-BB-111 |
| URS-BB-105 / FRS-BB-139 | Directory user create/update and role create write UserRole | `UserAdminService` | `UserAdminAuthorizationTests.CreateAndUpdate_WriteUserRole` | A | RISK-BB-112 |
| URS-BB-106 / FRS-BB-140 | Ordering-location catalog writes require admin.config.edit or admin.config.activate in Application | `ORDLOC-CREATE-PERM`, `ORDLOC-UPD-PERM`, `ORDLOC-ACT-PERM`, `ORDLOC-DEACT-PERM` | `OrderingLocationAuthorizationRuleTests`; `OrderingLocationAuthorizationTests` | D,I | RISK-BB-113 |
| URS-BB-107 / FRS-BB-141 | Antibody panel-lot create writes TestChange | `AntibodyPanelLotAdminService` | `AntibodyPanelLotAdminTests.Create_WithCellAndAntigen_WritesAudit_AndDoesNotIdentify` | A | RISK-BB-114 |
| URS-BB-108 / FRS-BB-142 | Charge review/cancel/export require billing.review, billing.cancel, or billing.export in Application | `BILL-REV-PERM`, `BILL-CXL-PERM`, `BILL-EXP-PERM` | `BillingAuthorizationRuleTests`; `BillingAuthorizationTests` | D,I | RISK-BB-115 |
| URS-BB-109 / FRS-BB-143 | Inventory-location catalog writes require admin.config.edit or admin.config.activate in Application | `INVLOC-CREATE-PERM`, `INVLOC-UPD-PERM`, `INVLOC-ACT-PERM`, `INVLOC-DEACT-PERM` | `InventoryLocationAuthorizationRuleTests`; `InventoryLocationAuthorizationTests` | D,I | RISK-BB-116 |
| URS-BB-110 / FRS-BB-144 | Inventory-location create/update write Configure | `InventoryLocationAdminService` | `InventoryLocationAuthorizationTests.CreateAndUpdate_WriteConfigure` | A | RISK-BB-117 |
| URS-BB-111 / FRS-BB-145 | Facility-policy update requires admin.config.edit in Application | `FACPOL-UPD-PERM` | `FacilityPolicyAuthorizationRuleTests`; `FacilityPolicyAuthorizationTests` | D,I | RISK-BB-118 |
| URS-BB-112 / FRS-BB-146 | Charge-code create/update write Configure | `ChargeCodeAdminService` | `ChargeCodeAuthorizationTests.CreateAndUpdate_WriteConfigure` | A | RISK-BB-119 |
| URS-BB-113 / FRS-BB-147 | Lookback DIN search and recipient traceback require lookback.manage in Application | `LK-FIND-PERM`, `LK-TRACE-PERM` | TEST-BB-023; TEST-BB-024 | D,I | RISK-BB-120 |
| URS-BB-114 / FRS-BB-148 | Charge-rule create/update write Configure | `ChargeRuleAdminService` | `ChargeRuleAuthorizationTests.CreateAndUpdate_WriteConfigure` | A | RISK-BB-121 |
| URS-BB-115 / FRS-BB-149 | Product-billing create/update write Configure | `ProductBillingAdminService` | `ProductBillingAuthorizationTests.CreateAndUpdate_WriteConfigure` | A | RISK-BB-122 |
| URS-BB-116 / FRS-BB-150 | Test/service-billing create/update write Configure | `TestServiceBillingAdminService` | `TestServiceBillingAuthorizationTests.CreateAndUpdate_WriteConfigure` | A | RISK-BB-123 |
| URS-BB-117 / FRS-BB-151 | Ordering-provider create/update write Configure | `OrderingProviderAdminService` | `OrderingProviderAuthorizationTests.CreateAndUpdate_WriteConfigure` | A | RISK-BB-124 |
| URS-BB-118 / FRS-BB-152 | Ordering-location create/update write Configure | `OrderingLocationAdminService` | `OrderingLocationAuthorizationTests.CreateAndUpdate_WriteConfigure` | A | RISK-BB-125 |
| URS-BB-119 / FRS-BB-153 | Patient demographic update writes PatientAccess | `PatientService.UpdateAsync` | `PatientServiceTests.Update_WritesPatientAccess` | A | RISK-BB-126 |
| URS-BB-120 / FRS-BB-154 | Charge review/cancel write Billing; export writes Export | `BillingService` | `BillingAuthorizationTests.ReviewAndCancel_WriteBilling`; `BillingAuthorizationTests.Export_WritesExport` | A | RISK-BB-127 |
| URS-BB-121 / FRS-BB-155 | HL7 value-translation replace writes Interface | `InterfaceTranslationAdminService` | `InterfaceTranslationAuthorizationTests.Replace_WritesInterface` | A | RISK-BB-128 |
| URS-BB-122 / FRS-BB-156 | Patient create writes PatientAccess | `PatientService.CreateAsync` | `PatientServiceTests.Create_WritesPatientAccess` | A | RISK-BB-129 |
| URS-BB-123 / FRS-BB-157 | Workspace visit create/update write PatientAccess | `EncounterService` | `EncounterServiceAuthorizationTests.CreateAndUpdate_WritePatientAccess` | A | RISK-BB-130 |
| URS-BB-124 / FRS-BB-158 | Panel entry forms label Calculated vs typed Manual | `ResultSourceEntryCopy`; `TestResultEntryPanel` | `ResultSourceEntryCopyTests` | A | RISK-BB-131 |
| URS-BB-125 / FRS-BB-159 | Typed specimen entry labels Manual source | `ResultSourceEntryCopy`; `PatientDetail` | `ResultSourceEntryCopyTests` | A | RISK-BB-132 |
| URS-BB-126 / FRS-BB-160 | First label print writes Print | `PrintService.CreateJobAsync` | `Phase6PrintingTests.PrintSpecimenLabel_WritesPrint` | A | RISK-BB-133 |
| URS-BB-127 / FRS-BB-161 | ABID workup lifecycle writes Antibody | `AntibodyIdentificationService` | `AntibodyIdentificationWorkupTests.CreateWorkup_WritesAntibody` | A | RISK-BB-134 |
| URS-BB-128 / FRS-BB-162 | Deviation create/status update write Deviation | `DeviationService` | `DeviationServiceTests.CreateAndUpdateStatus_WriteDeviation` | A | RISK-BB-135 |
| URS-BB-129 / FRS-BB-163 | Reaction investigation open/update write ReactionInvestigation | `ReactionInvestigationService` | `ReactionInvestigationServiceTests.OpenAndUpdate_WriteReactionInvestigation` | A | RISK-BB-136 |
| URS-BB-130 / FRS-BB-164 | Verify/correct/submit/invalidate feedback names source | `ResultSourceEntryCopy`; `PatientDetail` | `ResultSourceEntryCopyTests` | A | RISK-BB-137 |
| URS-BB-131 / FRS-BB-165 | Lookback recall/attempt write Lookback with ids | `LookbackService` | `LookbackSearchAuthorizationTests.RecallAndRecordAttempt_WriteLookback` | A | RISK-BB-138 |
| URS-BB-132 / FRS-BB-166 | Submit/invalidate audits include ResultSource | `ResultService` | `ResultLifecycleTests` submit and invalidate assertions | A | RISK-BB-139 |
| URS-BB-133 / FRS-BB-167 | Verify and re-entry-after-invalidate audits include ResultSource | `ResultService` | `ResultLifecycleTests.ReenterAfterInvalidate_WritesSourceOnOldAndNew` | A | RISK-BB-140 |
| URS-BB-134 / FRS-BB-168 | Unit retype record includes interpreted ABO/Rh on Result and Verify | `ProductRetypeService` | `ProductRetypeServiceTests.Record_WriteInterpretedType` | A | RISK-BB-141 |
| URS-BB-135 / FRS-BB-169 | Unit retype record feedback names interpreted ABO/Rh | `ProductRetypeEntryCopy`; `ProductRetypeEntryPanel` | `ProductRetypeEntryCopyTests` | A | RISK-BB-142 |
| URS-BB-136 / FRS-BB-170 | Compatibility XM save feedback names method and result | `CrossmatchEntryCopy`; `Compatibility` | `CrossmatchEntryCopyTests` | A | RISK-BB-143 |
| URS-BB-137 / FRS-BB-171 | Worklist XM save feedback names source, method, and result | `CrossmatchEntryCopy`; `TestResultEntryPanel` | `CrossmatchEntryCopyTests` | A | RISK-BB-144 |
| URS-BB-138 / FRS-BB-172 | Identity-correction Correct includes CorrectionId | `ComponentIdentityCorrectionService` | `ComponentIdentityCorrectionServiceTests.Correct_WritesCorrectWithCorrectionId` | A | RISK-BB-145 |
| URS-BB-139 / FRS-BB-173 | Verified-ABID Antibody uses history row id | `ResultService.ApplyAntibodyIdentificationResultAsync` | `AntibodyIdentificationTests.VerifyAbid_WritesAntibodyWithHistoryIds` | A | RISK-BB-146 |
| URS-BB-140 / FRS-BB-174 | Workup-complete Antibody uses history row id | `AntibodyIdentificationService.PostHistoryAsync` | `AntibodyIdentificationWorkupTests.Complete_WritesAntibodyWithHistoryId` | A | RISK-BB-147 |
| URS-BB-141 / FRS-BB-175 | Test-rule match at verify writes OrderChange | `RuleEngineService.ApplyTestRulesAsync` | `RulesEngineTests.WeakDRule_WritesOrderChangeOnMatch` | A | RISK-BB-148 |
| URS-BB-142 / FRS-BB-176 | Order-level rule match at create writes OrderChange | `RuleEngineService.PersistOrderLogsAsync` | `RulesEngineTests.NeonatalRule_WritesOrderChangeOnMatch` | A | RISK-BB-149 |
| URS-BB-143 / FRS-BB-177 | Catalog reflex OrderChange uses line id | `ResultService.ApplyReflexRulesAsync` | `ReflexRulesTests.VerifyPositiveAbsc_AddsAbidLine_AndShowsOnWorklist` | A | RISK-BB-250 |
| URS-BB-144 / FRS-BB-178 | Assignment allocate/release includes unit number and DIN | `CompatibilityService` | `Phase4IssuingTests.AllocateAndRelease_WriteAssignmentWithUnitIdentity` | A | RISK-BB-251 |
| URS-BB-145 / FRS-BB-179 | Ward-receipt Transfusion includes unit number and DIN | `IssuingService.RecordWardReceiptAsync` | `Phase4IssuingTests.WardReceipt_WritesTransfusionWithUnitIdentity` | A | RISK-BB-252 |
| URS-BB-146 / FRS-BB-180 | Issue and blocked-issue include unit number and DIN | `IssuingService.IssueUnitAsync` | `Phase4IssuingTests.Issue_WritesIssueWithUnitIdentity` | A | RISK-BB-253 |
| URS-BB-147 / FRS-BB-181 | Interactive API identity is a server-issued session, not `X-User` | `AuthSessionService`; `RequestIdentityResolver`; `AuthSessionMiddleware` | TEST-BB-001; TEST-BB-002; TEST-BB-003 | A,I | RISK-BB-254 |
| URS-BB-148 / FRS-BB-182 | Role or role-permission change revokes sessions and refreshes circuit profile | `UserAdminService`; `UserSession.TryApplyLiveProfile` | TEST-BB-004; TEST-BB-005 | A | RISK-BB-255 |
| URS-BB-149 / FRS-BB-183 | Electronic XM re-reads antibody history immediately before save | `CompatibilityService.EvaluateElectronicEligibilityAsync` | TEST-BB-006 | A,I | RISK-BB-256 |
| URS-BB-150 / FRS-BB-184 | New audit rows carry a SHA-256 hash chain; verify detects edit or gap | `AuditHashChainRule`; `BloodBankDbContext.StampAuditHashChain` | TEST-BB-007; TEST-BB-008 | A,I | RISK-BB-257 |
| URS-BB-151 / FRS-BB-185 | Transfusion documentation matches two patient identity tokens; PPID checkbox removed | `IssuingService.DocumentTransfusionAsync`; `PatientIdentityMatchRule` | TEST-BB-009; TEST-BB-010; TEST-BB-011; TEST-BB-012 | A,I | RISK-BB-258 |
| URS-BB-152 / FRS-BB-186 | Licensed ISBT catalog import replaces placeholders; no invented ICCBBA codes | `IsbtLicensedCatalogImportRule`; `IsbtProductCodeAdminService.ImportLicensedAsync` | TEST-BB-013; TEST-BB-014 | A,I | RISK-BB-014; RISK-BB-259 |
| URS-BB-159 / FRS-BB-193 | Import ICCBBA CSV/TSV/JSON extracts if available; Access/Excel rejected; seed does not revert licensed rows | `IccbbaExtractParser`; `IccbbaExtractDirectory`; `IsbtProductCodeAdminService.ImportExtractFilesAsync` | TEST-BB-031; TEST-BB-032; TEST-BB-033 | A,I | RISK-BB-014; RISK-BB-259; RISK-BB-266 |
| URS-BB-160 / FRS-BB-194 | Admin crossmatch settings and electronic XM minimums | `CrossmatchSettings`; `CrossmatchAttachmentService` | TEST-BB-034; TEST-BB-035 | D,I | |
| URS-BB-161 / FRS-BB-195 | Worklist ABO/Rh, antibody history, and specimen expiry; compatibility MRN/accession pickers | `TestWorklistService`; `TestWorklist.razor`; `Compatibility.razor` | TEST-BB-047 | I | |
| URS-BB-162 / FRS-BB-196 | Inline expected-inbound arrival confirm with product on the packing-list worklist | `ExpectedInboundWorkItemDto`; `Inventory.razor` | TEST-BB-048 | I | |
| URS-BB-163 / FRS-BB-197 | Issue worklists show unit number, type, antibodies, and specimen expiry; Receive prefills ward receipt; issue patient by MRN/name | `IssuingService`; `Issuing.razor` | TEST-BB-049 | I | |
| URS-BB-164 / FRS-BB-198 | Reaction worklist shows MRN, name, unit number, type, antibodies, workup and remainder; deep-link from issue and patient history | `ReactionInvestigationService`; `Reactions.razor` | TEST-BB-050 | I | |
| URS-BB-165 / FRS-BB-199 | HL7 error queue shows control id and type; replay from the row resolves the work item on AA | `Hl7InboundProcessor`; `Hl7.razor` | TEST-BB-051 | I | |
| URS-BB-166 / FRS-BB-200 | Seeded HL7 load posts interface ABSC; worklist verifies the posted value without re-keying | `DatabaseSeeder.SeedHl7DataLoadScenarioAsync`; `TestResultEntryPanel` | TEST-BB-052 | I | |
| URS-BB-167 / FRS-BB-201 | Seeded verify/issue/transfusion charges appear with MRN, unit/test, and queued DFT; no second capture | `DatabaseSeeder.SeedBillingCaptureScenarioAsync`; `BillingService` | TEST-BB-053 | I | |
| URS-BB-168 / FRS-BB-202 | Test worklist shows eXM eligibility and opens the ABID workup without leaving the bench list | `TestWorklistService`; `TestWorklist.razor` | TEST-BB-054 | I | |
| URS-BB-169 / FRS-BB-203 | Quarantine board shows product and retype mismatch; release from the row with existing second verifier | `InventoryService`; `Inventory.razor` | TEST-BB-055 | I | |
| URS-BB-170 / FRS-BB-204 | Outstanding issued board shows unit number and patient; return and transfusion prefill from the row | `IssuingService`; `Issuing.razor` | TEST-BB-056 | I | |
| URS-BB-171 / FRS-BB-205 | Reaction remainder is quarantined after a completed transfusion; worklist shows labeled unit type and first workup hold | `ReactionInvestigationService`; `Reactions.razor` | TEST-BB-057 | I | |
| URS-BB-172 / FRS-BB-206 | HL7 error queue and message log show PID MRN and name | `Hl7MessageIdentity`; `Hl7.razor` | TEST-BB-058 | I | |
| URS-BB-173 / FRS-BB-207 | Inbound RAS documents transfusion on an issued unit; product history shows HL7-BPAM | `InterfaceTransfusionService`; `PatientProductHistoryService`; `SeedHl7BpamDataLoadScenarioAsync` | TEST-BB-059 | I | |
| URS-BB-174 / FRS-BB-208 | Review queue keeps reviewed charges until export; inbound RAS captures transfusion charge | `BillingService`; `InterfaceTransfusionService`; `Billing.razor` | TEST-BB-060 | I | |
| URS-BB-175 / FRS-BB-209 | Pending worklist and patient Tests tab show posted result and Verify for interface/instrument rows | `TestWorkItemDto`; `TestWorklist.razor`; `PatientDetail.razor` | TEST-BB-061 | I | |
| URS-BB-176 / FRS-BB-210 | Discrepancy and operational-hold boards show product; locate, inspect, and release-hold from the row | `InventoryService`; `Inventory.razor` | TEST-BB-062 | I | |
| URS-BB-177 / FRS-BB-211 | Retrospective XM board prefills Record crossmatch with patient, issued unit, and specimen | `IssuingService`; `Issuing.razor`; `Compatibility.razor` | TEST-BB-063 | I | |
| URS-BB-178 / FRS-BB-212 | Reaction board badges labeled ABO/Rh incompatibility and shows issue XM context | `ReactionInvestigationService`; `Reactions.razor` | TEST-BB-064 | I | |
| URS-BB-179 / FRS-BB-213 | HL7 error queue shows placer/test/unit; Send vs Replay by direction; outbound AA resolves the row | `Hl7MessageIdentity`; `Hl7OutboundSender`; `Hl7.razor` | TEST-BB-065 | I | |
| URS-BB-180 / FRS-BB-214 | Patient Orders tab shows posted HL7 result and Verify | `OrderService`; `PatientDetail.razor` | TEST-BB-066 | I | |
| URS-BB-181 / FRS-BB-215 | One charge per verify/issue/transfusion when a catalog mapping exists | `BillingService`; `DatabaseSeeder` | TEST-BB-067 | I | |
| URS-BB-182 / FRS-BB-216 | Pending ABO/Rh worklist rows show historical type discrepancy before verify | `TestWorklistService`; `TestWorklist.razor`; `PatientDetail.razor` | TEST-BB-068 | I | |
| URS-BB-183 / FRS-BB-217 | Inventory page lists pending product retype and records it inline | `Inventory.razor`; `ProductRetypeService` | TEST-BB-069 | I | |
| URS-BB-184 / FRS-BB-218 | Issuing page lists reserved units and prefills Issue from the row | `IssuingService`; `Issuing.razor`; `Compatibility.razor` | TEST-BB-070 | I | |
| URS-BB-185 / FRS-BB-219 | Reaction board badges repeat ABO/Rh vs current and labeled type | `ReactionInvestigationService`; `Reactions.razor` | TEST-BB-071 | I | |
| URS-BB-186 / FRS-BB-220 | HL7 message log shows placer/test/unit and links the patient | `Hl7MessageIdentity`; `Hl7.razor` | TEST-BB-072 | I | |
| URS-BB-187 / FRS-BB-221 | Product history shows RAS-loaded volume, location, and transfusionist | `PatientProductHistoryService`; `PatientDetail.razor` | TEST-BB-073 | I | |
| URS-BB-188 / FRS-BB-222 | Licensed ICCBBA extract import is an admin dialog | `AdminIsbtProductCodes.razor`; `IsbtLicensedCatalogImportRule` | TEST-BB-013; TEST-BB-014 | D,I | OCD-004 open |
| URS-BB-189 / FRS-BB-223 | Electronic XM off until Facility Policy | `FacilityPolicyService`; `ElectronicCrossmatchEligibilityService` | TEST-BB-074; TEST-BB-046 | I | OCD-006 closed |
| URS-BB-190 / FRS-BB-224 | Result-sourced antigen stays unless immuno.override | `ImmunoAuthorizationRule`; `ImmunohematologyService` | TEST-BB-075; TEST-BB-076 | D,I | OCD-022 closed |
| URS-BB-191 / FRS-BB-225 | Second-verifier flags remain optional | `FacilityPolicyCatalog`; `DualIdentificationRule` | TEST-BB-012; TEST-BB-077 | D,I | OCD-008 closed |
| URS-BB-192 / FRS-BB-226 | Attach modification actions to a product order | `OrderService`; `OrderActionValidator` | TEST-BB-078; TEST-BB-080 | D,I | |
| URS-BB-193 / FRS-BB-227 / FRS-BB-229 | Order-linked 1:1 result is Assigned; issue blocked while pending | `BloodProductModificationService`; `IssuingService` | TEST-BB-081; TEST-BB-082; TEST-BB-084 | D,I | Exception to FRS-BB-062 quarantine |
| URS-BB-194 / FRS-BB-228 | Action completion captures action billing and DFT | `BillingService`; `ActionBilling` | TEST-BB-081; TEST-BB-083 | D,I | |
| URS-BB-196 / FRS-BB-231 | Antigen-neg RBC stays selectable and reserve requires a privileged override | `CompatibilityService`; `PatientAllocationService` | TEST-BB-041; TEST-BB-085 | I | Does not claim AABB compliance |
| URS-BB-197 / FRS-BB-232 | Return cancels open issue charges and warns when one is already exported | `BillingService`; `IssuingEndpoints` | TEST-BB-086 | I | Does not claim AABB compliance |
| URS-BB-198 / FRS-BB-233 | Reaction workup saves when remainder cannot be quarantined | `ReactionInvestigationService` | TEST-BB-087 | I | Does not claim AABB compliance |
| URS-BB-199 / FRS-BB-234 | DIN recall notifies once for an issued or transfused component | `LookbackService` | TEST-BB-088 | I | Does not claim AABB compliance |
| URS-BB-200 / FRS-BB-235 | Interface replay stays off when Replay allowed is unchecked | `Hl7InboundProcessor` | TEST-BB-089 | I | Does not claim AABB compliance |
| URS-BB-201 / FRS-BB-236 | ORU links a named accepted specimen and posts | `Hl7InboundProcessor` | TEST-BB-090 | I | Does not claim AABB compliance |
| URS-BB-202 / FRS-BB-237 | Invalidation cancels open test charges and warns when one is already exported | `BillingService`; `ResultEndpoints` | TEST-BB-091 | I | Does not claim AABB compliance |
| URS-BB-203 / FRS-BB-238 | Posted ABO/Rh discrepancy verify opens the existing override | `AboRhDeltaRule`; `TestResultEntryPanel`; `ResultEndpoints` | TEST-BB-092, TEST-BB-1613, TEST-BB-1614 | D, Api, I | Does not claim AABB compliance |
| URS-BB-204 / FRS-BB-239 | Expected inbound can return a refused unit to the supplier | `ReceiveAppearanceRule`; `Inventory.razor` | TEST-BB-093 | D | Does not claim AABB compliance |
| URS-BB-205 / FRS-BB-240 | Ready to issue marks red cells that still need a second ABO/Rh | `IssuingService`; `Issuing.razor` | TEST-BB-094 | I | Does not claim AABB compliance |
| URS-BB-206 / FRS-BB-241 | Closed fatality stays on the reaction board until CBER and the written report are recorded | `ReactionFatalityFollowUpRule`; `Reactions.razor` | TEST-BB-095 | D | Does not claim AABB compliance |
| URS-BB-207 / FRS-BB-242 | Pending lookback calls stay on the page without another DIN search | `LookbackService`; `Lookback.razor` | TEST-BB-096 | I | Does not claim AABB compliance |
| URS-BB-208 / FRS-BB-243 | An HL7 error can be cleared without replaying the message | `Hl7InboundProcessor`; `Hl7.razor` | TEST-BB-097 | I | Does not claim AABB compliance |
| URS-BB-209 / FRS-BB-244 | An inbound order keeps a stated STAT, ASAP, timed, or pre-op priority | `Hl7OrmMapper`; `Hl7InboundProcessor` | TEST-BB-098 | I | Does not claim AABB compliance |
| URS-BB-210 / FRS-BB-245 | A completed-action charge names the action and unit | `BillingService`; `Billing.razor` | TEST-BB-099 | I | Does not claim AABB compliance |
| URS-BB-211 / FRS-BB-246 | Rush test orders stay above newer routine work | `TestWorklistService`; `TestWorklist.razor` | TEST-BB-100 | I | Does not claim AABB compliance |
| URS-BB-212 / FRS-BB-247 | A near-expiry unit can be discarded from the inventory row | `Inventory.razor`; `InventoryService` | TEST-BB-101 | I | Does not claim AABB compliance |
| URS-BB-213 / FRS-BB-248 | An issued-unit return records inspection and cannot restore a failed inspection to available stock | `Issuing.razor`; `IssuingService` | TEST-BB-102 | I | Does not claim AABB compliance |
| URS-BB-214 / FRS-BB-249 | Close is withheld until the reaction workup checklist is recorded | `Reactions.razor`; `ReactionInvestigationService` | TEST-BB-103 | I | Does not claim AABB compliance |
| URS-BB-215 / FRS-BB-250 | A lookback call cannot be completed without a physician, or marked not applicable without a note | `LookbackService`; `Lookback.razor` | TEST-BB-104 | I | Does not claim AABB compliance |
| URS-BB-216 / FRS-BB-251 | An outbound HL7 message is not sent again after its retry limit | `Hl7OutboundSender`; `Hl7.razor` | TEST-BB-105 | I | Does not claim AABB compliance |
| URS-BB-217 / FRS-BB-252 | A sparse ADT does not clear name, date of birth, or sex | `Hl7InboundProcessor.ApplyPresentDemographics` | TEST-BB-106 | I | Does not claim AABB compliance |
| URS-BB-218 / FRS-BB-253 | Cancelling a charge withholds an unsent DFT | `BillingService`; `Hl7OutboundSender`; `Hl7.razor` | TEST-BB-107 | I | Does not claim AABB compliance |
| URS-BB-219 / FRS-BB-254 | An unusable specimen does not offer Verify | `TestWorkItemDto`; `TestResultEntryPanel` | TEST-BB-108 | I | Does not claim AABB compliance |
| URS-BB-220 / FRS-BB-255 | An outdated unit is not released by a matching retype | `ProductRetypeService.ConfirmRetype`; pending retype board | TEST-BB-109 | I | Does not claim AABB compliance |
| URS-BB-221 / FRS-BB-256 | A reserved unit is not offered for issue when the current specimen cannot be used | `IssuingService.ListReadyToIssueAllocationsAsync`; `Issuing.razor` | TEST-BB-110 | I | Does not claim AABB compliance |
| URS-BB-222 / FRS-BB-257 | A fatality CBER notification and written report are each recorded once | `ReactionInvestigationService`; `Reactions.razor` | TEST-BB-111 | I | Does not claim AABB compliance |
| URS-BB-223 / FRS-BB-258 | A lookback call names the current recipient after an earlier return | `LookbackService.SelectConsigneeIssue` | TEST-BB-112 | I | Does not claim AABB compliance |
| URS-BB-224 / FRS-BB-259 | An HL7 message that already applied is not replayed | `Hl7InboundProcessor.ReplayAsync`; `Hl7.razor` | TEST-BB-113 | I | Does not claim AABB compliance |
| URS-BB-225 / FRS-BB-260 | An interface result is not posted on a cancelled or discontinued order | `InterfaceResultAcceptanceRule.EvaluateOrder`; `Hl7InboundProcessor.HandleOruAsync` | TEST-BB-114 | I | Does not claim AABB compliance |
| URS-BB-226 / FRS-BB-261 | A reviewed charge is not exported until its DFT is accepted | `BillingDftExportRule`; `BillingService.ExportAsync`; `Billing.razor` | TEST-BB-115 | I | Does not claim AABB compliance |
| URS-BB-227 / FRS-BB-262 | A held order does not take a result | `OrderControlRule.BlocksResultEntry`; `TestWorklistService`; `ResultService` | TEST-BB-116 | I | Does not claim AABB compliance |
| URS-BB-228 / FRS-BB-263 | An outdated expected unit is not received | `InventoryService.ReceiveExpectedUnitAsync`; `Inventory.razor`; `UnitDetail.razor` | TEST-BB-117 | I | Does not claim AABB compliance |
| URS-BB-229 / FRS-BB-264 | An outdated reserved unit is not offered for issue | `IssuingService.ListReadyToIssueAllocationsAsync`; `Issuing.razor`; `PatientChartProductsTab.razor` | TEST-BB-118 | I | Does not claim AABB compliance |
| URS-BB-230 / FRS-BB-265 | Fatal severity starts fatality follow-up | `ReactionInvestigationService.UpdateAsync`; `Reactions.razor` | TEST-BB-119 | I | Does not claim AABB compliance |
| URS-BB-231 / FRS-BB-266 | A finished lookback call is not changed | `LookbackService.RecordAttemptAsync`; `Lookback.razor` | TEST-BB-120 | I | Does not claim AABB compliance |
| URS-BB-232 / FRS-BB-267 | An errored inbound copy is not replayed after that control id applied | `Hl7InboundProcessor.ReplayAsync`; `Hl7.razor` | TEST-BB-121 | I | Does not claim AABB compliance |
| URS-BB-233 / FRS-BB-268 | Compatible units list this patient's restricted units first, then ABO/Rh-identical stock | `ProductSelectionOrder`; `PatientAllocationService.ListCompatibleUnitsAsync`; patient chart unit pickers | TEST-BB-122 | D,I | Does not claim AABB compliance |
| URS-BB-234 / FRS-BB-269 | An outdated unit is not offered on the compatible-unit list | `PatientAllocationService.ListCompatibleUnitsAsync`; `BloodUnitExpirationRule` | TEST-BB-123 | I | Does not claim AABB compliance |
| URS-BB-235 / FRS-BB-270 | A unit inside the facility near-expiry window is marked on the compatible-unit list | `PatientAllocationService.ListCompatibleUnitsAsync`; `BloodUnitExpirationRule`; patient chart unit pickers | TEST-BB-124 | I | Does not claim AABB compliance |
| URS-BB-236 / FRS-BB-271 | A unit that fails an active unit special requirement is not offered | `SpecialTransfusionRequirementRule.FailsUnitSelection`; `PatientAllocationService.ListCompatibleUnitsAsync` | TEST-BB-125 | D,I | Does not claim AABB compliance |
| URS-BB-237 / FRS-BB-272 | The chart names the specimen the issue gate will read | `CurrentSpecimenBanner`; `PatientChartHeader` | TEST-BB-126 | D | Does not claim AABB compliance |
| URS-BB-238 / FRS-BB-273 | A current compatible crossmatch is listed ahead of an unmatched unit in the same group | `CrossmatchValidityRule.IsCurrentCompatible`; `PatientAllocationService.ListCompatibleUnitsAsync`; patient chart unit pickers | TEST-BB-127 | D,I | Does not claim AABB compliance |
| URS-BB-239 / FRS-BB-274 | The chart says when red-cell issue needs a second concordant ABO/Rh | `SecondAboDeterminationRule.MissingCellularIssueNotice`; `PatientChartHeader` | TEST-BB-128 | D | Does not claim AABB compliance |
| URS-BB-240 / FRS-BB-275 | An incompatible crossmatch is listed after an unmatched unit in the same group | `CrossmatchValidityRule.CountsAsIncompatible`; `PatientAllocationService.ListCompatibleUnitsAsync`; patient chart unit pickers | TEST-BB-129 | D,I | Does not claim AABB compliance |
| URS-BB-241 / FRS-BB-276 | The chart header shows why electronic crossmatch is not eligible | `ElectronicCrossmatchBanner.Notice`; `PatientChartHeader` | TEST-BB-130 | D | Does not claim AABB compliance. OCD-001 closed 2026-10-02: history still blocks |
| URS-BB-242 / FRS-BB-277 | Ready to issue marks an open antibody-identification workup | `AntibodyIdentificationHistoryPostRule.ReadyToIssueNotice`; `IssuingService.ListReadyToIssueAllocationsAsync`; `Issuing.razor` | TEST-BB-131 | D,I | Does not claim AABB compliance |
| URS-BB-243 / FRS-BB-278 | Ready to issue marks a unit inside the issue near-expiry window | `BloodUnitExpirationRule.IsNearExpiry`; `IssuingService.ListReadyToIssueAllocationsAsync`; `Issuing.razor` | TEST-BB-132 | I | Does not claim AABB compliance |
| URS-BB-244 / FRS-BB-279 | Ready to issue shows why electronic crossmatch is not eligible | `ElectronicCrossmatchBanner.Notice`; `IssuingService.ListReadyToIssueAllocationsAsync`; `Issuing.razor` | TEST-BB-133 | I | Does not claim AABB compliance. OCD-001 closed 2026-10-02: history still blocks |
| URS-BB-245 / FRS-BB-280 | Ready to issue shows when a reserved unit still needs a compatible crossmatch | `CrossmatchValidityRule.DescribeReadyToIssue`; `IssuingService.ListReadyToIssueAllocationsAsync`; `Issuing.razor` | TEST-BB-134 | D, I | Does not claim AABB compliance. Emergency release and the issue gate are unchanged |
| URS-BB-246 / FRS-BB-281 | Ready to issue shows when a reserved unit fails a unit-fact special requirement | `SpecialTransfusionRequirementRule.ReadyToIssueNotice`; `IssuingService.ListReadyToIssueAllocationsAsync`; `Issuing.razor` | TEST-BB-135 | D, I | Does not claim AABB compliance. The issue gate is unchanged |
| URS-BB-247 / FRS-BB-282 | Ready to issue shows when a reserved unit is not antigen-negative | `BloodAttributeCompatibilityRule.ReadyToIssueNotice`; `IssuingService.ListReadyToIssueAllocationsAsync`; `Issuing.razor` | TEST-BB-136 | D, I | Does not claim AABB compliance. The override and issue gate are unchanged |
| URS-BB-248 / FRS-BB-283 | Ready to issue shows an unresolved ABO/Rh discrepancy | `IssueGate.DescribeAboRhDiscrepancy`; `IssuingService.ListReadyToIssueAllocationsAsync`; `Issuing.razor` | TEST-BB-137 | D, I | Does not claim AABB compliance. The issue gate is unchanged |
| URS-BB-249 / FRS-BB-284 | The patient chart shows when the current ABO/Rh disagrees with history | `IssueGate.PatientBannerNotice`; `PatientChartHeader.razor` | TEST-BB-138 | D | Does not claim AABB compliance. The product-specific hard stop stays on issue |
| URS-BB-250 / FRS-BB-285 | The patient chart shows a recorded transfusion reaction | `ReactionHistoryBanner.Notice`; `PatientChartHeader.razor` | TEST-BB-139 | D | Does not claim AABB compliance. Issue eligibility is unchanged |
| URS-BB-251 / FRS-BB-286 | Ready to issue shows a recorded transfusion reaction | `ReactionHistoryBanner.Notice`; `IssuingService.ListReadyToIssueAllocationsAsync`; `Issuing.razor` | TEST-BB-140 | I | Does not claim AABB compliance. Issue eligibility is unchanged |
| URS-BB-252 / FRS-BB-287 | The issue form repeats the Ready to issue marks for the selected unit | `ReadyToIssueFormCue.Notices`; `Issuing.razor` | TEST-BB-141 | A | Does not claim AABB compliance. Issue eligibility is unchanged |
| URS-BB-253 / FRS-BB-288 | Ready to issue shows when a reserved unit is this patient's autologous or directed unit | `ProductSelectionOrder.RestrictedUnitCue`; `IssuingService.ListReadyToIssueAllocationsAsync`; `Issuing.razor` | TEST-BB-142 | I | Does not claim AABB compliance. The issue gate still refuses another patient's restricted unit |
| URS-BB-254 / FRS-BB-289 | Ready to issue shows the product name of a reserved unit | `IssuingService.ListReadyToIssueAllocationsAsync`; `ReadyToIssueFormCue.Notices`; `Issuing.razor` | TEST-BB-143 | I | Does not claim AABB compliance. Issue eligibility is unchanged |
| URS-BB-255 / FRS-BB-290 | Issued, in-transit, and retrospective rows show the product name | `IssuingService.ListOutstandingIssuedAsync`; `IssuingService.ListInTransitAsync`; `IssuingService.ListPendingRetrospectiveCrossmatchesAsync`; `Issuing.razor` | TEST-BB-144 | I | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-256 / FRS-BB-291 | Ready to issue shows when a reserved unit expires | `IssuingService.ListReadyToIssueAllocationsAsync`; `ReadyToIssueFormCue.ExpirationNotice`; `Issuing.razor` | TEST-BB-145 | I | Does not claim AABB compliance. The near-expiry mark and the outdated hard stop are unchanged |
| URS-BB-257 / FRS-BB-292 | Issued, in-transit, and retrospective rows show when the unit expires | `IssuingService.ListOutstandingIssuedAsync`; `IssuingService.ListInTransitAsync`; `IssuingService.ListPendingRetrospectiveCrossmatchesAsync`; `Issuing.razor` | TEST-BB-146 | I | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-258 / FRS-BB-293 | The patient product list and unit choices show the expiration time | `PatientAllocationService.ListActiveAsync`; `ReadyToIssueFormCue.ExpirationNotice`; `PatientChartProductsTab.razor` | TEST-BB-147 | I | Does not claim AABB compliance. Allocation and issue eligibility are unchanged |
| URS-BB-259 / FRS-BB-294 | Ready to issue shows the unit ABO/Rh beside the patient type | `IssuingService.ListReadyToIssueAllocationsAsync`; `ReadyToIssueFormCue.UnitTypeNotice`; `Issuing.razor` | TEST-BB-148 | I | Does not claim AABB compliance. Issue eligibility is unchanged |
| URS-BB-260 / FRS-BB-295 | Issued, in-transit, and retrospective rows show the unit ABO/Rh beside the patient type | `IssuingService.ListOutstandingIssuedAsync`; `IssuingService.ListInTransitAsync`; `IssuingService.ListPendingRetrospectiveCrossmatchesAsync`; `ReadyToIssueFormCue.UnitTypeNotice`; `Issuing.razor` | TEST-BB-149 | I | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-261 / FRS-BB-296 | The patient product list shows the unit ABO/Rh | `PatientAllocationService.ListActiveAsync`; `PatientChartProductsTab.razor` | TEST-BB-150 | I | Does not claim AABB compliance. Allocation and issue eligibility are unchanged |
| URS-BB-262 / FRS-BB-297 | Ready to issue shows when a current compatible crossmatch expires | `CrossmatchValidityRule.CurrentCompatibleExpiresUtc`; `IssuingService.ListReadyToIssueAllocationsAsync`; `ReadyToIssueFormCue.CrossmatchExpirationNotice`; `Issuing.razor` | TEST-BB-151 | I | Does not claim AABB compliance. Issue eligibility is unchanged |
| URS-BB-263 / FRS-BB-298 | Ready to issue shows the storage location of a reserved unit | `IssuingService.ListReadyToIssueAllocationsAsync`; `ReadyToIssueFormCue.StorageLocationNotice`; `Issuing.razor` | TEST-BB-152 | I | Does not claim AABB compliance. Issue eligibility is unchanged |
| URS-BB-264 / FRS-BB-299 | The patient product list and unit choices show the storage location | `PatientAllocationService.ListActiveAsync`; `PatientAllocationService.ListCompatibleUnitsAsync`; `Ui.CompatibleUnitChoiceLabel`; `PatientChartProductsTab.razor` | TEST-BB-153 | I | Does not claim AABB compliance. Allocation and issue eligibility are unchanged |
| URS-BB-265 / FRS-BB-300 | Ready to issue shows the accession of the current specimen | `IssuingService.ListReadyToIssueAllocationsAsync`; `ReadyToIssueFormCue.SpecimenAccessionNotice`; `Issuing.razor` | TEST-BB-154 | I | Does not claim AABB compliance. Issue eligibility is unchanged |
| URS-BB-266 / FRS-BB-301 | In-transit and issued rows show the specimen accession | `IssuingService.ListInTransitAsync`; `IssuingService.ListOutstandingIssuedAsync`; `ReadyToIssueFormCue.SpecimenAccessionNotice`; `Issuing.razor` | TEST-BB-155 | I | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-267 / FRS-BB-302 | Issued, in-transit, and retrospective rows show when a current compatible crossmatch expires | `IssuingService.ListPendingRetrospectiveCrossmatchesAsync`; `IssuingService.ListInTransitAsync`; `IssuingService.ListOutstandingIssuedAsync`; `CrossmatchValidityRule.CurrentCompatibleExpiresUtc`; `ReadyToIssueFormCue.CrossmatchExpirationNotice`; `Issuing.razor` | TEST-BB-156 | I | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-268 / FRS-BB-303 | Allocated products show when a current compatible crossmatch expires | `PatientAllocationService.ListActiveAsync`; `CrossmatchValidityRule.CurrentCompatibleExpiresUtc`; `PatientChartProductsTab.razor` | TEST-BB-157 | I | Does not claim AABB compliance. Allocation and issue eligibility are unchanged |
| URS-BB-269 / FRS-BB-304 | Unit choices show when a current compatible crossmatch expires | `PatientAllocationService.ListCompatibleUnitsAsync`; `CrossmatchValidityRule.CurrentCompatibleExpiresUtc`; `Ui.CompatibleUnitChoiceLabel`; `PatientChartProductsTab.razor`; `PatientChartOrdersTab.razor` | TEST-BB-158 | I | Does not claim AABB compliance. Allocation and issue eligibility are unchanged |
| URS-BB-270 / FRS-BB-305 | Issued, in-transit, and retrospective rows show the latest crossmatch result | `IssuingService.ListPendingRetrospectiveCrossmatchesAsync`; `IssuingService.ListInTransitAsync`; `IssuingService.ListOutstandingIssuedAsync`; `ReadyToIssueFormCue.CrossmatchWorklistNotice`; `Issuing.razor` | TEST-BB-159 | I | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-271 / FRS-BB-306 | Allocated products show the latest crossmatch result | `PatientAllocationService.ListActiveAsync`; `PatientChartProductsTab.razor` | TEST-BB-160 | I | Does not claim AABB compliance. Allocation and issue eligibility are unchanged |
| URS-BB-272 / FRS-BB-307 | Ready to issue shows the latest crossmatch result and the issue form repeats it | `IssuingService.ListReadyToIssueAllocationsAsync`; `ReadyToIssueFormCue.CrossmatchWorklistNotice`; `Issuing.razor` | TEST-BB-161 | I | Does not claim AABB compliance. Issue eligibility is unchanged |
| URS-BB-273 / FRS-BB-308 | Unit choices show the latest crossmatch result | `PatientAllocationService.ListCompatibleUnitsAsync`; `Ui.CompatibleUnitChoiceLabel`; `PatientChartProductsTab.razor`; `PatientChartOrdersTab.razor` | TEST-BB-162 | I | Does not claim AABB compliance. Allocation and issue eligibility are unchanged |
| URS-BB-274 / FRS-BB-309 | Product history shows the latest crossmatch result | `PatientProductHistoryService.ListByPatientAsync`; `PatientChartProductHistoryTab.razor` | TEST-BB-163 | I | Does not claim AABB compliance. Allocation and issue eligibility are unchanged |
| URS-BB-275 / FRS-BB-310 | Product history shows the specimen accession linked to an issue | `PatientProductHistoryService.ListByPatientAsync`; `PatientChartProductHistoryTab.razor` | TEST-BB-164 | I | Does not claim AABB compliance. Allocation and issue eligibility are unchanged |
| URS-BB-276 / FRS-BB-311 | Product history shows when the unit expires | `PatientProductHistoryService.ListByPatientAsync`; `PatientChartProductHistoryTab.razor` | TEST-BB-165 | I | Does not claim AABB compliance. Allocation and issue eligibility are unchanged |
| URS-BB-277 / FRS-BB-312 | Product history shows who performed each event | `PatientProductHistoryService.ListByPatientAsync`; `PatientChartProductHistoryTab.razor` | TEST-BB-166 | I | Does not claim AABB compliance. Allocation and issue eligibility are unchanged |
| URS-BB-278 / FRS-BB-313 | Product history shows the return reason and reissue decision | `PatientProductHistoryService.ListByPatientAsync`; `PatientChartProductHistoryTab.razor` | TEST-BB-167 | I | Does not claim AABB compliance. Allocation, return, and reissue eligibility are unchanged |
| URS-BB-279 / FRS-BB-314 | Product history shows the person the unit was issued to | `PatientProductHistoryService.ListByPatientAsync`; `PatientChartProductHistoryTab.razor` | TEST-BB-168 | I | Does not claim AABB compliance. Issue eligibility is unchanged |
| URS-BB-280 / FRS-BB-315 | In-transit and issued queues show the person the unit was issued to | `IssuingService.ListInTransitAsync`; `IssuingService.ListOutstandingIssuedAsync`; `Issuing.razor` | TEST-BB-169 | I | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-281 / FRS-BB-316 | Receive, Return, and Document repeat the person the unit was issued to | `ReadyToIssueFormCue.IssuedToNotice`; `Issuing.razor` | TEST-BB-170 | U | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-282 / FRS-BB-317 | The retrospective crossmatch queue shows the person the unit was issued to | `IssuingService.ListPendingRetrospectiveCrossmatchesAsync`; `Issuing.razor` | TEST-BB-171 | I | Does not claim AABB compliance. Retrospective crossmatch completion is unchanged |
| URS-BB-283 / FRS-BB-318 | Product history shows the cooler or transport id | `PatientProductHistoryService.ListByPatientAsync`; `PatientChartProductHistoryTab.razor` | TEST-BB-172 | I | Does not claim AABB compliance. In-transit and issue eligibility are unchanged |
| URS-BB-284 / FRS-BB-319 | Receive, Return, and Document repeat the cooler or transport id | `ReadyToIssueFormCue.CoolerNotice`; `Issuing.razor` | TEST-BB-173 | U | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-285 / FRS-BB-320 | The outstanding issued queue shows the cooler or transport id | `OutstandingIssueWorkItemDto.From`; `Issuing.razor` | TEST-BB-174 | I | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-286 / FRS-BB-321 | The retrospective crossmatch queue shows the cooler or transport id | `RetrospectiveCrossmatchWorkItemDto.From`; `Issuing.razor` | TEST-BB-175 | I | Does not claim AABB compliance. Retrospective completion is unchanged |
| URS-BB-287 / FRS-BB-322 | The retrospective crossmatch screen repeats who received the unit and which cooler carried it | `ReadyToIssueFormCue.RetrospectiveFollowUpNotice`; `Compatibility.razor` | TEST-BB-176 | U | Does not claim AABB compliance. Recording the crossmatch is unchanged |
| URS-BB-288 / FRS-BB-323 | The outstanding issued queue shows the location the unit was issued to | `OutstandingIssueWorkItemDto.From`; `Issuing.razor` | TEST-BB-177 | I | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-289 / FRS-BB-324 | Receive, Return, and Document repeat the location the unit was issued to | `ReadyToIssueFormCue.IssuedToLocationNotice`; `Issuing.razor` | TEST-BB-178 | U | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-290 / FRS-BB-325 | The retrospective queue and follow-up screen show the location the unit was issued to | `RetrospectiveCrossmatchWorkItemDto.From`; `ReadyToIssueFormCue.RetrospectiveFollowUpNotice`; `Issuing.razor`; `Compatibility.razor` | TEST-BB-179 | I | Does not claim AABB compliance. Retrospective completion and recording the crossmatch are unchanged |
| URS-BB-291 / FRS-BB-326 | Product history shows the recorded issue type | `PatientProductHistoryService.ListByPatientAsync`; `PatientChartProductHistoryTab.razor` | TEST-BB-180 | I | Does not claim AABB compliance. Issue eligibility is unchanged |
| URS-BB-292 / FRS-BB-327 | The in-transit and outstanding issued queues show the recorded issue type | `InTransitWorkItemDto.From`; `OutstandingIssueWorkItemDto.From`; `Issuing.razor` | TEST-BB-181 | I | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-293 / FRS-BB-328 | The in-transit and outstanding issued queues show who issued the unit | `InTransitWorkItemDto.From`; `OutstandingIssueWorkItemDto.From`; `Issuing.razor` | TEST-BB-182 | I | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-294 / FRS-BB-329 | Receive, Return, and Document repeat who issued the unit | `ReadyToIssueFormCue.IssuedByNotice`; `Issuing.razor` | TEST-BB-183 | U | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-295 / FRS-BB-330 | The retrospective crossmatch queue shows who issued the unit | `RetrospectiveCrossmatchWorkItemDto.From`; `Issuing.razor` | TEST-BB-184 | I | Does not claim AABB compliance. Retrospective completion is unchanged |
| URS-BB-296 / FRS-BB-331 | The retrospective follow-up screen repeats who issued the unit | `ReadyToIssueFormCue.RetrospectiveFollowUpNotice`; `Compatibility.razor` | TEST-BB-185 | U | Does not claim AABB compliance. Recording the crossmatch is unchanged |
| URS-BB-297 / FRS-BB-332 | The retrospective crossmatch queue shows the recorded emergency-release reason | `RetrospectiveCrossmatchWorkItemDto.From`; `Issuing.razor` | TEST-BB-186 | I | Does not claim AABB compliance. Retrospective completion is unchanged |
| URS-BB-298 / FRS-BB-333 | The retrospective follow-up screen repeats the recorded emergency-release reason | `ReadyToIssueFormCue.EmergencyReleaseReasonNotice`; `Compatibility.razor` | TEST-BB-187 | U | Does not claim AABB compliance. Recording the crossmatch is unchanged |
| URS-BB-299 / FRS-BB-334 | Product history shows the recorded emergency-release reason | `PatientProductHistoryService.ListByPatientAsync`; `PatientChartProductHistoryTab.razor` | TEST-BB-188 | I | Does not claim AABB compliance. Issue eligibility is unchanged |
| URS-BB-300 / FRS-BB-335 | The in-transit and outstanding issued queues show the recorded emergency-release reason | `InTransitWorkItemDto.From`; `OutstandingIssueWorkItemDto.From`; `Issuing.razor` | TEST-BB-189 | I | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-301 / FRS-BB-336 | Receive, Return, and Document repeat the recorded emergency-release reason | `ReadyToIssueFormCue.EmergencyReleaseReasonNotice`; `Issuing.razor` | TEST-BB-190 | U | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-302 / FRS-BB-337 | The in-transit and outstanding issued queues show the second verifier recorded at issue | `InTransitWorkItemDto.From`; `OutstandingIssueWorkItemDto.From`; `Issuing.razor` | TEST-BB-191 | I | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-303 / FRS-BB-338 | Receive, Return, and Document repeat the second verifier recorded at issue | `ReadyToIssueFormCue.SecondVerifierNotice`; `Issuing.razor` | TEST-BB-192 | U | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-304 / FRS-BB-339 | The retrospective crossmatch queue shows the second verifier recorded at issue | `RetrospectiveCrossmatchWorkItemDto.From`; `Issuing.razor` | TEST-BB-193 | I | Does not claim AABB compliance. Retrospective completion is unchanged |
| URS-BB-305 / FRS-BB-340 | The retrospective follow-up screen repeats the second verifier recorded at issue | `ReadyToIssueFormCue.RetrospectiveFollowUpNotice`; `Compatibility.razor` | TEST-BB-194 | U | Does not claim AABB compliance. Recording the crossmatch is unchanged |
| URS-BB-306 / FRS-BB-341 | Product history shows the second verifier recorded at issue | `PatientProductHistoryService.ListByPatientAsync`; `PatientChartProductHistoryTab.razor` | TEST-BB-195 | I | Does not claim AABB compliance. Issue eligibility is unchanged |
| URS-BB-307 / FRS-BB-342 | The retrospective crossmatch queue shows who authorized the emergency or massive-transfusion release | `RetrospectiveCrossmatchWorkItemDto.From`; `IssuingService.ListPendingRetrospectiveCrossmatchesAsync`; `Issuing.razor` | TEST-BB-196 | I | Does not claim AABB compliance. Retrospective completion is unchanged |
| URS-BB-308 / FRS-BB-343 | The retrospective follow-up screen repeats who authorized the emergency or massive-transfusion release | `ReadyToIssueFormCue.EmergencyReleaseAuthorizerNotice`; `Compatibility.razor` | TEST-BB-197 | U | Does not claim AABB compliance. Recording the crossmatch is unchanged |
| URS-BB-309 / FRS-BB-344 | The in-transit and outstanding issued queues show who authorized an emergency or massive-transfusion release | `InTransitWorkItemDto.From`; `OutstandingIssueWorkItemDto.From`; `Issuing.razor` | TEST-BB-198 | I | Does not claim AABB compliance. Return, ward-receipt, and bedside identity gates are unchanged |
| URS-BB-310 / FRS-BB-345 | Receive, Return, and Document repeat who authorized an emergency or massive-transfusion release | `ReadyToIssueFormCue.EmergencyReleaseAuthorizerNotice`; `Issuing.razor` | TEST-BB-199 | U | Does not claim AABB compliance. Ward receipt, return, and transfusion documentation gates are unchanged |
| URS-BB-311 / FRS-BB-346 | Patient product history shows who authorized an emergency or massive-transfusion release on issued, returned, and transfused rows | `PatientProductHistoryService`; `PatientChartProductHistoryTab.razor` | TEST-BB-200 | I | Does not claim AABB compliance. Issue eligibility is unchanged |
| URS-BB-312 / FRS-BB-347 | The in-transit and outstanding issued queues show the appearance recorded at issue | `InTransitWorkItemDto.From`; `OutstandingIssueWorkItemDto.From`; `Issuing.razor` | TEST-BB-201 | I | Does not claim AABB compliance. The issue gate is unchanged |
| URS-BB-313 / FRS-BB-348 | Receive, Return, and Document repeat the appearance recorded at issue | `ReadyToIssueFormCue.IssueAppearanceNotice`; `Issuing.razor` | TEST-BB-202 | U | Does not claim AABB compliance. Ward receipt, return, transfusion documentation, and the issue gate are unchanged |
| URS-BB-314 / FRS-BB-349 | The retrospective crossmatch queue shows the appearance recorded at issue | `RetrospectiveCrossmatchWorkItemDto.From`; `Issuing.razor` | TEST-BB-203 | I | Does not claim AABB compliance. Retrospective completion is unchanged |
| URS-BB-315 / FRS-BB-350 | The retrospective follow-up screen repeats the appearance recorded at issue | `ReadyToIssueFormCue.IssueAppearanceNotice`; `Compatibility.razor` | TEST-BB-204 | U | Does not claim AABB compliance. Recording the crossmatch is unchanged |
| URS-BB-316 / FRS-BB-351 | Patient product history shows the appearance recorded at issue on issued, returned, and transfused rows | `PatientProductHistoryService`; `PatientChartProductHistoryTab.razor` | TEST-BB-205 | I | Does not claim AABB compliance. Issue eligibility is unchanged |
| URS-BB-317 / FRS-BB-352 | The outstanding issued queue shows the appearance recorded at ward receipt | `OutstandingIssueWorkItemDto.From`; `Issuing.razor` | TEST-BB-206 | I | Does not claim AABB compliance. The ward-receipt gate is unchanged |
| URS-BB-318 / FRS-BB-353 | Return and Document repeat the appearance recorded at ward receipt | `ReadyToIssueFormCue.WardAppearanceNotice`; `Issuing.razor` | TEST-BB-207 | U | Does not claim AABB compliance. Return, transfusion documentation, and the ward-receipt gate are unchanged |
| URS-BB-319 / FRS-BB-354 | Patient product history shows the appearance recorded at ward receipt on issued, returned, and transfused rows | `PatientProductHistoryService`; `PatientChartProductHistoryTab.razor` | TEST-BB-208 | I | Does not claim AABB compliance. The ward-receipt gate is unchanged |
| URS-BB-320 / FRS-BB-355 | The in-transit and outstanding issued queues show the pickup tag scanned at issue | `InTransitWorkItemDto.From`; `OutstandingIssueWorkItemDto.From`; `Issuing.razor` | TEST-BB-209 | I | Does not claim AABB compliance. The issue gate is unchanged |
| URS-BB-321 / FRS-BB-356 | Receive, Return, and Document repeat the pickup tag scanned at issue | `ReadyToIssueFormCue.PtagNotice`; `Issuing.razor` | TEST-BB-210 | U | Does not claim AABB compliance. Ward receipt, return, transfusion documentation, and the issue gate are unchanged |
| URS-BB-322 / FRS-BB-357 | The retrospective crossmatch queue shows the pickup tag scanned at issue | `RetrospectiveCrossmatchWorkItemDto.From`; `Issuing.razor` | TEST-BB-211 | I | Does not claim AABB compliance. Retrospective completion is unchanged |
| URS-BB-323 / FRS-BB-358 | The retrospective follow-up screen repeats the pickup tag scanned at issue | `ReadyToIssueFormCue.PtagNotice`; `Compatibility.razor` | TEST-BB-212 | U | Does not claim AABB compliance. Recording the crossmatch is unchanged |
| URS-BB-324 / FRS-BB-359 | Patient product history shows the pickup tag scanned at issue on issued, returned, and transfused rows | `PatientProductHistoryService`; `PatientChartProductHistoryTab.razor` | TEST-BB-213 | I | Does not claim AABB compliance. The issue gate is unchanged |
| URS-BB-325 / FRS-BB-360 | The in-transit and outstanding issued queues show the crossmatch status recorded at issue | `InTransitWorkItemDto.From`; `OutstandingIssueWorkItemDto.From`; `Issuing.razor` | TEST-BB-214 | I | Does not claim AABB compliance. The issue gate is unchanged |
| URS-BB-326 / FRS-BB-361 | Receive, Return, and Document repeat the crossmatch status recorded at issue | `ReadyToIssueFormCue.CrossmatchStatusNotice`; `Issuing.razor` | TEST-BB-215 | U | Does not claim AABB compliance. Ward receipt, return, transfusion documentation, and the issue gate are unchanged |
| URS-BB-327 / FRS-BB-362 | The retrospective crossmatch queue shows the crossmatch status recorded at issue | `RetrospectiveCrossmatchWorkItemDto.From`; `Issuing.razor` | TEST-BB-216 | I | Does not claim AABB compliance. Retrospective completion is unchanged |
| URS-BB-328 / FRS-BB-363 | The retrospective follow-up screen repeats the crossmatch status recorded at issue | `ReadyToIssueFormCue.CrossmatchStatusNotice`; `Compatibility.razor` | TEST-BB-217 | U | Does not claim AABB compliance. Recording the crossmatch is unchanged |
| URS-BB-329 / FRS-BB-364 | Patient product history shows the crossmatch status recorded at issue on issued, returned, and transfused rows | `PatientProductHistoryService`; `PatientChartProductHistoryTab.razor` | TEST-BB-218 | I | Does not claim AABB compliance. The issue gate is unchanged |
| URS-BB-330 / FRS-BB-365 | Any antibody history, including a deactivated antibody, blocks electronic crossmatch | `AntibodyScreenCompatLoader.HasAntibodyHistoryAsync`; `ElectronicCrossmatchEligibilityRule` | TEST-BB-219 | I | Does not claim AABB compliance. OCD-001 closed 2026-10-02. Other eligibility criteria are unchanged |
| URS-BB-331 / FRS-BB-366 | The dashboard shows the bench queues the signed-in user can work | `OpenReactionInvestigationRule`; `Home.razor` | TEST-BB-220 | U | Does not claim AABB compliance. Issue, result, and investigation gates are unchanged |
| URS-BB-332 / FRS-BB-367 | The dashboard shows units still in transit and how many are past the arrival window | `InTransitAttentionRule`; `Home.razor` | TEST-BB-221 | U | Does not claim AABB compliance. Ward receipt is unchanged |
| URS-BB-333 / FRS-BB-368 | The dashboard shows overdue retrospective crossmatch and fatality follow-up still due | `RetrospectiveCrossmatchAttentionRule`; `OpenReactionInvestigationRule`; `Home.razor` | TEST-BB-222, TEST-BB-223 | U | Does not claim AABB compliance and is not an FDA filing. Completion, close, and the follow-up rule are unchanged |
| URS-BB-334 / FRS-BB-369 | Collected specimens can be received and received specimens accepted from a pending worklist | `SpecimenReceiptRule`; `SpecimenService`; `TestWorklist.razor` | TEST-BB-224 | D,A,U | Does not claim AABB compliance. Result entry and order linking still require Accepted. In-lab accession still accepts immediately by default |
| URS-BB-335 / FRS-BB-370 | End-of-shift handoff records a queue snapshot with a required note and a different-user acknowledgment | `ShiftHandoffRule`; `ShiftHandoffService`; `ShiftHandoff.razor` | TEST-BB-225 | D,A,U | Does not claim AABB compliance. Clinical gates are unchanged |
| URS-BB-336 / FRS-BB-371 | Specimen barcode changes only through Relabel with a required reason; metadata edit cannot change barcode | `SpecimenRelabelRule`; `SpecimenService.RelabelAsync`; `PatientChartSpecimensTab.razor` | TEST-BB-226 | D,A,U | Does not claim AABB compliance. Accession number stays immutable. Clinical gates are unchanged |
| URS-BB-337 / FRS-BB-372 | Supervisor worklist lists ABID review, result verify, and quarantine release for permissions the user already has | `SupervisorQueueRule`; `SupervisorQueueService`; `SupervisorQueue.razor` | TEST-BB-227 | D,A,U | Does not claim AABB compliance. Clinical gates are unchanged |
| URS-BB-337 / FRS-BB-618 | Supervisor card names deadline and review items | `DashboardQueueCatalog.SupervisorNote` | TEST-BB-484 | U | |
| URS-BB-337 / FRS-BB-634 | Supervisor queue deadline badge, patient link, kind link | `SupervisorQueueRule.KindFromQuery` | TEST-BB-500 | U | |
| URS-BB-338 / FRS-BB-373 | Name changes require a reason and retain the previous name as a searchable historical alias | `PatientHistoricalAliasRule`; `PatientService.UpdateAsync`; `PatientChartHeader.razor` | TEST-BB-228 | D,A,U | Does not claim AABB compliance. MRN stays immutable from demographics edit. Clinical gates are unchanged |
| URS-BB-339 / FRS-BB-374 | Inbound ADT name changes retain the previous name as a searchable historical alias | `PatientHistoricalAliasWriter`; `Hl7InboundProcessor.ApplyPresentDemographicsAsync` | TEST-BB-229 | A | Does not claim AABB compliance. Sparse ADT blanks do not clear or archive names. Clinical gates are unchanged |
| URS-BB-340 / FRS-BB-375 | A patient merge can be undone from its ledger when the survivor has had no new clinical activity | `PatientUnmergeRule`; `PatientMergeService.UnmergeAsync`; `PatientChartHeader.razor` | TEST-BB-230 | D,I | Does not claim AABB compliance. Pre-ledger merges cannot be reversed. History is not deleted |
| URS-BB-341 / FRS-BB-376 | Modification results keep concordant antigen and antibody typing, and a discordant pool is blocked | `UnitModificationAttributeRule`; `BloodProductModificationService`; `Modifications.razor` | TEST-BB-231 | D,I | Does not claim AABB compliance. A negative is copied only when every source was typed negative |
| URS-BB-342 / FRS-BB-377 | Modification results keep an autologous or directed reservation, and a pool of different reservations is blocked | `UnitModificationRestrictionRule`; `BloodProductModificationService`; `Modifications.razor` | TEST-BB-232 | D,I | Does not claim AABB compliance. A restricted unit with no recipient cannot be modified |
| URS-BB-343 / FRS-BB-378 | An aliquot leaves the parent available at a reduced volume and creates a new unit for the removed volume | `UnitModificationEligibilityRule.EvaluateAliquot`; `BloodProductModificationService.AliquotAsync`; `Modifications.razor` | TEST-BB-233 | D,I | Does not claim AABB compliance. The aliquot volume must be greater than zero and less than the parent volume |
| URS-BB-003 / FRS-BB-010 | Seeded 72-hour alloimmunization specimen window | `SpecimenValidityPolicy`; `DatabaseSeeder` MRN0007 | TEST-BB-036 | I | AABB 3-day when pregnant/transfused |
| URS-BB-008 / FRS-BB-032 | Seeded autologous reserved unit issue gate | `AutologousDirectedRule`; MRN0008 | TEST-BB-037 | I | AABB autologous/directed |
| URS-BB-024 / FRS-BB-053 | Seeded directed conversion requires second verifier | `DirectedConversionVerifierRule`; MRN0008 | TEST-BB-038 | I | AABB directed release |
| URS-BB-113 / FRS-BB-147 / FRS-BB-165 | Seeded DIN lookback recipient and pending notification | `LookbackService`; DIN W123426000001 | TEST-BB-039 | I | 21 CFR 610.46–47, 606.165 |
| URS-BB-006 / FRS-BB-040 | Seeded emergency release incomplete-testing statement | `Issue` MRN0005 | TEST-BB-040 | I | 21 CFR 606.151(b) |
| URS-BB-005 / FRS-BB-030 | Seeded anti-K antigen-negative override | `BloodAttributeCompatibilityRule`; MRN0004 | TEST-BB-041 | I | 21 CFR 606.151 |
| URS-BB-006 / FRS-BB-031 | Seeded quarantine, missing, and expired units not issuable | `IssueGate` ISS-UNIT-STATUS | TEST-BB-042 | I | 21 CFR 606.165 |
| URS-BB-020 / FRS-BB-022 | Seeded ABO self-verify block | `SelfVerifyRule`; `Result.BlockAboSelfVerify` | TEST-BB-043 | I | CLIA/AABB self-verify |
| URS-BB-036 / FRS-BB-066 | Seeded reaction investigation clerical check and DAT | `ReactionInvestigation` MRN0006 | TEST-BB-044 | I | 21 CFR 606.170 |
| URS-BB-011 / FRS-BB-060 | Seeded clinical actions write audit events | `AuditEvent` | TEST-BB-045 | I | 21 CFR 606.160 |
| URS-BB-009 / FRS-BB-033 | Seeded computer XM eligibility on Patricia Demo after Facility Policy enable | `ElectronicCrossmatchEligibilityService` | TEST-BB-046; TEST-BB-074 | I | AABB 5.16-style; OCD-006 closed |
| URS-BB-153 / FRS-BB-187 | HTTP HL7 inbound is session + `hl7.manage`; MLLP and file-drop stay transport-trust | `Hl7Endpoints`; `MllpListenerService`; `Hl7FileDropService` | TEST-BB-015 | A,I | RISK-BB-260 |
| URS-BB-154 / FRS-BB-188 | Security headers on API and Web; no Production wildcard CORS | `HttpSecurityHeaderPolicy`; `SecurityHeadersMiddleware` | TEST-BB-016 | A,I | RISK-BB-261 |
| URS-BB-155 / FRS-BB-189 | Formal TEST-BB-* catalog; living docs not Phase 0 drafts; no clinical/audit purge | `docs/validation/TEST_CATALOG.md` | TEST-BB-017 | I | RISK-BB-262 |
| URS-BB-156 / FRS-BB-190 | Read-only downtime reconciliation snapshot; no paper OCR or failover | `DowntimeReconciliationService`; `DowntimeReconciliationAuthorizationRule` | TEST-BB-018; TEST-BB-019 | D,A,I | RISK-BB-263 |
| URS-BB-157 / FRS-BB-191 | Core issue-gate, merge, eXM, and lookback tests have TEST-BB IDs; catalog classes must exist on disk | `docs/validation/TEST_CATALOG.md` | TEST-BB-020; TEST-BB-021; TEST-BB-022; TEST-BB-023; TEST-BB-024; TEST-BB-025 | I | RISK-BB-264 |
| URS-BB-158 / FRS-BB-192 | Uniqueness, merge, retype, emergency-issue, and immuno-privilege tests have TEST-BB IDs | `docs/validation/TEST_CATALOG.md` | TEST-BB-026; TEST-BB-027; TEST-BB-028; TEST-BB-029; TEST-BB-030 | D,I | RISK-BB-265 |
| URS-BB-396 / FRS-BB-431 | Dashboard lists the bench queues the signed-in user can already open | `DashboardQueueCatalog`; `IssuingDeskQuery`; `Home.razor` | TEST-BB-286 | A | Does not claim AABB compliance. Issue, ward receipt, result, and investigation gates are unchanged |
| URS-BB-397 / FRS-BB-432 | A new or edited order keeps the test code and shows the test id when the name is blank | `TestDefinitionLabel`; `TestDefinitionListItemDto.NameLabel`; `PatientChartOrdersTab.razor` | TEST-BB-287 | A | Does not claim AABB compliance. The stored line name is unchanged |
| URS-BB-398 / FRS-BB-433 | The test catalog keeps the code and shows the test id when the name is blank | `TestDefinitionLabel`; `TestDefinitionDto.NameLabel`; `AdminTests.razor` | TEST-BB-288 | A | Does not claim AABB compliance. The stored name and the edit form are unchanged |
| URS-BB-399 / FRS-BB-434 | The subtest catalog keeps the code and shows the subtest id when the name is blank | `SubtestDefinitionLabel`; `SubtestDefinitionDto.NameLabel`; `AdminSubtests.razor` | TEST-BB-289 | A | Does not claim AABB compliance. The stored name and the edit form are unchanged |
| URS-BB-400 / FRS-BB-435 | The test-grouper catalog keeps the code and shows the grouper id when the name is blank | `TestGrouperLabel`; `TestGrouperDto.NameLabel`; `AdminTestGroupers.razor` | TEST-BB-290 | A | Does not claim AABB compliance. The stored name and the edit form are unchanged |
| URS-BB-401 / FRS-BB-436 | The phase catalog keeps the code and shows the phase id when the name is blank | `PhaseDefinitionLabel`; `PhaseDefinitionDto.NameLabel`; `AdminPhases.razor` | TEST-BB-291 | A | Does not claim AABB compliance. The stored name and the edit form are unchanged |
| URS-BB-402 / FRS-BB-437 | The blood-attribute catalog keeps the code and shows the attribute id when an antigen or antibody name is blank | `BloodAttributeLabel`; `BloodAttributeDefinitionDto`; `AdminBloodAttributes.razor` | TEST-BB-292 | A | Does not claim AABB compliance. The stored names and the edit form are unchanged |
| URS-BB-403 / FRS-BB-438 | The special-requirement catalog keeps the code and shows the requirement id when the name is blank | `SpecialRequirementLabel`; `SpecialRequirementDefinitionDto.NameLabel`; `AdminSpecialRequirements.razor` | TEST-BB-293 | A | Does not claim AABB compliance. The stored name and the edit form are unchanged |
| URS-BB-404 / FRS-BB-439 | The reflex-rule catalog keeps the code and shows the reflex id when the name is blank | `ReflexRuleLabel`; `ReflexRuleDto.NameLabel`; `AdminReflexRules.razor` | TEST-BB-294 | A | Does not claim AABB compliance. The stored name and the edit form are unchanged |
| URS-BB-405 / FRS-BB-440 | Units past expiration move to Expired on a schedule as the system account | `ExpiredUnitSweepService`; `InventoryService.RunScheduledExpirationSweepAsync` | TEST-BB-295 | I | Competitor gap G1. The manual sweep keeps its permission check. The issue gate is unchanged |
| URS-BB-406 / FRS-BB-441 | Storage temperature log; an excursion opens a deviation and shows on the dashboard | `StorageTemperatureRule`; `StorageTemperatureService`; `StorageTemperatureEndpoints`; `StorageTemps.razor` | TEST-BB-296 | D / A / I | Competitor gap G2. No automatic quarantine (OCD-036) |
| URS-BB-407 / FRS-BB-442 | Coded discard reason and wastage report | `DiscardReasonRule`; `UnitDiscardReasonAdminService`; `AdminDiscardReasons.razor`; `UnitDetail.razor`; RPT-WASTAGE | TEST-BB-297 | D / I | Competitor gap G3. Starter codes are facility-editable examples, not a regulatory list |
| URS-BB-408 / FRS-BB-443 | Crossmatch-to-transfusion utilization by ordering location and provider | `UtilizationRule`; `UtilizationService`; `UtilizationEndpoints`; `Utilization.razor` | TEST-BB-298 | D / I | Competitor gap G4. No benchmark supplied |
| URS-BB-409 / FRS-BB-444 | In-app alert inbox with condition reconciliation and acknowledgement | `AlertRule`; `AlertService`; `AlertScanner`; `AlertScanService`; `Alerts.razor`; `AlertBadge.razor` | TEST-BB-299 | D / I | Competitor gap G5. In-app only |
| URS-BB-409 / FRS-BB-621 | Alert inbox filtered by kind, with time open | `AlertInboxView` | TEST-BB-487 | U | |
| URS-BB-410 / FRS-BB-445 | CSV export for reports and the audit trail with a formula guard | `CsvFormat`; `ReportService`; `AuditCsvExport`; `AuditEndpoints`; `ReportRun.razor`; `Audit.razor` | TEST-BB-300 | D / I | Competitor gap G6 |
| URS-BB-411 / FRS-BB-446 | Supplier order from the minimum stock shortfall with a signed submit, export, and delivery link | `SupplierOrderRule`; `SupplierOrderService`; `SupplierOrderEndpoints`; `SupplierOrders.razor` | TEST-BB-301 | D / I | Competitor gap G7. No EDI |
| URS-BB-412 / FRS-BB-447 | Verified database backup with manifest, retention, and failure or overdue alerts | `DatabaseBackupRule`; `DatabaseBackupService`; `DatabaseBackupScheduleService`; `BackupEndpoints`; `AdminBackups.razor` | TEST-BB-302 | D / I | Competitor gap G8. SQL Server path not exercised in tests |
| URS-BB-413 / FRS-BB-448 | TOTP second factor for sign-in, with policy for privileged users | `Totp`; `MfaRule`; `AuthSessionService`; `MfaService`; `MfaEndpoints`; `AccountMfa.razor`; `Login.razor` | TEST-BB-303 | D / I | Competitor gap G9. Policy default off |
| URS-BB-414 / FRS-BB-449 | Automatic quarantine after a sustained storage excursion | `StorageTemperatureRule`; `StorageTemperatureService`; `AlertScanService` | TEST-BB-304 | D / I | OCD-036 decided 2026-10-31 |
| URS-BB-415 / FRS-BB-450 | MFA facility option; refused sign-in until enrolled | `MfaRule`; `AuthSessionService`; `Login.razor` | TEST-BB-305 | D / I | OCD-037 decided 2026-10-31 |
| URS-BB-416 / FRS-BB-451 | PBM ordering criteria and review | `TransfusionIndicationRule`; `TransfusionIndicationService`; `OrderService`; `PbmEndpoints`; `AdminTransfusionCriteria.razor` | TEST-BB-306 | D / I | OCD-038 open: no criteria shipped |
| URS-BB-1255 / FRS-BB-1374 | Workspace: Staff can find, reopen, and lay out records quickly without gaining access they do not have. | `RecordSearchService`; `UserPreferenceService`; `ScanTextRule`; `AuthSessionMiddleware`; `LiveRefresh.razor` | TEST-BB-1527 | D / A / I |  |
| URS-BB-1256 / FRS-BB-1375 | Patient record: Staff can see one patient history, find and safely merge duplicate records, bring in earlier history, and protect transplant patients. | `PatientTimelineService`; `DuplicatePatientService`; `PatientMergeService.PreviewAsync`; `HistoricalImportService`; `PatientTransplantService`; `AntibodyCardService` | TEST-BB-1528 | D / A / I |  |
| URS-BB-1257 / FRS-BB-1376 | Testing: Enter one test for many specimens and verify several results at once | `BatchResultService` | TEST-BB-1529 | Domain/Integration | Items 15, 16 |
| URS-BB-1258 / FRS-BB-1377 | Testing: Track antibody titers and their change | `AntibodyTiterService` | TEST-BB-1530 | Domain/Integration | Item 17 |
| URS-BB-1259 / FRS-BB-1378 | Testing: Track reference laboratory send-outs | `ReferenceSendOutService` | TEST-BB-1531 | Integration | Item 18 |
| URS-BB-1260 / FRS-BB-1379 | Specimens: Record where specimens are stored and when they may be discarded | `SpecimenStorageService` | TEST-BB-1532 | Domain/Integration | Item 19; OCD-102 |
| URS-BB-1261 / FRS-BB-1380 | Testing: Show when tests are due and report turnaround | `TurnaroundService` | TEST-BB-1533 | Domain/Integration | Item 20; OCD-099 |
| URS-BB-1262 / FRS-BB-1381 | Testing: Record critical result calls with read-back | `CriticalResultService` | TEST-BB-1534 | Domain/Integration | Item 21; OCD-100 |
| URS-BB-1263 / FRS-BB-1382 | Testing: Print bench worksheets and share out the worklist | `BenchAssignmentService` | TEST-BB-1535 | Integration | Items 22, 25 |
| URS-BB-1264 / FRS-BB-1383 | Orders: Fill in an order from a set | `OrderSetService` | TEST-BB-1536 | Integration | Item 23 |
| URS-BB-1265 / FRS-BB-1384 | Compatibility: Plan blood for scheduled surgery | `SurgicalCaseService` | TEST-BB-1537 | Domain/Integration | Item 24; OCD-101 |
| URS-BB-1266 / FRS-BB-1385 | Issue: Follow a massive transfusion event | `MassiveTransfusionService` | TEST-BB-1538 | Integration | Item 26 |
| URS-BB-1267 / FRS-BB-1386 | Issue: Issue several units for one patient | `IssuingService` | TEST-BB-1539 | Integration | Item 27 |
| URS-BB-1268 / FRS-BB-1387 | Issue: Queue blood pickup requests | `PickupRequestService` | TEST-BB-1540 | Integration | Item 28 |
| URS-BB-1269 / FRS-BB-1388 | Issue: Track transport coolers | `CoolerService` | TEST-BB-1541 | Domain/Integration | Item 29 |
| URS-BB-1270 / FRS-BB-1389 | Transfusion: Record transfusion vital signs | `TransfusionVitalsService` | TEST-BB-1542 | Domain/Integration | Item 30 |
| URS-BB-1271 / FRS-BB-1390 | Inventory: Find units by antigen typing and list compatible units with reasons | `UnitFinderService` | TEST-BB-1543 | Domain/Integration | Items 31, 35 |
| URS-BB-1272 / FRS-BB-1391 | Inventory: Count stock by scanning | `InventoryCountService` | TEST-BB-1544 | Domain/Integration | Item 32 |
| URS-BB-1273 / FRS-BB-1392 | Inventory: Act on several units and recall a supplier list | `DonationListService` | TEST-BB-1545 | Domain/Integration | Items 33, 34 |
| URS-BB-1274 / FRS-BB-1393 | Inventory: Suggest par levels from use | `ParForecastService` | TEST-BB-1546 | Domain/Integration | Item 36; OCD-103 |
| URS-BB-1275 / FRS-BB-1394 | Inventory: Keep derivatives by lot and quantity | `DerivativeService` | TEST-BB-1547 | Domain/Integration | Item 37 |
| URS-BB-1276 / FRS-BB-1395 | Quality: Manage corrective action on a deviation | `DeviationCapaService`, `DeviationService` | TEST-BB-1548 | Domain/Integration | Item 38 |
| URS-BB-1277 / FRS-BB-1396 | Quality: Keep equipment maintenance dates | `EquipmentService` | TEST-BB-1549 | Domain/Integration | Item 39; OCD-104 |
| URS-BB-1278 / FRS-BB-1397 | Quality: Track staff competency | `CompetencyService` | TEST-BB-1550 | Domain/Integration | Item 40; OCD-104 |
| URS-BB-1279 / FRS-BB-1398 | Quality: See reagent QC over time and compare lots | `ReagentTrendService` | TEST-BB-1551 | Domain/Integration | Item 41 |
| URS-BB-1280 / FRS-BB-1399 | Quality: See monthly quality indicators | `QualityIndicatorService` | TEST-BB-1552 | Domain/Integration | Item 42 |
| URS-BB-1281 / FRS-BB-1400 | Quality: Summarize reactions for hemovigilance | `HemovigilanceService` | TEST-BB-1553 | Integration | Item 43; REQUIRES REGULATORY / SME VERIFICATION |
| URS-BB-1282 / FRS-BB-1401 | Reports: Run reports on a schedule | `ReportScheduleService` | TEST-BB-1554 | Domain/Integration | Item 44 |
| URS-BB-1283 / FRS-BB-1402 | Interfaces: Retry outbound HL7 and show connection health | `Hl7OutboundSender`, `InterfaceHealthService` | TEST-BB-1555 | Domain/Integration | Item 45; OCD-104 |
| URS-BB-1284 / FRS-BB-1403 | Downtime: Build a downtime packet | `DowntimePacketService` | TEST-BB-1556 | Integration | Item 46; OCD-104 |
| URS-BB-1285 / FRS-BB-1404 | Audit: Check the audit trail for tampering | `AuditChainService` | TEST-BB-1557 | Domain/Integration | Item 47; OCD-104 |
| URS-BB-1286 / FRS-BB-1405 | Security: Manage passwords and sessions | `AuthSessionService`, `UserAdminService` | TEST-BB-1558 | Domain/Integration/Browser | Item 48; OCD-105 |
| URS-BB-1287 / FRS-BB-1406 | Platform: Read long lists one page at a time | `Hl7Endpoints`, `PrintEndpoints`, `InstrumentEndpoints`, `InventoryService` | TEST-BB-1559 | API/Domain | Item 49 |
| URS-BB-1288 / FRS-BB-1407 | Platform: Monitor and test the running system | `HealthEndpoints` | TEST-BB-1560 | API/Browser | Item 50 |
| URS-BB-1289 / FRS-BB-1408 | Facility time: Show and accept every time on the facility clock | PR-004 | TEST-BB-1561 | Domain | OCD-106 |
| URS-BB-1290 / FRS-BB-1409 | Lists: Sort any list and save what it shows | PR-004 | TEST-BB-1562 | E2E |  |
| URS-BB-1291 / FRS-BB-1410 | Teamwork: Pin short notes on patients, units, and orders | PR-004 | TEST-BB-1563 | Integration |  |
| URS-BB-1292 / FRS-BB-1411 | Teamwork: Post announcements that staff acknowledge | PR-004 | TEST-BB-1564 | Integration |  |
| URS-BB-1293 / FRS-BB-1412 | Teamwork: Keep tasks with due dates | PR-004 | TEST-BB-1565 | Integration |  |
| URS-BB-1294 / FRS-BB-1413 | Teamwork: Keep files with patients, send-outs, deviations, and equipment | PR-004 | TEST-BB-1566 | Integration |  |
| URS-BB-1295 / FRS-BB-1414 | Wall display: Show waiting work on a lab wall screen without patient names | PR-004 | TEST-BB-1567 | API |  |
| URS-BB-1296 / FRS-BB-1415 | Consent: Record transfusion consent and refusal and show them when units are reserved and issued | PR-004 | TEST-BB-1568 | Integration | OCD-107 |
| URS-BB-1297 / FRS-BB-1416 | Mother and newborn: Link a newborn to the mother and keep cord blood tests | PR-004 | TEST-BB-1569 | Integration |  |
| URS-BB-1298 / FRS-BB-1417 | Genotype: Enter a red cell genotype report and add it to the antigen profile after review | PR-004 | TEST-BB-1570 | Integration |  |
| URS-BB-1299 / FRS-BB-1418 | Platelet response: Calculate platelet response and show its trend | PR-004 | TEST-BB-1571 | Integration | OCD-108 |
| URS-BB-1300 / FRS-BB-1419 | Laboratory values: Show laboratory values beside orders | PR-004 | TEST-BB-1572 | Integration | OCD-109 |
| URS-BB-1301 / FRS-BB-1420 | Transfusion plans: Keep standing transfusion plans and list who is due | PR-004 | TEST-BB-1573 | Integration |  |
| URS-BB-1302 / FRS-BB-1421 | Adsorption: Record adsorptions beside DAT and elution work | PR-004 | TEST-BB-1574 | Integration |  |
| URS-BB-1303 / FRS-BB-1422 | Specimen follow-up: Follow rejected specimens until a new one arrives and report why they were rejected | PR-004 | TEST-BB-1575 | Integration |  |
| URS-BB-1304 / FRS-BB-1423 | Specimen follow-up: Warn about specimens expiring while units are held or orders are open | PR-004 | TEST-BB-1576 | Integration | OCD-110 |
| URS-BB-1305 / FRS-BB-1424 | Downtime: Enter paper downtime forms in one guided pass and reconcile them | PR-004 | TEST-BB-1577 | Integration | OCD-112 |
| URS-BB-1306 / FRS-BB-1425 | Preparation: Show units waiting to be prepared, with timers | PR-004 | TEST-BB-1578 | Integration |  |
| URS-BB-1307 / FRS-BB-1426 | Ward status: Show wards the state of specimen, testing, and blood | PR-004 | TEST-BB-1579 | Integration |  |
| URS-BB-1308 / FRS-BB-1427 | Unit holds: List holds that end and let staff keep or release them | PR-004 | TEST-BB-1580 | Integration | OCD-111 |
| URS-BB-1309 / FRS-BB-1428 | Override review: Give supervisors every override and emergency release to sign off | PR-004 | TEST-BB-1581 | Integration |  |
| URS-BB-1310 / FRS-BB-1429 | Printing: Print labels and tags for many specimens or units at once | PR-004 | TEST-BB-1582 | Integration |  |
| URS-BB-1311 / FRS-BB-1430 | Shelves: Record the shelf of each unit by scanning | PR-004 | TEST-BB-1583 | Integration |  |
| URS-BB-1312 / FRS-BB-1431 | Short-dated units: Offer short-dated units and record that they left | PR-004 | TEST-BB-1584 | Integration |  |
| URS-BB-1313 / FRS-BB-1432 | Deliveries: Record delivery problems, credit claims, and supplier performance | PR-004 | TEST-BB-1585 | Integration |  |
| URS-BB-1314 / FRS-BB-1433 | Supplier orders: Draft regular supplier orders on their weekdays | PR-004 | TEST-BB-1586 | Integration |  |
| URS-BB-1315 / FRS-BB-1434 | Costs: Report the value of stock and the cost of waste | PR-004 | TEST-BB-1587 | Integration |  |
| URS-BB-1316 / FRS-BB-1435 | Supplies: Count supplies by lot with reorder alerts | PR-004 | TEST-BB-1588 | Integration |  |
| URS-BB-1317 / FRS-BB-1436 | Storage temperatures: Read temperature readings from a monitoring file | PR-004 | TEST-BB-1589 | Integration |  |
| URS-BB-1318 / FRS-BB-1437 | Preparation: Record a load through an irradiator, thaw bath, or washer | PR-004 | TEST-BB-1590 | Integration |  |
| URS-BB-1319 / FRS-BB-1438 | Procedures: Control procedures by version, with approval, review dates, and read-and-sign | PR-004 | TEST-BB-1591 | Integration |  |
| URS-BB-1320 / FRS-BB-1439 | Proficiency testing: Track proficiency surveys, results, and follow-up | PR-004 | TEST-BB-1592 | Integration |  |
| URS-BB-1321 / FRS-BB-1440 | Inspections: Do self-inspections with facility checklists | PR-004 | TEST-BB-1593 | Integration |  |
| URS-BB-1322 / FRS-BB-1441 | Quality indicators: Alert when a quality target is missed | PR-004 | TEST-BB-1594 | Integration |  |
| URS-BB-1323 / FRS-BB-1442 | Reports: Print transfusion use for each provider or location | PR-004 | TEST-BB-1595 | Integration |  |
| URS-BB-1324 / FRS-BB-1443 | Reports: Show workload by hour, shift, weekday, and test | PR-004 | TEST-BB-1596 | Integration |  |
| URS-BB-1325 / FRS-BB-1444 | Configuration: Hold changes to clinical settings until a second person approves | PR-004 | TEST-BB-1597 | Integration |  |
| URS-BB-1326 / FRS-BB-1445 | Configuration: Move settings between systems with a comparison first | PR-004 | TEST-BB-1598 | Integration |  |
| URS-BB-1327 / FRS-BB-1446 | Go-live: Show what is left before go-live | PR-004 | TEST-BB-1599 | Integration |  |
| URS-BB-1328 / FRS-BB-1447 | Sign-in: Mark training copies and refuse the demonstration password elsewhere | PR-004 | TEST-BB-1600 | Integration |  |
| URS-BB-1329 / FRS-BB-1448 | Privacy: Show who opened a patient chart | PR-004 | TEST-BB-1601 | Integration |  |
| URS-BB-1330 / FRS-BB-1449 | Users: Review accounts and roles on a schedule | PR-004 | TEST-BB-1602 | Integration |  |
| URS-BB-1331 / FRS-BB-1450 | Sign-in: Lock the screen without losing unsaved work | PR-004 | TEST-BB-1603 | Integration | The cover itself is checked by hand. |
| URS-BB-1332 / FRS-BB-1451 | Interfaces: Give each connected system its own key that ends | PR-004 | TEST-BB-1604 | Integration |  |
| URS-BB-1333 / FRS-BB-1452 | Backups: Prove on a schedule that backups can be restored | PR-004 | TEST-BB-1605 | Integration | SQL Server path checked by hand on LocalDB on 2026-12-28. |
| URS-BB-1334 / FRS-BB-1453 | Interfaces: Try an HL7 message without saving it | PR-004 | TEST-BB-1606 | Integration |  |
| URS-BB-1335 / FRS-BB-1454 | Screens: Keep every page usable with a keyboard, a screen reader, or low vision | PR-004 | TEST-BB-1607 | Browser | A person who uses a screen reader has not tried the pages. |
| URS-BB-1336 / FRS-BB-1455 | Installation: Install and update a live system, with a trial before the database changes | PR-004 | TEST-BB-1608 | Integration | Install, check, and update were run by hand on SQL Server LocalDB on 2026-12-28, and the packaged programs were started. The scripts that create Windows services were not run. |
| URS-BB-417 / FRS-BB-452 | Top-bar scan-anything lookup | `UniversalLookupService`; `LookupEndpoints`; `GlobalLookupBar.razor`; `MainLayout.razor` | TEST-BB-307 | D / I | Read-only. Endpoint uses the shared authenticated-user filter |
| URS-BB-418 / FRS-BB-453 | Patient timeline | `PatientTimelineService`; `PatientWorkspaceEndpoints`; `PatientChartTimelineTab.razor` | TEST-BB-308 | D / I | Read-only |
| URS-BB-419 / FRS-BB-454 | Specimen history | `SpecimenTimelineService`; `SpecimenEndpoints`; `SpecimenTimelinePanel.razor`; `PatientChartSpecimensTab.razor` | TEST-BB-309 | D / I | Read-only; audit-row driven |
| URS-BB-420 / FRS-BB-455 | Role-focused home | `DashboardHome`; `DashboardQueueCatalog`; `Home.razor` | TEST-BB-310 | D / I | No permission change; order and grouping only |
| URS-BB-421 / FRS-BB-456 | Patient identifiers read, not copied, at issue and bedside | `PatientIdentifierEntryRule`; `FacilityPolicyCatalog`; `ReferenceEndpoints`; `IdentifierMatchHint.razor`; `Issuing.razor`; `PatientChartProductsTab.razor` | TEST-BB-311 | D / I | OCD-039 decided: policy, default off |
| URS-BB-422 / FRS-BB-457 | Choices show real identifiers and never swap silently | `ComboBoxDisplay`; `FilterableComboBox.razor`; `UnitPickerComboBox.razor` | TEST-BB-312 | D / I | Affects all 15 pages using searchable choices |
| URS-BB-423 / FRS-BB-458 | Enter flow through issue, ward receipt, and bedside fields; shortcut list | `ui.js`; `Issuing.razor`; `PatientChartProductsTab.razor`; `UnitScanVerificationPanel.razor` | TEST-BB-313 | D / I | Never presses an action button |
| URS-BB-424 / FRS-BB-459 | Return inspection attested; override authorizer named | `ReturnInspectionRule`; `OverrideFieldsRule`; `IssuingService`; `InspectionAnswer.razor`; `AuthorizerField.razor` | TEST-BB-314 | D / I | OCD-040 (return part), OCD-041 |
| URS-BB-425 / FRS-BB-460 | Appearance attested at issue, ward receipt, and receipt | `AppearanceAttestationRule`; `IssuingService`; `InventoryService`; `AppearanceSelect.razor` | TEST-BB-315 | D / I | Completes OCD-040 |
| URS-BB-426 / FRS-BB-461 | Eluate alloantibodies post to antibody history on verification | `EluateVerificationRule`; `DatElutionWorkupService`; `ImmunohematologyEndpoints`; `PatientChartDatElutionTab.razor` | TEST-BB-317 | D / I | OCD-042 |
| URS-BB-427 / FRS-BB-462 | ISBT licensed-code readiness report | `IsbtReadinessRule`; `IsbtReadinessService`; `AdminEndpoints`; `AdminIsbtProductCodes.razor` | TEST-BB-318 | D / I | OCD-004 stays open until a licensed extract is loaded |
| URS-BB-428 / FRS-BB-463 | Unverified draft PBM criteria, inactive until reviewed | `PbmDraftCriteria`; `TransfusionIndicationRule`; `TransfusionIndicationAdminService`; `PbmEndpoints`; `AdminTransfusionCriteria.razor` | TEST-BB-319 | D / I | OCD-038 content still requires SME verification |
| URS-BB-429 / FRS-BB-464 | Read-only FHIR R4 API for the EHR | `FhirMapper`; `FhirReadService`; `FhirEndpoints` | TEST-BB-320 | I | OCD-043; terminology mapping and EHR authentication require interface / SME verification |
| URS-BB-430 / FRS-BB-465 | Emergency release cannot override an established ABO conflict for red cells | `EmergencyUncrossmatchedAboRule`; `IssueGate`; `IssuingService` | TEST-BB-321 | D / I | OCD-044 |
| URS-BB-431 / FRS-BB-466 | Readable 400 for unreadable requests | `RequestReadError`; `Program.cs` | TEST-BB-322 | D / I | Live check on the development API |
| URS-BB-432 / FRS-BB-467 | Units come back to stock through retype; mislabeled units never leave | `RetypeStockStatus`; `IssueGate`; `IssuingService`; `InventoryService`; `Issuing.razor`; `Inventory.razor` | TEST-BB-323 | D / I | |
| URS-BB-433 / FRS-BB-468 | MTP activation, board, and close | `MtpActivation`; `MtpActivationRule`; `MtpActivationService`; `IssuingService`; `IssuingEndpoints`; `Issuing.razor` | TEST-BB-324 | D / I | Pack composition and ratios not configured (facility policy) |
| URS-BB-434 / FRS-BB-469 | Facility MTP packs and round guidance | `MtpPackDefinition`; `MtpPackRule`; `MtpPackAdminService`; `MtpActivationService`; `IssuingEndpoints`; `AdminMtpPacks.razor`; `Issuing.razor` | TEST-BB-325 | D / I | None shipped (OCD-012) |
| URS-BB-435 / FRS-BB-470 | MTP pack records, transport containers, printable pack report | `TransportContainer`; `MtpPackRecord`; `TransportContainerRule`; `MtpPackReportText`; `MtpPackingService`; `TransportContainerAdminService`; `IssuingEndpoints`; `MtpPackReport.razor`; `AdminTransportContainers.razor`; `Issuing.razor` | TEST-BB-326 | D / I | OCD-045 wording review |
| URS-BB-436 / FRS-BB-471 | Signed reaction investigations locked; reasoned reopen | `ReactionInvestigationLockRule`; `ReactionInvestigationService`; `ComplianceEndpoints`; `Reactions.razor` | TEST-BB-327 | D / I | |
| URS-BB-437 / FRS-BB-473 | Transfusion recorded only through bedside documentation; consistent times and volume | `TransfusionDocumentationRule`; `IssuingService`; `IssuingEndpoints`; `Issuing.razor`; chart and unit pages | TEST-BB-329 | D / I | |
| URS-BB-438 / FRS-BB-474 | Shift handoff accountability | `ShiftHandoffRule`; `ShiftHandoffService`; `ComplianceEndpoints`; `DatabaseSeeder`; `ShiftHandoff.razor` | TEST-BB-330 | D / I | |
| URS-BB-439 / FRS-BB-475 | Late-entry issue time with reason | `IssueTimeRule`; `IssuingService`; `PatientChartProductsTab.razor` | TEST-BB-331 | D / I | Fuller downtime back-entry awaits product decision |
| URS-BB-440 / FRS-BB-476 | Second-person override review | `OverrideReviewRule`; `OverrideReviewService`; `SupervisorQueueService`; `ComplianceEndpoints`; `SupervisorQueue.razor` | TEST-BB-332 | D / I | Reviewer role and timeframe are facility policy |
| URS-BB-441 / FRS-BB-477 | Invalid results never stay behind the type of record | `DerivedFromSourceRule`; `ResultService`; `SecondAboDeterminationRule`; `SpecimenService`; issue and compatibility services | TEST-BB-333 | D / I | |
| URS-BB-442 / FRS-BB-478 | Coded specimen rejection reasons | `SpecimenRejectionReasonRule`; `SpecimenService`; `SpecimenRejectionReasonAdminService`; reason picker; admin page | TEST-BB-334 | D / I | |
| URS-BB-443 / FRS-BB-479 | Specimen rejection reports by cause | `SpecimenService`; `ReportSourceCatalog`; `ReportViewSql`; `EfReportSourceReader`; `ReportSeedCatalog` | TEST-BB-335 | D / I | |
| URS-BB-444 / FRS-BB-480 | Incompatible retrospective crossmatch alert | `RetrospectiveCrossmatchIncompatibleRule`; `CompatibilityService`; `AlertService`; `IssuingService`; issue desk | TEST-BB-336 | D / I | |
| URS-BB-445 / FRS-BB-481 | Override authorizer checked against the directory | `AuthorizerDirectoryRule`; `BloodBankDbContext`; `SupervisorQueueService`; `AuthorizerField` | TEST-BB-337 | D / I | |
| URS-BB-446 / FRS-BB-482 | MTP overrides recorded as massive-transfusion releases | `OverrideActionRule`; `IssuingService`; `SupervisorQueueService` | TEST-BB-338 | D / I | |
| URS-BB-447 / FRS-BB-483 | Returns never dispose directly | `ReturnDisposalRule`; `IssuingService`; issue desk and unit page return forms | TEST-BB-340 | D / I | |
| URS-BB-448 / FRS-BB-484 | Reserve a returned unit again in one step | `ReturnDto`; issue desk; unit page | TEST-BB-341 | I | |
| URS-BB-449 / FRS-BB-485 | Transfusion judged against the unit at its start | `TransfusionDocumentationRule`; `IssuingService` | TEST-BB-342 | D / I | |
| URS-BB-450 / FRS-BB-486 | Start a transfusion at the bedside, complete it later | `IssuingService`; issuing endpoints; issue desk | TEST-BB-343 | I | |
| URS-BB-451 / FRS-BB-487 | Reminder for transfusions not completed | `TransfusionCompletionRule`; `AlertScanner`; issue desk | TEST-BB-346 | D / I | |
| URS-BB-451 / FRS-BB-617 | Overdue completions lead Issued units and are named on the home card | `IssuingService.ListOutstandingIssuedAsync`; `DashboardQueueCatalog.OutstandingNote` | TEST-BB-483 | I | |
| URS-BB-452 / FRS-BB-488 | Chart and timeline show running transfusions as running | `PatientProductHistoryService`; `PatientTimelineService`; product history tab | TEST-BB-347 | I | |
| URS-BB-453 / FRS-BB-489 | Running transfusions never reported with an outcome | `TransfusionRecordState`; report readers and views; lookback; unit activity; utilization | TEST-BB-348 | D / I | |
| URS-BB-454 / FRS-BB-490 | Tube-label identifiers and collector at accession | `SpecimenLabelIdentityRule`; `SpecimenService`; chart accession forms | TEST-BB-349 | D / I | |
| URS-BB-455 / FRS-BB-491 | Receive a specimen by scanning the tube | `SpecimenReceiptScanRule`; `SpecimenService`; test worklist | TEST-BB-350 | D / I | |
| URS-BB-456 / FRS-BB-492 | Accept by scan; draw-to-receipt time | `SpecimenTransitRule`; `SpecimenService`; test worklist | TEST-BB-351 | D / I | |
| URS-BB-457 / FRS-BB-493 | ABO/Rh correction retires the derived type at once | `ResultService`; `DerivedFromSourceRule` | TEST-BB-352 | D / I | |
| URS-BB-458 / FRS-BB-494 | Second ABO/Rh from a separate specimen | `SecondAboDeterminationRule`; `PatientBloodTypeHistory`; `ResultService` | TEST-BB-353 | D / I | |
| URS-BB-459 / FRS-BB-495 | Handoff counts running transfusions and incompatible retrospective crossmatches | `ShiftHandoffService`; shift handoff page | TEST-BB-354 | I | |
| URS-BB-460 / FRS-BB-496 | Manual ABO/Rh counts only when documented (OCD-048) | `ManualBloodTypeDocumentationRule`; `SecondAboDeterminationRule`; `ImmunohematologyService`; chart overview | TEST-BB-355 | D / I | |
| URS-BB-461 / FRS-BB-497 | Blood type history shows source, retirement, and what counts | `BloodTypeHistoryLabel`; `BloodTypeDto`; chart overview | TEST-BB-356 | D / A | |
| URS-BB-462 / FRS-BB-498 | Outbound results carry final, corrected, or wrong status | `ResultReleaseRule`; `Hl7OruBuilder`; `Hl7OutboundService` | TEST-BB-357 | D / I | |
| URS-BB-463 / FRS-BB-499 | Corrections and withdrawals reach the EHR automatically | `IResultReleasePublisher`; `Hl7OutboundService`; `ResultService` | TEST-BB-358 | D / I | |
| URS-BB-464 / FRS-BB-500 | Expiring units end their reservations | `InventoryService`; `AlertScanner`; `ExpiredUnitSweepService` | TEST-BB-359 | I | |
| URS-BB-465 / FRS-BB-501 | Expired crossmatch is not shown as ready | `ProductAllocationDisplayStatusRule`; `PatientAllocationService`; `IssuingService` | TEST-BB-360 | D / I | |
| URS-BB-466 / FRS-BB-502 | Dashboard count of reservations needing a new crossmatch | `ReadyToIssueAttentionRule`; `Home.razor` | TEST-BB-361 | D | |
| URS-BB-467 / FRS-BB-503 | Ready to issue board lists issuable units first | `ReadyToIssueAttentionRule`; `IssuingService`; `Issuing.razor` | TEST-BB-362 | D | |
| URS-BB-468 / FRS-BB-504 | No crossmatch on an expired specimen; repeat offered when a crossmatch expires | `CrossmatchSpecimenRule`; `CompatibilityService`; `CrossmatchEntryNeed`; `PatientChartProductsTab.razor` | TEST-BB-363 | D / I | |
| URS-BB-469 / FRS-BB-505 | Retrospective crossmatch on an expired pre-transfusion specimen as an exception | `CrossmatchSpecimenRule`; `CompatibilityService`; `Compatibility.razor` | TEST-BB-364 | D / I | |
| URS-BB-470 / FRS-BB-506 | Interface results apply the manual specimen gate on every branch | `ResultService.EnterFromExternalAsync` | TEST-BB-365 | I | |
| URS-BB-471 / FRS-BB-507 | Corrections can be completed after the specimen expires | `ResultService` | TEST-BB-366 | I | |
| URS-BB-471 / FRS-BB-507 (worklist path, invalidation) | Worklist correction and invalidation after the specimen expires | `ResultService.SaveTestResultAsync`, `InvalidateResultAsync` | TEST-BB-367 | I | |
| URS-BB-472 / FRS-BB-508 | Verification deadline before the specimen expires | `VerificationDeadlineRule`; `TestWorklistService`; `SupervisorQueueService`; `TestWorklist.razor` | TEST-BB-368 | D / I | |
| URS-BB-473 / FRS-BB-509 | Dashboard count of results to verify before specimen expiry | `PendingTestAttentionRule`; `Home.razor` | TEST-BB-369 | D | |
| URS-BB-474 / FRS-BB-510 / SRS-BB-447 | Shift handoff counts results to verify before specimen expiry | `ShiftHandoffService`; `ShiftHandoff.razor`; migration `20261105000000_ShiftHandoffVerifyBeforeExpiry` | TEST-BB-370 | I | |
| URS-BB-475 / FRS-BB-511 | Verify-before deadline on the chart Tests tab | `VerificationDeadlineBadge.razor`; `PatientChartTestsTab.razor` | TEST-BB-371 | I | |
| URS-BB-476 / FRS-BB-512 | Chart second-ABO cue matches issue | `BloodTypeDto.Determinations`; `PatientChartHeader.razor` | TEST-BB-372 | D | |
| URS-BB-476 / FRS-BB-513 | Chart discrepancy banner matches issue | `IssueGate.DiscrepancyInput`; `BloodTypeDto.DiscrepancyInput` | TEST-BB-373 | D | |
| URS-BB-477 / FRS-BB-514 | Unit chart return choice follows the server | `UnitDetail.razor`; `IssuingService` | TEST-BB-374 | I | |
| URS-BB-478 / FRS-BB-515 | Chart specimen edit uses the server's policy expiration | `SpecimenService.PreviewExpirationAsync`; `PatientChartSpecimensTab.razor`; `PatientDetail.razor` | TEST-BB-375 | I | |
| URS-BB-478 / FRS-BB-516 | Accession expiration preview matches accession | `PatientChartSpecimensTab.razor`; `SpecimenService.PreviewExpirationAsync` | TEST-BB-376 | I | |
| URS-BB-478 (demo data) | Demo specimens seeded with the policy expiration | `DatabaseSeeder` | TEST-BB-377 | I | |
| URS-BB-479 / FRS-BB-518 | Near-expiry reserved units name the patient | `InventoryService`; `AlertScanner`; `Inventory.razor` | TEST-BB-379 | I | |
| URS-BB-479 / FRS-BB-519 | Dashboard counts reserved units expiring soon | `ReadyToIssueAttentionRule.CardNote`; `Home.razor` | TEST-BB-380 | D | |
| URS-BB-480 / FRS-BB-520 | Exception catalog changes need a reason | `ExceptionCatalogChangeReasonRule`; `ExceptionDefinitionAdminService`; `AdminExceptions.razor` | TEST-BB-381 | D / I | |
| URS-BB-481 / FRS-BB-521 | Active compatibility table rule changes need a reason | `CompatibilityTableChangeReasonRule`; `CompatibilityRuleAdminService`; `AdminCompatibilityRules.razor` | TEST-BB-382 | D / I | |
| URS-BB-482 / FRS-BB-522 | Issue gate reads the active compatibility table, stricter only (OCD-052) | `CompatibilityTablePolicy`; `CompatibilityRuleValidator`; `IssuingService` | TEST-BB-383 | D / I | |
| URS-BB-482 / FRS-BB-523 | Admin table says what each row does at issue | `CompatibilityTablePolicy.DescribeAtIssue`; `AdminCompatibilityRules.razor` | TEST-BB-384 | D | |
| URS-BB-483 / FRS-BB-524 | Access changes need a reason and keep the before state | `AccessChangeReasonRule`; `UserAdminService` | TEST-BB-385 | I | |
| URS-BB-484 / FRS-BB-525 | Pre-specimen emergency release with controls (OCD-053) | `EmergencyPreSpecimenRule`; `IssueGate`; `Issuing.razor` | TEST-BB-386 | D / I | |
| URS-BB-484 / FRS-BB-526 | Ready to issue board offers pre-specimen emergency release | `IssuingService`; `Issuing.razor` | TEST-BB-387 | I | |
| URS-BB-444 / FRS-BB-527 | Incompatible retrospective crossmatch opens a deviation | `RetrospectiveCrossmatchIncompatibleRule`; `CompatibilityService` | TEST-BB-390 | D / I | |
| URS-BB-485 / FRS-BB-528 | Add an override authorizer as an outside provider | `OutsideProviderRule`; `OrderingProviderAdminService`; `AuthorizerField.razor` | TEST-BB-391 | D / I | |
| URS-BB-486 / FRS-BB-529 | Downtime back-entry of a paper issue, judged as of its time | `DowntimeBackEntryRule`; `IssuingService`; `Issuing.razor` | TEST-BB-392 | D / I | |
| URS-BB-487 / FRS-BB-530 | Facility setting: receive specimens by scan only | `SpecimenReceiptScanRule`; `SpecimenService`; specimen worklist; chart | TEST-BB-393 | D / I | |
| URS-BB-486 / FRS-BB-531 | Ward receipt and transfusion of a back-entered issue identified from the paper record | `DowntimeBackEntryRule`; `IssuingService`; `Issuing.razor` | TEST-BB-394 | D / I | |
| URS-BB-486 / FRS-BB-532 | Back-entered ward receipt keeps the paper receipt time; In transit asks for it instead of overdue | `DowntimeBackEntryRule`; `IssuingService`; `Issuing.razor` | TEST-BB-395 | D / I | |
| URS-BB-486 / FRS-BB-533 | Downtime snapshot counts back-entered issues still to complete | `DowntimeReconciliationService`; downtime page | TEST-BB-396 | I | |
| URS-BB-488 / FRS-BB-534 | Facility policy keys and defaults match the admin catalog | `FacilityPolicyService`; `FacilityPolicyCatalog` | TEST-BB-397 | A | |
| URS-BB-488 / FRS-BB-535 | Missing facility policies stored at their defaults with history | `DatabaseSeeder` | TEST-BB-398 | I | |
| URS-BB-489 / FRS-BB-536 | Interface error resolution note, audit, and recently resolved list | `Hl7InboundProcessor`; `Hl7OutboundSender`; HL7 page | TEST-BB-399 | I | |
| URS-BB-489 / FRS-BB-537 | Failed instrument messages: replay only when open, resolve with reason, audit | `InstrumentMessageFollowUpRule`; `AstmInboundProcessor`; Instruments page | TEST-BB-400 | D / I | |
| URS-BB-489 / FRS-BB-538 | Dashboard and downtime snapshot count open interface failures | `DashboardQueueCatalog`; `DashboardHome`; `DowntimeReconciliationService` | TEST-BB-401 | A / I | |
| URS-BB-490 / FRS-BB-539 | Report a reaction noticed after the transfusion | `LateReactionReportRule`; `ReactionInvestigationService`; chart Product history | TEST-BB-402 | D / I | |
| URS-BB-490 / FRS-BB-540 | Special requirement linked to the reaction investigation that led to it | `SpecialRequirementService`; Reactions page; chart | TEST-BB-403 | I | |
| URS-BB-490 / FRS-BB-541 | Reaction board shows and sorts by the next step | `ReactionNextStepRule`; Reactions page | TEST-BB-404 | D | |
| URS-BB-487 / FRS-BB-542 | Expired pending specimens say to reject, and the dashboard names them | `PendingSpecimenAttentionRule`; specimen worklist; dashboard | TEST-BB-405 | A | |
| URS-BB-491 / FRS-BB-543 | Quarantine release follows why the unit is held | `QuarantineReleaseRule`; `InventoryService`; quarantine board | TEST-BB-406 | D / I | |
| URS-BB-491 / FRS-BB-544 | Hold release with a reason, keeping the hold reason; not for expired units | `HoldReleaseRule`; `InventoryService`; hold board and unit page | TEST-BB-407 | D / I | |
| URS-BB-491 / FRS-BB-545 | Locate and inspect record what was found | `InventoryService`; discrepancy board and unit page | TEST-BB-408 | I | |
| URS-BB-492 / FRS-BB-546 | Reaction concluded and treatment chosen from admin lists at close | `ReactionConclusionRule`; `ReactionCatalogAdminService`; `ReactionInvestigationService` | TEST-BB-409 | D / I | |
| URS-BB-483 / FRS-BB-547 | Storage location changes record a reason | `StorageLocationChangeReasonRule`; `InventoryLocationAdminService` | TEST-BB-410 | D / I | |
| URS-BB-483 / FRS-BB-548 | Transport container and MTP pack changes record a reason | `ValidatedConfigChangeReasonRule`; container and pack admin | TEST-BB-411 | D / I | |
| URS-BB-493 / FRS-BB-549, FRS-BB-550 | Special requirements by unit category: typings, modifications, informational banner, issue procedures; start and end dates | `SpecialTransfusionRequirementRule`; `IssueGate`; `SpecialRequirementLoader`; `SpecialRequirementAdminService`; `SpecialRequirementService` | TEST-BB-412 | D / I | |
| URS-BB-493 / FRS-BB-551 | Unit tests (CMV, HbS) recorded on the unit, latest result counts, corrections with a reason | `UnitSpecialTestRule`; `UnitSpecialTestService` | TEST-BB-413 | D / I | |
| URS-BB-493 / FRS-BB-552 | Reserved units checked against a later special requirement on the chart | `PatientAllocationService.ListActiveAsync` | TEST-BB-414 | I | |
| URS-BB-494 / FRS-BB-553 | Several units issued to one patient without re-entering the patient and destination | `IssueRun`; `Issuing.razor` | TEST-BB-415 | D | |
| URS-BB-494 / FRS-BB-554 | A cooler received at the ward unit after unit, with the next unit offered | `IssueRun.NextToReceive`; `Issuing.razor` | TEST-BB-416 | D | |
| URS-BB-495 / FRS-BB-555 | Dispense and return sent to the EHR (BPS^O29) | `Hl7BpsBuilder`; `Hl7OutboundService` | TEST-BB-417 | D / I | |
| URS-BB-496 / FRS-BB-561 | Near-expiry units on the home screen | `DashboardQueueCatalog.NearExpiry`; `DashboardHome` | TEST-BB-423 | D | |
| URS-BB-496 / FRS-BB-562 | Near-expiry rows offer issue or allocation | `IssueRun.ForNearExpiry` | TEST-BB-424 | D | |
| URS-BB-497 / FRS-BB-563 | Lapsed reservations shown and released from Ready to issue | `ReadyToIssueAttentionRule.ReservationLapsed`; `CompatibilityService.ReleaseAllocationAsync` | TEST-BB-425 | D / I | |
| URS-BB-498 / FRS-BB-564 | Open product orders beside minimum stock | `MinimumStockService`; `MinimumStockRule.OpenOrdersExceedOnHand` | TEST-BB-426 | D / I | |
| URS-BB-499 / FRS-BB-566 | Entered results say Verify on the bench | `TestWorkItemDto.BenchActionLabelFor` | TEST-BB-427 | D | |
| URS-BB-499 / FRS-BB-567 | To verify filter on the test worklist | `TestWorklistView.ToVerify` | TEST-BB-428 | D | |
| URS-BB-500 / FRS-BB-568 | Handoff counts results to verify, lapsed reservations, near-expiry units | `ShiftHandoffService`; `ShiftHandoffDto.QueueSummary` | TEST-BB-429 | D / I | |
| URS-BB-501 / FRS-BB-569 | Printable downtime patient summary, audited print | `DowntimePatientSummaryService` | TEST-BB-430 | I | |
| URS-BB-502 / FRS-BB-570 | Downtime snapshot counts results to verify and lapsed reservations | `DowntimeReconciliationService` | TEST-BB-431 | I | |
| URS-BB-503 / FRS-BB-571 | Scan a tube to work its tests; Start testing after accept | `TestWorklistView.ForTube` | TEST-BB-432 | D | Accept prompt: run check not exercised |
| URS-BB-503 / FRS-BB-572 | Bench tube scan matches the label barcode | `TestWorklistView.ForTube` | TEST-BB-433 | D / I | |
| URS-BB-501 / FRS-BB-573 | One patient's downtime summary from the chart, audited print | `DowntimePatientSummaryService.GetAsync(patientId)` | TEST-BB-434 | I | |
| URS-BB-504 / FRS-BB-574 | Results to verify card on the home screen | `DashboardQueueCatalog.ToVerifyCard` | TEST-BB-435 | D | |
| URS-BB-505 / FRS-BB-575 | Patient list shows ABO/Rh, antibodies, special requirements | `PatientService.ListDtosAsync` | TEST-BB-436 | I | |
| URS-BB-505 / FRS-BB-576 | Top-bar lookup patient rows show type and alerts | `UniversalLookupService.PatientHitAsync` | TEST-BB-437 | I | |
| URS-BB-505 / FRS-BB-577 | Patient pickers show type and alerts; merged records marked | `PatientDto.PickerLabel` | TEST-BB-438 | D | |
| URS-BB-505 / FRS-BB-578 | Enforced requirements counted apart from informational notes | `PatientBloodBankFlags.NotesInEffect` | TEST-BB-440 | D / I | |
| URS-BB-506 / FRS-BB-579 | Compatibility reserve checks special requirements; banner for the chosen patient | `CompatibilityService.AllocateUnitAsync` | TEST-BB-441 | I | Banner: run check |
| URS-BB-506 / FRS-BB-580 | Compatibility reserve picker offers compatible units | `Compatibility.razor` | Run check | R | Page state; the compatible list is covered by PatientAllocationTests |
| URS-BB-507 / FRS-BB-581 | Reaction workup Test Group settings | `ReactionWorkupSettingsAdminService` | TEST-BB-442 | D / I | |
| URS-BB-507 / FRS-BB-582 | Pre- and post-transfusion specimens ordered by Test Group | `ReactionWorkupService` | TEST-BB-443, TEST-BB-445, TEST-BB-448 | D / I | |
| URS-BB-507 / FRS-BB-583 | Expired pre-transfusion tube usable for workup orders only (OCD-058) | `ReactionWorkupSpecimenRule.AllowsExpiredSpecimen` | TEST-BB-444, TEST-BB-445 | D / I | |
| URS-BB-507 / FRS-BB-584 | Close gate on verified workup results; repeat ABO/Rh from results | `ReactionWorkupCompletenessRule` | TEST-BB-446, TEST-BB-447 | D / I | |
| URS-BB-508 / FRS-BB-585 | Printable reaction investigation report, audited print | `ReactionInvestigationService.GetReportAsync` | TEST-BB-449 | I | |
| URS-BB-507 / FRS-BB-586 | Reaction workup lines marked on the bench | `TestWorkItemDto.ReactionWorkup` | TEST-BB-450 | I | |
| URS-BB-509 / FRS-BB-587 | Recollection asked for after a rejected tube | `SpecimenRecollectionRule` | TEST-BB-451 | I | |
| URS-BB-509 / FRS-BB-632 | No-result notice to the EHR when a tube is rejected (OCD-062) | `Hl7OutboundService.PublishSpecimenRejectedAsync`; `Hl7OruBuilder.BuildNoResult` | TEST-BB-498 | U, I | |
| URS-BB-509 / FRS-BB-588 | Recollect filter and home note | `TestWorklistView.Recollect`; `DashboardQueueCatalog.PendingTestsNote` | TEST-BB-452 | D | |
| URS-BB-510 / FRS-BB-589 | Move units by scan | `InventoryService.TransferByScanAsync` | TEST-BB-453 | I | |
| URS-BB-511 / FRS-BB-590 | Stock count by scan, audited | `InventoryService.ReconcileCountAsync` | TEST-BB-454 | I | |
| URS-BB-511 / FRS-BB-591 | Stock count history | `InventoryService.ListCountHistoryAsync` | TEST-BB-455 | I | |
| URS-BB-512 / FRS-BB-592 | Cooler check before dispatch, audited | `CoolerCheckService.CheckAsync` | TEST-BB-456 | I | |
| URS-BB-512 / FRS-BB-593 | Cooler check shown on In transit and at ward receipt | `ReadyToIssueFormCue.CoolerCheckNotice` | TEST-BB-457 | U | |
| URS-BB-513 / FRS-BB-594 | Return a cooler in one run | `IssueRun.NextToReturn` | TEST-BB-458 | U | |
| URS-BB-511 / FRS-BB-595 | Stock count follow-up: mark missing, found here | `InventoryService.MarkMissingAsync`; `InventoryService.LocateMissingAsync` | TEST-BB-459 | I | |
| URS-BB-512 / FRS-BB-596 | Coolers out and their checks in the shift handoff | `ShiftHandoffService.CreateAsync` | TEST-BB-460 | U, I | |
| URS-BB-512 / FRS-BB-597 | Cooler checks on the home In transit card | `DashboardQueueCatalog.InTransitNote` | TEST-BB-461 | U | |
| URS-BB-512 / FRS-BB-592 | Demo cooler checks: one per state | `DatabaseSeeder.EnsureCoolerCheckDemoAsync` | TEST-BB-462 | I | Demo data |
| URS-BB-507 / FRS-BB-598 | Reaction workup on the home Reactions card | `DashboardQueueCatalog.ReactionsNote` | TEST-BB-463 | U | |
| URS-BB-337 / FRS-BB-599 | Missing and damaged units on the supervisor queue | `SupervisorQueueService.ListAsync` | TEST-BB-464 | I, U | |
| URS-BB-509 / FRS-BB-600 | Tests with no specimen: bench view and STAT note | `TestWorklistView.NoSpecimen`; `DashboardQueueCatalog.PendingTestsNote` | TEST-BB-465 | U, I | |
| URS-BB-514 / FRS-BB-601 | Possible duplicate patients at registration | `PossibleDuplicatePatientRule`; `PatientService.CreateAsync` | TEST-BB-466 | U, I | |
| URS-BB-514 / FRS-BB-602 | Possible duplicates report, merge from it | `PatientService.ListPossibleDuplicatePairsAsync` | TEST-BB-467 | I | |
| URS-BB-411 / FRS-BB-603 | Supplier order received vs ordered | `SupplierOrderService.Reconcile`; `SupplierOrderService.ReceiveAsync` | TEST-BB-468 | I | |
| URS-BB-411 / FRS-BB-603 | Demo supplier order received short | `DatabaseSeeder.EnsureSupplyDemoAsync` | TEST-BB-469 | I | Demo data |
| URS-BB-515 / FRS-BB-604 | J/K between tests on the worklist | `ui.js` bench shortcut | TEST-BB-470 | U | |
| URS-BB-506 / FRS-BB-605 | Crossmatch unit picker offers the patient's units | `CrossmatchUnitOffer.Build` | TEST-BB-471 | U | |
| URS-BB-516 / FRS-BB-606 | Discard expired units by scan | `InventoryService.DiscardExpiredByScanAsync` | TEST-BB-472 | I | |
| URS-BB-516 / FRS-BB-607 | Expired on shelf home card | `DashboardQueueCatalog.ExpiredOnShelf` | TEST-BB-473 | U | |
| URS-BB-516 / FRS-BB-608 | Expired units on a shelf in the shift handoff | `ShiftHandoffService.CreateAsync`; `InventoryService.CountExpiredOnShelfAsync` | TEST-BB-474 | U, I | |
| URS-BB-517 / FRS-BB-609 | Return to supplier by scan; no repeat return or repeat missing | `InventoryService.ReturnToSupplierByScanAsync`; `ReturnToSupplierAsync`; `MarkMissingAsync` | TEST-BB-475 | I | |
| URS-BB-517 / FRS-BB-610 | Repeated status actions keep the first reason | `InventoryService.RefuseRepeat` | TEST-BB-476 | I | |
| URS-BB-518 / FRS-BB-611 | Test turnaround reports | `ReportSourceCatalog.TestTurnaround`; `ReportViewSql` | TEST-BB-477 | I | |
| URS-BB-519 / FRS-BB-612 | Patient antibody card, print audited | `DowntimePatientSummaryService.RecordAntibodyCardPrintedAsync` | TEST-BB-478 | I | |
| URS-BB-520 / FRS-BB-613 | User access review, dormant accounts | `UserAdminService.RecordAccessReviewAsync`; `DormantAccountRule` | TEST-BB-479 | U, I | |
| URS-BB-521 / FRS-BB-614 | Ward issue request, requested first at issue | `IssueRequestService`; `ReadyToIssueAttentionRule.IssuableFirst` | TEST-BB-480 | U, I | |
| URS-BB-521 / FRS-BB-615 | Visit location suggested as the issue destination | `PatientVisitLocation.For` | TEST-BB-481 | U | |
| URS-BB-521 / FRS-BB-616 | Chart issue panel destination from request or visit | `PatientVisitLocation.For` (visit list) | TEST-BB-482 | U | |
| URS-BB-521 / FRS-BB-633 | EHR dispense requests (OMB^O27) become issue requests (OCD-063) | `InterfaceDispenseRequestService`; `Hl7DispenseRequestMapper` | TEST-BB-499 | I | |
| URS-BB-522 / FRS-BB-620 | New order location from the visit; attending offered | `OrderVisitDefaults` | TEST-BB-486 | U | |
| URS-BB-523 / FRS-BB-622 | Chart links open the named tube, order, or visit's orders | `PatientChartUrls`; `PatientDetail.razor` | TEST-BB-488 | U | |
| URS-BB-524 / FRS-BB-623 | Deviation closes with a corrective action; list by severity and age | `DeviationStatusRule`; `DeviationService`; `DeviationListView` | TEST-BB-489 | U, I | |
| URS-BB-524 / FRS-BB-624 | Open deviations on the home screen, critical named | `DashboardQueueCatalog.DeviationsCard` | TEST-BB-490 | U | |
| URS-BB-524 / FRS-BB-625 | Deviations shown on, and recorded from, the unit and patient pages | `DeviationService.ListForRecordAsync`; `LinkedDeviations.razor` | TEST-BB-491 | I | |
| URS-BB-524 / FRS-BB-626 | Deviation record linked by scan or identifier | `DeviationRecordTypes.FromLookup`; `Deviations.razor` | TEST-BB-492 | U | |
| URS-BB-524 / FRS-BB-627 | Shift handoff counts open and critical deviations | `ShiftHandoffService`; `ShiftHandoffDto.QueueSummary` | TEST-BB-493 | U, I | |
| URS-BB-525 / FRS-BB-631 | Batch verification of eligible routine results (OCD-061) | `BatchVerifyRule`; `BatchVerifyService` | TEST-BB-497 | U, I | |
| URS-BB-526 / FRS-BB-635 | Audit trail found by scanning the record; unit page link | `LookupRecordType`; `Audit.razor` | TEST-BB-501 | U | |
| URS-BB-527 / FRS-BB-636 | Duplicate testing warned at order entry | `DuplicateTestOrderRule`; `OrderService.CreateAsync` | TEST-BB-502 | U, I | |
| URS-BB-528 / FRS-BB-637 | Current visit in the chart header | `CurrentVisit` | TEST-BB-503 | U | |
| URS-BB-529 / FRS-BB-638 | Visit, account, and other identifiers in the find box | `UniversalLookupService` | TEST-BB-504 | I | |
| URS-BB-530 / FRS-BB-639 | Where the patient is, on the list and in the find box | `CurrentVisit`; `PatientService`; `UniversalLookupService` | TEST-BB-505 | U, I | |
| URS-BB-531 / FRS-BB-640 | Patient pickers say where the patient is | `PatientDto.PickerLabel` | TEST-BB-506 | U, I | |
| URS-BB-532 / FRS-BB-641 | Below minimum stock home card | `DashboardQueueCatalog.LowStockCard` | TEST-BB-507 | U | |
| URS-BB-533 / FRS-BB-642 | Shift handoff counts products below minimum stock | `ShiftHandoffService` | TEST-BB-508 | U, I | |
| URS-BB-534 / FRS-BB-643 | Units on submitted supplier orders count as on order | `MinimumStockService`; `SupplierOrderService` | TEST-BB-509 | U, I | |
| URS-BB-535 / FRS-BB-644 | Overdue supplier orders | `SupplierOrderRule.IsArrivalOverdue` | TEST-BB-510 | U, I | |
| URS-BB-536 / FRS-BB-645 | Open alerts stay current; shortage alert follows orders | `AlertRule.Changed`; `AlertScanner` | TEST-BB-511 | U, I | |
| URS-BB-537 / FRS-BB-646 | Acknowledged alert raised again when more severe | `AlertRule.RaisesAgain` | TEST-BB-512 | U, I | |
| URS-BB-538 / FRS-BB-647 | Collector required to accept a tube (policy) | `SpecimenCollectorRule` | TEST-BB-513 | U, I | OCD-064 |
| URS-BB-539 / FRS-BB-648 | Accessioned tubes linked to their visit | `SpecimenService.AccessionAsync` | TEST-BB-514 | I | |
| URS-BB-540 / FRS-BB-649 | Choose the tube's visit at accession; visit on Specimens | `CurrentVisit.DefaultForNewTube` | TEST-BB-515 | U | |
| URS-BB-541 / FRS-BB-650 | Numeric and titer test settings | `TestDefinition`; `TestDefinitionValidator` | TEST-BB-518, TEST-BB-521 | U, I | |
| URS-BB-542 / FRS-BB-651 | Numeric results checked and flagged | `NumericResultRule` | TEST-BB-516, TEST-BB-519 | U, I | |
| URS-BB-543 / FRS-BB-652 | Titer entry, endpoint, and score | `TiterRule` | TEST-BB-517, TEST-BB-519 | U, I | OCD-065 |
| URS-BB-544 / FRS-BB-653 | Titer display, trend, and EHR value | `ResultValueText`; `PatientTestHistoryService` | TEST-BB-517, TEST-BB-519 | U, I | OCD-065 |
| URS-BB-545 / FRS-BB-654 | Example tests seeded as drafts | `DatabaseSeeder.TestCatalogExamples` | TEST-BB-520 | I | OCD-065 |
| URS-BB-546 / FRS-BB-655 | Numeric reference range sent in OBX-7 | `Hl7OruBuilder` | TEST-BB-522 | I | |
| URS-BB-547 / FRS-BB-656 | LOINC code per test in OBX-3 | `LoincCodeRule`; `Hl7OruBuilder` | TEST-BB-523 | U, I | |
| URS-BB-548 / FRS-BB-657 | Translations for all interfaces or one interface, local value lists, reason | `InterfaceValueTranslator`; `InterfaceTranslationAdminService`; `InterfaceValueSets` | TEST-BB-524, TEST-BB-525 | U, I | |
| URS-BB-548 / FRS-BB-658 | Translations admin page and starter rows | `AdminHl7Translations.razor`; `DatabaseSeeder.InterfaceTranslations` | TEST-BB-528 | I | |
| URS-BB-549 / FRS-BB-659 | Grouper precedence in and out; unknown order code to the error queue | `TestCodeTranslationRule`; `Hl7InboundProcessor`; `Hl7OutboundService` | TEST-BB-526 | I | |
| URS-BB-550 / FRS-BB-660 | Race, ethnicity, patient class through the translations | `Hl7AdtMapper`; `Hl7OruBuilder`; `Hl7DftBuilder`; `Hl7BpsBuilder`; `PatientService` | TEST-BB-527 | U, I | |
| URS-BB-550 / FRS-BB-661 | Unmapped values listed, resolved, dismissed; home card | `InterfaceUnmappedValueService`; `DashboardQueueCatalog` | TEST-BB-525, TEST-BB-526, TEST-BB-528 | U, I | |
| URS-BB-551 / FRS-BB-662 | Translation rows imported from a paste or CSV, exported as CSV | `InterfaceTranslationImport`; `AdminHl7Translations.razor` | TEST-BB-529 | U | |
| URS-BB-552 / FRS-BB-663 | Per-instrument translation table and translator | `InstrumentValueTranslator`; `InstrumentInterfaceValidator`; migration | TEST-BB-535, TEST-BB-536 | U, I | |
| URS-BB-552 / FRS-BB-664 | Instrument Translations tab, admin checks, Echo seed | `AdminInstruments.razor`; `InstrumentInterfaceAdminService`; `DatabaseSeeder.Instruments` | TEST-BB-530, TEST-BB-534, TEST-BB-536 | I | |
| URS-BB-553 / FRS-BB-665 | Unknown or unordered instrument codes not posted; unmapped listed | `AstmInboundProcessor`; `AstmOrderBuilder`; `InterfaceUnmappedValueService` | TEST-BB-530, TEST-BB-531, TEST-BB-533 | I | |
| URS-BB-554 / FRS-BB-666 | Instrument error codes Hold / Warn / Ignore | `InstrumentValueTranslator.ErrorAction`; `AstmInboundProcessor` | TEST-BB-532, TEST-BB-535 | U, I | OCD-066 |
| URS-BB-555 / FRS-BB-667 | Release a held instrument result with a reason | `InstrumentMessageFollowUpRule`; `AstmInboundProcessor.ReleaseHeldAsync`; `Instruments.razor` | TEST-BB-537, TEST-BB-538 | U, I | OCD-066 |
| URS-BB-554 / FRS-BB-668 | Error code table with meanings decides each code's action | `InstrumentValueTranslator.Describe`; `AdminInstruments.razor`; `InterfaceTranslationImport.ParseInstrument` | TEST-BB-539 | U, I | OCD-066 (decided) |
| URS-BB-556 / FRS-BB-669 | Held instrument results on the home card and a held filter | `DashboardQueueCatalog.InstrumentFailuresCard`; `Instruments.razor` | TEST-BB-540, TEST-BB-401 | U | |
| URS-BB-557 / FRS-BB-670 | Reagent lots recorded on manual results; lot lookback | `ReagentLotUseRule`; `ReagentQcService`; `ResultService`; `Reagents.razor` | TEST-BB-541, TEST-BB-542, TEST-BB-543 | U, I | |
| URS-BB-558 / FRS-BB-671 | Lots shown on chart results; entry warnings for missing lots and QC | `ReagentLotUseRule.EntryWarnings`; `ReagentQcService.LotLabelsForResultsAsync`; `PatientDetail.razor` | TEST-BB-544 | U, I | |
| URS-BB-558 / FRS-BB-672 | Lots on worklist lines for the verifier | `TestWorklistService`; `TestWorklist.razor`; `PatientChartTestsTab.razor` | TEST-BB-545 | I | |
| URS-BB-559 / FRS-BB-673 | Failed QC names and opens the results to review | `ReagentLotUseRule.ReviewSinceUtc`; `ReagentQcService`; `AlertScanner`; `Reagents.razor` | TEST-BB-546 | U, I | |
| URS-BB-560 / FRS-BB-674 | Mark a result reviewed for a failed lot | `ReagentLotUseRule.EvaluateReview`; `ReagentQcService.ReviewLotResultAsync`; `Reagents.razor` | TEST-BB-547 | U, I | |
| URS-BB-561 / FRS-BB-675 | Verified results in the FHIR API with LOINC | `FhirMapper.TestResult`; `FhirReadService` | TEST-BB-548, TEST-BB-320 | I | OCD-043 |
| URS-BB-562 / FRS-BB-676 | Several accepted specimen types per test | `AcceptedSpecimenTypes`; `SpecimenTypeCompatibilityRule`; `TestDefinitionValidator`; `AdminTests.razor` | TEST-BB-549 | U | |
| URS-BB-562 / FRS-BB-677 | Order entry shows accepted and common specimen types | `AcceptedSpecimenTypes.Common`; `AcceptedSpecimenTypes.OrderNote`; `PatientChartOrdersTab.razor` | TEST-BB-550 | U | |
| URS-BB-563 / FRS-BB-678 | FHIR DiagnosticReport per order | `FhirMapper.DiagnosticReport`; `FhirReadService`; `FhirEndpoints` | TEST-BB-551 | I | OCD-043 |
| URS-BB-564 / FRS-BB-679 | FHIR Specimen; results and reports point at their tube | `FhirMapper.Specimen`; `FhirReadService`; `FhirEndpoints` | TEST-BB-552, TEST-BB-551 | I | OCD-043 |
| URS-BB-565 / FRS-BB-680 | Handoff counts instrument failures and failed reagent lots | `ShiftHandoffService` | TEST-BB-553 | I | |
| URS-BB-565 / FRS-BB-681 | Handoff counts HL7 errors and unmapped interface values | `ShiftHandoffService` | TEST-BB-554 | I | |
| URS-BB-566 / FRS-BB-682 | Handoff preview before recording | `ShiftHandoffService.PreviewAsync`; `ShiftHandoff.razor` | TEST-BB-555 | I | |
| URS-BB-567 / FRS-BB-683 | Handoff queues link to their boards, urgent first | `ShiftHandoffItems`; `HandoffItemLinks.razor` | TEST-BB-556 | U | |
| URS-BB-567 / FRS-BB-684 | Home handoff card names urgent items | `DashboardQueueCatalog.HandoffNote` | TEST-BB-557 | U | |
| URS-BB-568 / FRS-BB-685 | Reagent QC worklist follows the lot's current state; expired open lots flagged | `ReagentQcWorklistRule`; `ReagentLotUseRule.EntryWarnings`; `DashboardQueueCatalog.ReagentQcNote` | TEST-BB-558 | U | |
| URS-BB-569 / FRS-BB-686 | Reagent lot lifecycle controls and audit | `ReagentLotRule`; `ReagentQcService`; `Reagents.razor` | TEST-BB-559 | U, I | |
| URS-BB-570 / FRS-BB-687 | Reagent lot near expiry with no next lot: receive one | `ReagentQcWorklistRule`; `DashboardQueueCatalog.ReagentQcNote`; `AlertScanner`; `Reagents.razor` | TEST-BB-560 | U, I | |
| URS-BB-571 / FRS-BB-688 | Specimens-tab accession names waiting orders and their accepted types | `SpecimenTypeOrderHint`; `PatientChartSpecimensTab.razor` | TEST-BB-561 | U | |
| URS-BB-572 / FRS-BB-689 | Link a new tube to the waiting orders at accession | `SpecimenTypeOrderHint.LinkableOnAccession`; `PatientChartSpecimensTab.razor`; `PatientDetail.AccessionAsync`; `OrderService.LinkSpecimenAsync` | TEST-BB-562 | U | |
| URS-BB-573 / FRS-BB-690 | Offer to link an accepted tube to its waiting orders | `WaitingOrderLinkPrompt.razor`; `SpecimenTypeOrderHint.OrderList` / `LinkOutcome`; `TestWorklist.razor`; `PatientDetail.razor` | TEST-BB-563 | U | |
| URS-BB-574 / FRS-BB-691 | Modification device and irradiation dose indicator | `ModificationDeviceRule`; `BloodProductModificationService.ExecuteAsync`; `Modifications.razor` | TEST-BB-564 | U, I | OCD-067 |
| URS-BB-575 / FRS-BB-692 | Thawed shelf life per auto-thaw product code | `ThawedExpirationRule`; `AutoThawService`; `AutoThawProductAdminService.SetShelfLifeAsync`; `AdminAutoThawProducts.razor` | TEST-BB-565 | U, I | OCD-068 |
| URS-BB-576 / FRS-BB-693 | Reflex line provenance and bench notice | `ResultService.ApplyReflexRulesAsync`; `TestWorklistView.NewReflexNote` / `ReflexLabel`; `TestWorklist.razor` | TEST-BB-566 | U, I | |
| URS-BB-577 / FRS-BB-694 | Reflex test flagged when its trigger is corrected or invalidated | `ReflexTriggerChangeRule`; `TestWorklistService`; `TestWorklist.razor` | TEST-BB-567 | U, I | |
| URS-BB-578 / FRS-BB-695 | PID-3 MRN chosen by identifier type; other identifiers kept | `Hl7PatientIdentifiers`; `Hl7Mappers`; `Hl7InboundProcessor.HandleAdtAsync`; `PatientHistoricalAliasWriter.RecordExternalIdentifiersAsync` | TEST-BB-568 | U, I | |
| URS-BB-579 / FRS-BB-696 | Shared external identifier flags a possible duplicate | `PatientHistoricalAliasWriter`; `Hl7InboundProcessor.HandleAdtAsync`; `PatientService.ListPossibleDuplicatePairsAsync`; `PatientDuplicates.razor` | TEST-BB-569 | I | |
| URS-BB-580 / FRS-BB-697 | Shared identifier: link to the other chart; one copy after merge | `ExternalIdentifierAuthority`; `PatientMergeService`; `PatientChartHeader.razor`; `Patients.razor` | TEST-BB-570 | U, I | |
| URS-BB-581 / FRS-BB-698 | Possible duplicates home card | `DashboardQueueCatalog.PossibleDuplicatesNote`; `Home.razor` | TEST-BB-571 | U | |
| URS-BB-582 / FRS-BB-699 | Dismiss a possible-duplicate pair as different people | `PatientService.DismissPossibleDuplicateAsync`; `PossibleDuplicatePatientRule.StillDismissed`; `PatientDuplicates.razor` | TEST-BB-572 | U, I | |
| URS-BB-583 / FRS-BB-700 | RhIG evaluation record | `RhigEvaluationRule`; `RhigEvaluationService`; `PatientChartRhigTab.razor` | TEST-BB-573 | U, I | OCD-069 |
| URS-BB-584 / FRS-BB-701 | Open RhIG evaluations queue and home card | `RhigEvaluationService.ListOpenAsync`; `RhigQueue.razor`; `DashboardQueueCatalog.RhigQueueNote` | TEST-BB-574 | U, I | OCD-069 |
| URS-BB-585 / FRS-BB-702 | RhIG given: lot, vials, time | `RhigEvaluationRule.EvaluateGiven`; `RhigEvaluationService.RecordGivenAsync`; `PatientChartRhigTab.razor`; `RhigQueue.razor` | TEST-BB-575 | U, I | OCD-069 |
| URS-BB-586 / FRS-BB-703 | RhIG lot recall trace and timeline events | `RhigEvaluationService.FindByLotAsync`; `PatientTimelineService.RhigEvents`; `RhigQueue.razor` | TEST-BB-576 | I | |
| URS-BB-587 / FRS-BB-704 | Shift handoff counts RhIG evaluations | `ShiftHandoffService`; `ShiftHandoffItems` | TEST-BB-577 | U, I | |
| URS-BB-588 / FRS-BB-705 | RhIG lot in the top-bar lookup | `UniversalLookupService.ExactRhigLotsAsync`; `GlobalLookupBar.razor`; `RhigQueue.razor` | TEST-BB-579 | I | |
| URS-BB-589 / FRS-BB-706 | RhIG outstanding on the downtime sheet | `RhigEvaluationRule.OutstandingLine`; `DowntimePatientSummaryService`; `DowntimePatients.razor` | TEST-BB-580 | U, I | |
| URS-BB-590 / FRS-BB-707 | Tube storage by scan with history | `SpecimenStorageRule`; `SpecimenStorageService`; `StoreTubes.razor`; `SpecimenTimelineService` | TEST-BB-581 | U, I | OCD-070 |
| URS-BB-591 / FRS-BB-708 | Tube storage shown on lookup and reaction workup | `UniversalLookupService`; `ReactionWorkupReader`; `Reactions.razor` | TEST-BB-582 | I | |
| URS-BB-592 / FRS-BB-709 | Tubes recorded in a place | `SpecimenStorageService.ListInPlaceAsync`; `StoreTubes.razor` | TEST-BB-583 | I | |
| URS-BB-593 / FRS-BB-710 | One spelling per storage place | `SpecimenStorageRule`; `SpecimenStorageService.KnownPlacesAsync`; `StoreTubes.razor` | TEST-BB-584 | U, I | |
| URS-BB-594 / FRS-BB-711 | RhIG ready to complete on the Supervisor queue | `SupervisorQueueService`; `RhigEvaluationRule.Summary`; `SupervisorQueue.razor` | TEST-BB-585 | I | |
| URS-BB-595 / FRS-BB-712 | Offer to store a finished tube | `TestWorklistView.TubeFinished`; `TestWorklist.razor`; `StoreTubes.razor` | TEST-BB-586 | U | |
| URS-BB-596 / FRS-BB-713 | Discard stored tubes, due-for-discard list | `SpecimenDiscardRule`; `SpecimenStorageService.DiscardAsync/ListDueForDiscardAsync`; `StoreTubes.razor` | TEST-BB-587, TEST-BB-588 | U, I | OCD-070 |
| URS-BB-597 / FRS-BB-714 | Tubes due for discard home card | `DashboardQueueCatalog`; `DashboardHome`; `Home.razor` | TEST-BB-589 | U | OCD-070 |
| URS-BB-598 / FRS-BB-715 | Unidentified emergency patients; merge moves RhIG evaluations | `UnidentifiedPatientRule`; `PatientService.CreateUnidentifiedAsync`; `PatientMergeService.IdentifyAsync`; `Patients.razor`; `PatientChartHeader.razor` | TEST-BB-590, TEST-BB-591 | U, I | OCD-071 |
| URS-BB-599 / FRS-BB-716 | Register an unidentified patient from the issue form; demo | `UnidentifiedPatientRegister.razor`; `Issuing.razor`; `UnidentifiedPatientRule.IssueTypeFor`; `DatabaseSeeder.Unidentified.cs` | TEST-BB-592, TEST-BB-593 | U, I | OCD-071 |
| URS-BB-600 / FRS-BB-717 | Release no-longer-needed reservations to stock together | `ReadyToIssueAttentionRule.ReleaseCandidates`; `CompatibilityService.ReleaseAllocationsAsync`; `Issuing.razor` | TEST-BB-594, TEST-BB-595 | U, I | |
| URS-BB-601 / FRS-BB-718 | Ship units to another facility; recall notifies it | `ShipOutRule`; `InventoryService.ShipOutByScanAsync`; `LookbackService.RecallByDinAsync`; `InventoryShipOut.razor` | TEST-BB-596, TEST-BB-597, TEST-BB-598 | U, I | OCD-072 |
| URS-BB-602 / FRS-BB-719 | Recent shipments and facility suggestions; demo shipment | `ShipOutRule.ShipmentKey`; `InventoryService.ListShipmentsAsync/KnownShipFacilitiesAsync`; `InventoryShipOut.razor`; `DatabaseSeeder.ShipOut.cs` | TEST-BB-599, TEST-BB-600, TEST-BB-601 | U, I | OCD-072 |
| URS-BB-603 / FRS-BB-720 | Outside antibody reports | `OutsideAntibodyReportRule`; `ImmunohematologyService.AddAntibodyAsync`; `PatientChartOverviewTab.razor`; `DowntimePatientSummaryService` | TEST-BB-602, TEST-BB-603, TEST-BB-604 | U, I | OCD-073 |
| URS-BB-604 / FRS-BB-721 | Mother and infant charts linked | `MotherInfantLinkRule`; `PatientService.LinkMotherAsync/UnlinkMotherAsync/GetFamilyAsync`; `PatientMergeService`; `PatientChartHeader.razor`; `DatabaseSeeder.MotherInfant.cs` | TEST-BB-605, TEST-BB-606, TEST-BB-607 | U, I | OCD-074 |
| URS-BB-605 / FRS-BB-722 | Infant Rh suggested on the mother's RhIG evaluation | `MotherInfantLinkRule.SuggestInfantRh/OfferLink`; `PatientChartRhigTab.razor`; `PatientChartHeader.razor` | TEST-BB-608, TEST-BB-609 | U, I | OCD-074 |
| URS-BB-606 / FRS-BB-723 | Newborn linked to the mother from ADT PID-21 | `InterfaceDataItemCatalog`; `Hl7AdtMapper`; `Hl7InboundProcessor.LinkMotherFromAdtAsync` | TEST-BB-610, TEST-BB-611 | U, I | |
| URS-BB-607 / FRS-BB-724 | Shipment lookup; outside antibody on the timeline | `UniversalLookupService.ExactShipmentsAsync`; `InventoryShipOut.razor`; `PatientTimelineService` | TEST-BB-612, TEST-BB-613 | I | |
| URS-BB-608 / FRS-BB-725 | Recent patients in the lookup | `UniversalLookupService.RecentPatientsAsync`; `AuditQuery.ListLatestForUserAsync`; `GlobalLookupBar.razor` | TEST-BB-614 | I | |
| URS-BB-609 / FRS-BB-726 | Unidentified patients and tubes due on the handoff | `ShiftHandoffService`; `ShiftHandoffItems` | TEST-BB-615, TEST-BB-616 | U, I | |
| URS-BB-610 / FRS-BB-727 | Units still out under an earlier identity | `IssuedUnderEarlierIdentityRule`; `PatientMergeService.ListIssuedUnderEarlierIdentityAsync/IdentifyAsync`; `PatientChartHeader.razor` | TEST-BB-617, TEST-BB-618 | U, I | OCD-071 |
| URS-BB-611 / FRS-BB-728 | Earlier identity on the ward and bedside boards | `IssuedUnderEarlierIdentityRule`; `IssuingDtos`; `Issuing.razor` | TEST-BB-619, TEST-BB-620 | U, I | OCD-071 |
| URS-BB-612 / FRS-BB-729 | Blood orders to prepare | `BloodOrderPreparationRule`; `BloodOrderWorklistService`; `BloodOrders.razor`; `DashboardQueueCatalog` | TEST-BB-621, TEST-BB-622, TEST-BB-623, TEST-BB-624 | U, I | |
| URS-BB-613 / FRS-BB-730 | Reserve form opened on the order from the worklist | `BloodOrderPreparationRule.NextStepHref`; `BloodOrderWorklistService`; `PatientDetail.razor` | TEST-BB-625, TEST-BB-626, TEST-BB-627, TEST-BB-628 | U, I | |
| URS-BB-614 / FRS-BB-731 | Order needed-by time | `OrderNeededByRule`; `OrderService.CreateAsync`; `Hl7OrmMapper`; `BloodOrderWorklistService`; `PatientChartOrdersTab.razor` | TEST-BB-629, TEST-BB-630, TEST-BB-631, TEST-BB-632 | U, I | |
| URS-BB-615 / FRS-BB-732 | Change an order's needed-by time | `OrderService.SetNeededByAsync`; `PatientChartOrdersTab.razor` | TEST-BB-633 | I | |
| URS-BB-616 / FRS-BB-733 | Blood orders on the shift handoff | `ShiftHandoffService`; `ShiftHandoffItems` | TEST-BB-634, TEST-BB-635 | U, I | |
| URS-BB-617 / FRS-BB-734 | Blood orders on the downtime sheet | `BloodOrderPreparationRule.DowntimeLine`; `DowntimePatientSummaryService`; `DowntimePatients.razor` | TEST-BB-636, TEST-BB-637 | U, I | |
| URS-BB-618 / FRS-BB-735 | Order progress on the reserve form | `BloodOrderPreparationRule.ReserveProgress`; `BloodOrderWorklistService.GetProgressAsync`; `PatientChartProductsTab.razor` | TEST-BB-638, TEST-BB-639 | U, I | |
| URS-BB-619 / FRS-BB-736 | Blood order turnaround reports | `BloodOrderTurnaroundRule`; `ReportSourceCatalog.BloodOrderTurnaround`; `EfReportSourceReader`; `ReportViewSql` | TEST-BB-640, TEST-BB-641 | U, I | |
| URS-BB-620 / FRS-BB-737 | Order history | `OrderTimelineService`; `OrderTimelinePanel.razor`; `PatientChartOrdersTab.razor` | TEST-BB-642 | I | |
| URS-BB-621 / FRS-BB-738 | Order history from search and the worklist | `OrderHistoryLinkRule`; `PatientChartOrdersTab.razor`; `BloodOrders.razor` | TEST-BB-643 | U | |
| URS-BB-622 / FRS-BB-739 | Special requirements on Blood orders to prepare | `BloodOrderWorklistService`; `BloodOrders.razor` | TEST-BB-644 | I | |
| URS-BB-623 / FRS-BB-740 | One wording for special requirements | `SpecialRequirementLabel`; `SpecialRequirementDto.From` | TEST-BB-645 | U | |
| URS-BB-624 / FRS-BB-741 | Nothing runs past its card | `app.css` (`.table-scroll`, card container query); web components | TEST-BB-646 | U | |
| URS-BB-625 / FRS-BB-742 | Blood orders needed soon | `OrderNeededByRule.DueSoon`; `BloodOrderWorklistService`; `DashboardQueueCatalog.BloodOrdersNote`; `BloodOrders.razor` | TEST-BB-647, TEST-BB-648 | U, I | OCD-075 |
| URS-BB-626 / FRS-BB-743 | Blood orders needed soon on the shift handoff | `ShiftHandoffService`; `ShiftHandoffItems` | TEST-BB-649, TEST-BB-650 | U, I | OCD-075 |
| URS-BB-627 / FRS-BB-744 | Needed-by on the issue desk | `IssuingService.ListReadyToIssueAllocationsAsync`; `ReadyToIssueAttentionRule.IssuableFirst`; `Issuing.razor` | TEST-BB-651, TEST-BB-652, TEST-BB-661 | U, I | OCD-075 |
| URS-BB-628 / FRS-BB-745 | Specimen or crossmatch ends before needed-by | `OrderNeededByRule.ExpiresBeforeNeeded`; `BloodOrderWorklistService`; `IssuingService`; `BloodOrders.razor`; `Issuing.razor` | TEST-BB-653, TEST-BB-654, TEST-BB-655, TEST-BB-660 | U, I | |
| URS-BB-629 / FRS-BB-746 | Next step: a new specimen for the needed-by time | `BloodOrderPreparationRule.NextStep`; `BloodOrderWorklistService`; demo `ORD-SURG-DEMO` | TEST-BB-656, TEST-BB-657, TEST-BB-658 | U, I | |
| URS-BB-630 / FRS-BB-747 | Find a cooler in transit by scan | `UniversalLookupService`; `LookupRecordType` | TEST-BB-659 | I | |
| URS-BB-631 / FRS-BB-748 | Every page renders with an empty API | Web pages | TEST-BB-662, TEST-BB-663, TEST-BB-664 | U | |
| URS-BB-632 / FRS-BB-749 | Needed-by marks on the chart's Orders tab | `OrderService`; `PatientChartOrdersTab.razor` | TEST-BB-665, TEST-BB-666 | U, I | OCD-075 |
| URS-BB-633 / FRS-BB-750 | Outside antibody reports on the chart warning; safety banners rendered | `PatientChartHeader.razor`; `PatientRequirementsBanner.razor` | TEST-BB-667, TEST-BB-668 | U | |
| URS-BB-634 / FRS-BB-751 | Outside reports named in brief antibody lists | `PatientBloodBankFlags.ActiveAntibodies`; `DowntimePatientSummaryService` | TEST-BB-669 | U | |
| URS-BB-635 / FRS-BB-752 | One antibody wording at issue, bench, and reaction | `OutsideAntibodyReportRule.HistoryEntry`; `IssuingService`; `TestWorklistService`; `ReactionInvestigationService`; `PatientChartHeader.razor` | TEST-BB-670, TEST-BB-671, TEST-BB-672 | U, I | |
| URS-BB-636 / FRS-BB-753 | Requirement hard stops named as on the chart | `SpecialRequirementCatalog`; `SpecialTransfusionRequirementRule` | TEST-BB-673, TEST-BB-674 | U | |
| URS-BB-637 / FRS-BB-754 | Reserve form: one entry per order, units of the order's product | `ChartAllocatableOrders`; `PatientChartProductsTab.razor`; `PatientDetail.razor` | TEST-BB-675, TEST-BB-676 | U | |
| URS-BB-638 / FRS-BB-755 | Shared notice said once on Ready to issue | `ReadyToIssueAttentionRule`; `Issuing.razor` | TEST-BB-677, TEST-BB-678 | U | |
| URS-BB-639 / FRS-BB-756 | Dropdown choices, badges, and status cells in words | `Ui.EnumText`; `Ui.StatusLabel`; web components | TEST-BB-679, TEST-BB-680, TEST-BB-681 | U | |
| URS-BB-640 / FRS-BB-757 | Required reactions start blank; save refused until entered | `ReactionInterpretationSuggestion.MissingReadings`; `TestResultEntryPanel.razor` | TEST-BB-682, TEST-BB-683, TEST-BB-684, TEST-BB-685 | A, U | |
| URS-BB-641 / FRS-BB-758 | Crossmatch result unchosen; positive reaction never Compatible | `CrossmatchReactionRule`; `ResultService`; `TestResultEntryPanel.razor`; `CrossmatchEntryDialog.razor`; `Compatibility.razor` | TEST-BB-686, TEST-BB-687, TEST-BB-688, TEST-BB-689 | D, I, U | |
| URS-BB-642 / FRS-BB-759 | No pre-filled ABO/Rh or reaction on typing forms; check cells not counted | `TestResultEntryPanel.razor`; `PatientDetail.razor`; `ProductRetypeEntryPanel.razor`; `ReactionInterpretationSuggestion`; `CrossmatchReactionRule` | TEST-BB-690 to TEST-BB-695 | A, D, U | |
| URS-BB-643 / FRS-BB-760 | Manual chart type and delivery unit type start unchosen, not carried | `PatientChartOverviewTab.razor`; `PatientDetail.razor`; `DeliveryReceive.razor` | TEST-BB-696, TEST-BB-697 | U | |
| URS-BB-644 / FRS-BB-761 | ABID reaction changes audited; unchanged saves change nothing | `AntibodyIdentificationService.RecordReactionsAsync`; `AntibodyIdentification.razor` | TEST-BB-698 | I | |
| URS-BB-645 / FRS-BB-762 | eXM requires a verified negative screen on the (current) specimen | `AntibodyScreenCompatLoader`; `CompatibilityService`; `ElectronicCrossmatchEligibilityService`; `IssuingService`; `ElectronicCrossmatchEligibilityRule` | TEST-BB-699, TEST-BB-700 | I | |
| URS-BB-646 / FRS-BB-763 | Reaction question answered explicitly when finishing a transfusion | `IssuingService`; `IssuingDtos`; `Issuing.razor` | TEST-BB-701, TEST-BB-702 | I, U | |
| URS-BB-647 / FRS-BB-764 | Transfusion disposition chosen explicitly | `IssuingService`; `IssuingDtos`; `Issuing.razor` | TEST-BB-703 | I | |
| URS-BB-648 / FRS-BB-765 | Expiry alert names patients whose reserved units expired | `InventoryService`; `AlertScanner`; `ExpiredUnitSweepService` | TEST-BB-704, TEST-BB-705 | A, I | |
| URS-BB-649 / FRS-BB-766 | Blood orders name a reserved unit lost to expiry | `BloodOrderWorklistService`; `DashboardQueueCatalog`; `BloodOrders.razor` | TEST-BB-706 to TEST-BB-708 | A, I, U | |
| URS-BB-650 / FRS-BB-767 | Reservation outcomes in words on timelines | `AllocationTimelineNote`; timeline services | TEST-BB-709 | A, I | |
| URS-BB-651 / FRS-BB-768 | Idle MTP reminder (banner and alert) | `MtpIdleRule`; `AlertScanner`; `MtpActivationService`; `Issuing.razor`; facility policy | TEST-BB-712, TEST-BB-713 | D, I | OCD-076 |
| URS-BB-652 / FRS-BB-769 | Times shown in local time | web components; `CurrentSpecimenBanner` | TEST-BB-715, TEST-BB-716 | D, U | |
| URS-BB-653 / FRS-BB-770 | Inventory search lists stock by default; unit number finds any unit | `InventorySearchScope`; `Inventory.razor` | TEST-BB-719 | U | |
| URS-BB-654 / FRS-BB-771 | Near expiry discard coded, verified, after use actions | `Inventory.razor` | TEST-BB-720 | U | |
| URS-BB-655 / FRS-BB-772 | Retype board scan | `RetypeBoardScan`; `Inventory.razor` | TEST-BB-721 | U | |
| URS-BB-656 / FRS-BB-773 | Final disposition rows carry the next step | `Issuing.razor` | TEST-BB-724 | U | |
| URS-BB-657 / FRS-BB-774 | Final disposition card and rows say how far past due | `DashboardQueueCatalog.cs`, `Home.razor`, `Issuing.razor` | TEST-BB-725, TEST-BB-726, TEST-BB-724 | U | |
| URS-BB-658 / FRS-BB-775 | Second ABO/Rh rows say what is ordered | `IssuingService.cs`, `Issuing.razor`, `PatientDetail.razor`, `DashboardQueueCatalog.cs`, `DashboardHomeLayout.cs` | TEST-BB-727, TEST-BB-728, TEST-BB-729 | U, I | |
| URS-BB-659 / FRS-BB-776 | Unidentified charts open past the reminder | `UnidentifiedPatientRule`; `PatientService.ListUnidentifiedAsync`; `DashboardQueueCatalog.cs`; `Home.razor`; `Patients.razor`; facility policy | TEST-BB-730, TEST-BB-731 | U, I | OCD-077 |
| URS-BB-660 / FRS-BB-777 | Due-for-discard pull list by place | `TubePullList.cs`; `StoreTubes.razor`; `app.css` | TEST-BB-732, TEST-BB-733 | U | |
| URS-BB-661 / FRS-BB-778 | HL7 errors say how long they have waited | `Hl7Endpoints.cs`; `ViewModels.cs`; `Hl7.razor`; `DashboardQueueCatalog.cs`; `Home.razor` | TEST-BB-734, TEST-BB-735 | U | |
| URS-BB-662 / FRS-BB-779 | Instrument messages dated; open failures say how long they have waited | `Instruments.razor`; `DashboardQueueCatalog.cs`; `Home.razor` | TEST-BB-736, TEST-BB-737 | U | |
| URS-BB-663 / FRS-BB-780 | Short times name their day | `ClockText.cs`; `Issuing.razor`; `UnitDetail.razor`; `CoolerCheck.razor`; `VerificationDeadlineBadge.razor`; `Instruments.razor` | TEST-BB-738, TEST-BB-739, TEST-BB-740 | U | |
| URS-BB-664 / FRS-BB-781 | Collect-a-specimen steps open the accession form | `BloodOrderPreparationRule.cs`; `Issuing.razor`; `PatientDetail.razor` | TEST-BB-741 (and the updated blood-order href tests) | U, I | |
| URS-BB-665 / FRS-BB-782 | Release review leaves open-order units unticked | `ReadyToIssueAttentionRule.cs`; `Issuing.razor` | TEST-BB-742, TEST-BB-743 | U | |
| URS-BB-666 / FRS-BB-783 | Scan desks focus Unit number | `Issuing.razor` | TEST-BB-744, TEST-BB-745 | U | |
| URS-BB-667 / FRS-BB-784 | Receipt and return ready for the next scan | `Issuing.razor` | TEST-BB-746, TEST-BB-747 | U | |
| URS-BB-668 / FRS-BB-785 | Bedside reaction answer binds; finished unit leaves the form | `Issuing.razor` | TEST-BB-748, TEST-BB-749, TEST-BB-750, TEST-BB-751 | U | |
| URS-BB-669 / FRS-BB-786 | Bedside warned of an open reaction investigation | `ReactionInvestigationService.cs`; `IssuingService.cs`; `IssuingDtos.cs`; `Issuing.razor` | TEST-BB-752, TEST-BB-753 | U, I | OCD-078 |
| URS-BB-670 / FRS-BB-787 | Issue desk warned of a reaction under investigation | `IssuingService.cs`; `IssuingDtos.cs`; `Issuing.razor` | TEST-BB-754, TEST-BB-755 | U, I | OCD-078 |
| URS-BB-671 / FRS-BB-788 | Focus after render | `Login.razor`; `Issuing.razor` | TEST-BB-756, TEST-BB-757 | U | |
| URS-BB-672 / FRS-BB-789 | Handoff names reactions with units out | `ShiftHandoff.cs`; `ShiftHandoffService.cs`; `ShiftHandoffItems.cs`; migration; bootstrap | TEST-BB-758, TEST-BB-759 | U | OCD-078 |
| URS-BB-673 / FRS-BB-790 | Reactions list and card name units out | `ReactionInvestigationService.cs`; `DashboardQueueCatalog.cs`; `Reactions.razor` | TEST-BB-760, TEST-BB-761, TEST-BB-762, TEST-BB-763 | U, I | OCD-078 |
| URS-BB-674 / FRS-BB-791 | Chart says a reaction is under investigation | `PatientEndpoints.cs`; `ReactionInvestigationService.cs`; `PatientChartHeader.razor`; `PatientDetail.razor` | TEST-BB-764, TEST-BB-765 | U, I | OCD-078 |
| URS-BB-675 / FRS-BB-792 | Local unit expiry; yes/no selects bind | `Issuing.razor`; `PatientChartProductsTab.razor`; `PatientChartProductHistoryTab.razor`; `Compatibility.razor`; `PatientChartTestHistoryTab.razor`; `StorageTempReport.razor`; `AdminHl7Translations.razor` | TEST-BB-766, TEST-BB-767, TEST-BB-749, TEST-BB-751 | U | |
| URS-BB-676 / FRS-BB-793 | Issue records the reaction under investigation | `Issue.cs`; migration; bootstrap; `IssuingService.cs`; `PatientProductHistoryService.cs`; `PatientChartProductHistoryTab.razor` | TEST-BB-768, TEST-BB-769 | U, I | OCD-078 |
| URS-BB-677 / FRS-BB-794 | Investigation lists units issued while open | `ReactionInvestigationService.cs`; `Reactions.razor` | TEST-BB-770, TEST-BB-771 | U, I | OCD-078 |
| URS-BB-678 / FRS-BB-795 | Report states units issued while open | `ReactionReport.razor` | TEST-BB-772 | U | |
| URS-BB-679 / FRS-BB-796 | Specimen scan field takes the focus | `TestWorklist.razor` | TEST-BB-773 | U | |
| URS-BB-680 / FRS-BB-797 | Reject offers a new specimen; demo pending tube | `TestWorklist.razor`; `DatabaseSeeder.DemoScenarios.cs` | TEST-BB-774, TEST-BB-775 | U, I | |
| URS-BB-681 / FRS-BB-798 | Rejection reason takes the focus | `SpecimenRejectReasonPicker.razor` | TEST-BB-776 | U | |
| URS-BB-682 / FRS-BB-799 | Sole in-date panel lot selected; none explained | `AntibodyIdentification.razor` | TEST-BB-777, TEST-BB-778, TEST-BB-779 | U | |
| URS-BB-683 / FRS-BB-800 | Rest 0 per panel phase, outlined until saved | `AntibodyIdentification.razor` | TEST-BB-780, TEST-BB-781, TEST-BB-782 | U | OCD-079 |
| URS-BB-684 / FRS-BB-801 | Demo workup in progress | `DatabaseSeeder.DemoScenarios.cs` | TEST-BB-783, TEST-BB-784 | I | |
| URS-BB-685 / FRS-BB-802 | Typed specificity shown as it will post | `AntibodyIdentification.razor`; `AntibodyIdentificationCatalogResolver.cs` | TEST-BB-785, TEST-BB-786 | U | |
| URS-BB-686 / FRS-BB-803 | Review waits for an interpretation; self-accept said before the click | `AntibodyIdentification.razor`; `ReferenceEndpoints.cs` | TEST-BB-787, TEST-BB-788, TEST-BB-789 | U | OCD-021 |
| URS-BB-687 / FRS-BB-804 | Complete says what it waits for | `AntibodyIdentification.razor` | TEST-BB-790, TEST-BB-791, TEST-BB-792 | U | OCD-021 |
| URS-BB-688 / FRS-BB-805 | Handoff counts antibody workups | `ShiftHandoff.cs`; `ShiftHandoffService.cs`; `ShiftHandoffItems.cs`; migration; bootstrap | TEST-BB-793, TEST-BB-794 | U, I | |
| URS-BB-689 / FRS-BB-806 | Home card for antibody workups | `DashboardQueueCatalog.cs`; `DashboardHomeLayout.cs`; `Home.razor`; `AntibodyIdentificationService.cs`; `AntibodyIdentificationDtos.cs` | TEST-BB-795, TEST-BB-796 | U, I | |
| URS-BB-690 / FRS-BB-807 | Modify Products takes the first scan | `FilterableComboBox.razor`; `UnitPickerComboBox.razor`; `Modifications.razor` | TEST-BB-797, TEST-BB-798, TEST-BB-799 | U | |
| URS-BB-691 / FRS-BB-808 | Crossmatch unit takes the first scan | `Compatibility.razor` | TEST-BB-800, TEST-BB-801 | U | |
| URS-BB-692 / FRS-BB-809 | Receive the drawn tube instead of drawing again | `BloodOrderPreparationRule.cs`; `BloodOrderWorklistService.cs`; `BloodOrders.razor` | TEST-BB-802, TEST-BB-803 | U, I | |
| URS-BB-693 / FRS-BB-810 | Chart header names the tube on its way | `CurrentSpecimenBanner.cs`; `PatientChartHeader.razor` | TEST-BB-804, TEST-BB-805 | U | |
| URS-BB-694 / FRS-BB-811 | Link specimen names the tube on its way | `CurrentSpecimenBanner.cs`; `PatientChartOrdersTab.razor`; `PatientDetail.razor` | TEST-BB-806, TEST-BB-807 | U | |
| URS-BB-695 / FRS-BB-812 | Electronic XM header warns only about the patient | `ElectronicCrossmatchBanner.cs`; `PatientChartHeader.razor` | TEST-BB-808, TEST-BB-809 | U | |
| URS-BB-696 / FRS-BB-813 | Duplicate EHR test order raised as an alert | `DuplicateTestOrderRule.cs`; `AlertRule.cs`; `OrderService.cs`; `Hl7InboundProcessor.cs`; alerts.md | TEST-BB-810, TEST-BB-811 | I, U | |
| URS-BB-697 / FRS-BB-814 | Matched UTC times shown in local time | `TestWorklist.razor`; `TestResultEntryPanel.razor`; `PatientChartTestsTab.razor`; `Issuing.razor`; `PatientChartProductsTab.razor`; `Reactions.razor`; `Alerts.razor`; `Deviations.razor` | TEST-BB-812 | U | |
| URS-BB-698 / FRS-BB-815 | Same-kind alerts grouped, acknowledged together | `AlertInboxView.cs`; `Alerts.razor` | TEST-BB-813, TEST-BB-814, TEST-BB-815 | U | |
| URS-BB-699 / FRS-BB-816 | Specimen label designs: model, rules, admin service, seed | `SpecimenLabelDesign.cs`; `SpecimenLabelDesignRules.cs`; `SpecimenLabelDesignAdminService.cs`; migration; bootstrap; `DatabaseSeeder.LabelDesigns.cs` | TEST-BB-816 to TEST-BB-823, TEST-BB-826 | U, I | OCD-080 |
| URS-BB-699 / FRS-BB-817 | Specimen label designer page and shared canvas | `AdminSpecimenLabels.razor`; `LabelCanvasEditor.razor`; `LabelLayoutDesigner.razor`; `LabelLayoutModel.cs` | TEST-BB-827 to TEST-BB-830 | U | OCD-080 |
| URS-BB-700 / FRS-BB-818 | Printing on a design; aliquot labels | `PrintService.cs`; `LabelLayoutComposer.cs`; `ZplLabelRenderer.cs`; `PdfLabelRenderer.cs`; `PrintEndpoints.cs`; `Printing.razor` | TEST-BB-824, TEST-BB-825, TEST-BB-831 | I, U | |
| URS-BB-701 / FRS-BB-819 | Test print from the label designer | `SpecimenLabelTestPrintService.cs`; `AdminEndpoints.cs`; `AdminSpecimenLabels.razor` | TEST-BB-832, TEST-BB-833, TEST-BB-834 | I, U | |
| URS-BB-702 / FRS-BB-820 | Overlap and right-edge warnings in the label designer | `SpecimenLabelDesignRules.cs`; `LabelCanvasEditor.razor` | TEST-BB-835, TEST-BB-836 | U | |
| URS-BB-703 / FRS-BB-821 | Outbound messages not sent, with why | `OutboundMessageWaitRule.cs`; `Hl7OutboundSender.cs`; `Hl7Endpoints.cs`; `Hl7.razor`; `DashboardQueueCatalog.cs`; `Home.razor` | TEST-BB-837 to TEST-BB-840 | I, U | |
| URS-BB-704 / FRS-BB-822 | Handoff counts outbound HL7 not sent | `ShiftHandoff.cs`; `ShiftHandoffService.cs`; `ShiftHandoffItems.cs`; migration; bootstrap | TEST-BB-841, TEST-BB-842 | U, I | |
| URS-BB-705 / FRS-BB-823 | Recorded outages for downtime recovery | `DowntimeEpisode.cs`; `DowntimeEpisodeRule.cs`; `DowntimeEpisodeService.cs`; `ComplianceEndpoints.cs`; `DowntimeReconciliation.razor`; `Issuing.razor` | TEST-BB-843 to TEST-BB-848 | U, I | OCD-081 |
| URS-BB-706 / FRS-BB-824 | Open outage on the home screen and handoff | `DashboardQueueCatalog.cs`; `DashboardHomeLayout.cs`; `Home.razor`; `ShiftHandoffService.cs`; `ShiftHandoffItems.cs` | TEST-BB-849, TEST-BB-850, TEST-BB-851 | U, I | |
| URS-BB-707 / FRS-BB-825 | Two identifiers required on tube labels | `SpecimenLabelDesignRules.cs`; `PrintService.cs`; `AdminSpecimenLabels.razor` | TEST-BB-822, TEST-BB-830, TEST-BB-852, TEST-BB-853 | U, I | OCD-080 |
| URS-BB-708 / FRS-BB-826 | Reason for a back-entry outside every outage | `DowntimeEpisodeRule.cs`; `IssuingService.cs`; `Issue.cs`; `Issuing.razor` | TEST-BB-843, TEST-BB-848, TEST-BB-854 | U, I | OCD-081 |
| URS-BB-709 / FRS-BB-827 | Override to continue during a reaction investigation | `ReactionUnderInvestigationRule.cs`; `IssuingService.cs`; `IssuingDtos.cs`; `Issuing.razor` | TEST-BB-753, TEST-BB-755, TEST-BB-855, TEST-BB-856 | U, I | OCD-078 |
| URS-BB-710 / FRS-BB-828 | Open-system and pooled thawed shelf lives | `ThawedExpirationRule.cs`; `AutoThawService.cs`; `AutoThawProductAdminService.cs`; `AdminAutoThawProducts.razor`; `PatientDetail.razor`; `UnitDetail.razor` | TEST-BB-857, TEST-BB-858 | U, I | OCD-068 |
| URS-BB-711 / FRS-BB-829 | Shipment packing details | `ShipOutRule.cs`; `InventoryService.cs`; `InventoryShipOut.razor`; `DatabaseSeeder.ShipOut.cs` | TEST-BB-859, TEST-BB-860, TEST-BB-861 | U, I | OCD-072 |
| URS-BB-712 / FRS-BB-830 | Outside antibody reports documented and confirmed here | `OutsideAntibodyReportRule.cs`; `ImmunohematologyService.cs`; `ImmunohematologyEndpoints.cs`; `PatientChartOverviewTab.razor` | TEST-BB-670, TEST-BB-862, TEST-BB-863, TEST-BB-864 | U, I | OCD-073 |
| URS-BB-713 / FRS-BB-831 | Outside antibody reports to confirm | `ImmunohematologyService.cs`; `ImmunohematologyEndpoints.cs`; `DashboardQueueCatalog.cs`; `AntibodyIdWorklist.razor`; `Home.razor` | TEST-BB-865, TEST-BB-866, TEST-BB-867 | U, I | OCD-073 |
| URS-BB-714 / FRS-BB-832 | RhIG suggested candidacy and calculated dose | `RhigDoseRule.cs`; `FacilityPolicyCatalog.cs`; `FacilityPolicyService.cs`; `RhigEvaluationService.cs`; `PatientChartRhigTab.razor` | TEST-BB-868, TEST-BB-869, TEST-BB-870 | U, I | OCD-069 |
| URS-BB-715 / FRS-BB-833 | Infant specimen valid for the admission | `NeonatalTestingRule.cs`; `FacilityPolicyCatalog.cs`; `SpecimenService.cs`; `EncounterService.cs`; `PatientChartSpecimensTab.razor` | TEST-BB-871, TEST-BB-872 | U, I | OCD-074 |
| URS-BB-716 / FRS-BB-834 | Infant ABO/Rh not repeated during the admission | `NeonatalTestingRule.cs`; `IssuingService.cs`; `PatientChartHeader.razor` | TEST-BB-873, TEST-BB-874, TEST-BB-875 | U, I | OCD-074 |
| URS-BB-717 / FRS-BB-835 | Infant group O red cells without a crossmatch (negative screen) | `NeonatalTestingRule.cs`; `IssueGate.cs`; `IssuingService.cs`; `Issue.cs` | TEST-BB-876, TEST-BB-877 | U, I | OCD-074, OCD-082 |
| URS-BB-718 / FRS-BB-836 | Weak D / partial D treated as Rh negative for RhIG | `Patient.cs`; `RhigDoseRule.cs`; `RhigEvaluationRule.cs`; `ImmunohematologyService.cs`; `PatientChartOverviewTab.razor`; `PatientChartHeader.razor` | TEST-BB-878 to TEST-BB-881 | U, I | OCD-069 |
| URS-BB-719 / FRS-BB-837 | How each issue was entered, on the product history | `IssueEntryNotes.cs`; `PatientProductHistoryService.cs`; `PatientChartProductHistoryTab.razor` | TEST-BB-882, TEST-BB-883, TEST-BB-884 | U, I | |
| URS-BB-720 / FRS-BB-838 | Facility settings to enter | `FacilityPolicyCatalog.cs`; `FacilityPolicyAdminDtos.cs`; `AdminFacilityPolicies.razor`; `DashboardQueueCatalog.cs`; `Home.razor` | TEST-BB-885, TEST-BB-886, TEST-BB-887 | U | |
| URS-BB-721 / FRS-BB-839 | Outside report confirmed by an antibody ID workup | `AntibodyIdentificationService.cs`; `OutsideAntibodyReportRule.cs` | TEST-BB-888 | I | OCD-073 |
| URS-BB-722 / FRS-BB-840 | Handoff: overdue dispositions, outside antibodies to confirm | `ShiftHandoff.cs`; `ShiftHandoffService.cs`; `ShiftHandoffItems.cs` | TEST-BB-889, TEST-BB-890 | U, I | |
| URS-BB-723 / FRS-BB-841 | Timeline: confirmation, infant specimen, issue entry | `PatientTimelineService.cs` | TEST-BB-891 | I | |
| URS-BB-724 / FRS-BB-842 | RhIG queue shows the suggestion | `RhigQueue.razor` | TEST-BB-892 | U | OCD-069 |
| URS-BB-725 / FRS-BB-843 | Shipped unit: packing and receiving contact on the unit page and the recall | `BloodUnitDtos.cs`, `UnitDetail.razor`, `LookbackService.cs`, `Lookback.razor` | TEST-BB-893, TEST-BB-894 | U, I | |
| URS-BB-726 / FRS-BB-844 | Shipment packing list sheet | `ShipmentPackingList.razor`, `InventoryShipOut.razor` | TEST-BB-895, TEST-BB-896, TEST-BB-897 | U | |
| URS-BB-727 / FRS-BB-845 | Thawed shelf lives to enter surfaced | `ThawedExpirationRule.cs`, `AutoThawProductDtos.cs`, `Home.razor`, `AdminFacilityPolicies.razor`, `AdminAutoThawProducts.razor` | TEST-BB-898..901 | U | |
| URS-BB-728 / FRS-BB-846 | Thaw prompt states the applicable shelf life, refuses before Yes | `PatientAllocationDtos.cs`, `PatientAllocationService.cs`, `AutoThawService.cs`, `AutoThawDialog.razor` | TEST-BB-902..905 | U, I | |
| URS-BB-729 / FRS-BB-847 | Recent returns and the return list | `SupplierReturnListRule.cs`, `InventoryRepository.cs`, `InventoryService.cs`, `InventoryEndpoints.cs`, `InventoryReturnToSupplier.razor`, `SupplierReturnList.razor`, `DatabaseSeeder.SupplierReturn.cs` | TEST-BB-906..910 | U, I | |
| URS-BB-730 / FRS-BB-848 | Recall by DIN does not stop at a component it cannot recall | `LookbackRecallRule.cs`, `LookbackService.cs`, `Lookback.razor` | TEST-BB-911, TEST-BB-912, TEST-BB-913 | U, I | |
| URS-BB-731 / FRS-BB-849 | Recalled units to pull | `InventoryService.cs`, `BloodUnitDtos.cs`, `InventoryEndpoints.cs`, `Inventory.razor`, `DashboardQueueCatalog.cs`, `DashboardHomeLayout.cs`, `Home.razor` | TEST-BB-914, TEST-BB-915, TEST-BB-916 | U, I | |
| URS-BB-732 / FRS-BB-850 | Handoff counts recalled units to pull | `ShiftHandoff.cs`, `ShiftHandoffService.cs`, `ShiftHandoffItems.cs`, migration, `DevelopmentSqliteBootstrap.cs` | TEST-BB-917, TEST-BB-918 | U, I | |
| URS-BB-733 / FRS-BB-851 | Pull a recalled unit by scan | `InventoryService.cs`, `InventoryEndpoints.cs`, `Inventory.razor`, `DatabaseSeeder.Recalled.cs` | TEST-BB-919, TEST-BB-920, TEST-BB-921 | U, I | |
| URS-BB-734 / FRS-BB-852 | Recalled while issued: not transfused, returned to quarantine | `IssuingService.cs`, `IssuingDtos.cs`, `Issuing.razor` | TEST-BB-922, TEST-BB-923 | U, I | |
| URS-BB-735 / FRS-BB-853 | Recalled in transit: flagged, not received | `IssuingService.cs`, `IssuingDtos.cs`, `Issuing.razor` | TEST-BB-924, TEST-BB-925 | U, I | |
| URS-BB-736 / FRS-BB-854 | Recalled on the ward returned through issuing; quarantined while out stays quarantined | `InventoryService.cs`, `IssuingService.cs`, `Inventory.razor` | TEST-BB-926, TEST-BB-927 | I | |
| URS-BB-737 / FRS-BB-855 | Damaged or missing while issued; issuing status steps follow the rules | `IssuingService.cs` | TEST-BB-928 | I | |
| URS-BB-738 / FRS-BB-856 | EHR transfusion for a unit no longer issued is held (superseded for recalled, quarantined, damaged and missing units by URS-BB-743) | `InterfaceTransfusionService.cs` | TEST-BB-937 | I | OCD-083 decided |
| URS-BB-739 / FRS-BB-857 | Lookup says why a unit is out of use | `UnitStatusNote.cs`, `UniversalLookupService.cs` | TEST-BB-930, TEST-BB-931 | U, I | |
| URS-BB-740 / FRS-BB-858 | Issue gate refusal says what to do | `IssueGate.cs` | TEST-BB-932, TEST-BB-933 | U, I | |
| URS-BB-741 / FRS-BB-859 | Recalled card note | `DashboardQueueCatalog.cs`, `Home.razor` | TEST-BB-934 | U | |
| URS-BB-742 / FRS-BB-860 | Chart shows an open lookback notification | `PatientChartHeader.razor` | TEST-BB-935, TEST-BB-936 | U | |
| URS-BB-743 / FRS-BB-861 | OCD-083 B: reported transfusion recorded and reviewed | `InterfaceTransfusionService.cs`, `TransfusionReportReviewService.cs`, `SupervisorQueueService.cs`, `SupervisorQueue.razor`, `InventoryService.cs`, `UnitDetail.razor`, migration | TEST-BB-929, TEST-BB-937..940 | U, I | OCD-083 decided |
| URS-BB-744 / FRS-BB-862 | Reported transfusion on history, timeline, supervisor card | `TransfusionReportNote.cs`, `PatientProductHistoryService.cs`, `PatientTimelineService.cs`, `DashboardQueueCatalog.cs` | TEST-BB-941..944 | U, I | |
| URS-BB-745 / FRS-BB-863 | Recall notifies the recipient of a reported transfusion | `LookbackService.cs` | TEST-BB-945 | I | |
| URS-BB-746 / FRS-BB-864 | A reported-transfused unit keeps its status | `ReportedTransfusionRule.cs`, `InventoryService.cs` | TEST-BB-946, TEST-BB-947 | U, I | |
| URS-BB-747 / FRS-BB-865 | Unit history notes a reported transfusion | `UnitActivityService.cs` | TEST-BB-948 | I | |
| URS-BB-748 / FRS-BB-866 | Antigram import, manual entry, download | `AntigramImport.cs`, `CsvFormat.cs`, `SpreadsheetRows.cs`, `AdminAntibodyPanelLots.razor`, `AntibodyPanelLotAdminService.cs` | TEST-BB-949..957 | U, I | |
| URS-BB-749 / FRS-BB-867 | Correct an antigram before any workup uses the lot | `AntibodyPanelLotAdminRule.cs`, `AntibodyPanelLotAdminService.cs`, `AntibodyPanelCell.cs`, `AntibodyIdentificationService.cs`, `AdminAntibodyPanelLots.razor` | TEST-BB-958..962 | U, I | |
| URS-BB-750 / FRS-BB-868 | Panel lots to replace | `AntibodyPanelLotSupplyRule.cs`, `AntibodyPanelLotAdminService.cs`, `DashboardQueueCatalog.cs`, `PanelLotSupplyNotice.razor`, `AdminAntibodyPanelLots.razor`, `AntibodyIdWorklist.razor`, `Home.razor` | TEST-BB-963..967 | U, I | |
| URS-BB-751 / FRS-BB-869 | Equipment register and checks | `Equipment.cs`, `EquipmentCheckRule.cs`, `EquipmentService.cs`, `EquipmentEndpoints.cs`, `EquipmentPage.razor`, `DatabaseSeeder.Equipment.cs` | TEST-BB-968..974 | U, I | |
| URS-BB-752 / FRS-BB-870 | Equipment card; out-of-service device refused for a modification | `DashboardQueueCatalog.cs`, `DashboardHomeLayout.cs`, `Home.razor`, `ModificationDeviceRule.cs`, `BloodProductModificationService.cs`, `Modifications.razor` | TEST-BB-975..977 | U, I | |
| URS-BB-753 / FRS-BB-871 | Equipment in the shift handoff | `ShiftHandoff.cs`, `ShiftHandoffService.cs`, `ShiftHandoffItems.cs` | TEST-BB-978..979 | U, I | |
| URS-BB-754 / FRS-BB-872 | Equipment check history and log | `EquipmentPage.razor`, `BloodBankApiClient.cs`, `EquipmentService.cs` | TEST-BB-980 | U | |
| URS-BB-755 / FRS-BB-873 | Edit equipment and checks | `EquipmentService.cs`, `EquipmentEndpoints.cs`, `EquipmentPage.razor` | TEST-BB-981..982 | U, I | |
| URS-BB-756 / FRS-BB-874 | Reagent register: unique code, rename, retire, restore | `ReagentRegisterRule.cs`, `ReagentQcService.cs`, `ReagentEndpoints.cs`, `Reagents.razor` | TEST-BB-983..985 | U, I | |
| URS-BB-757 / FRS-BB-875 | Correct a reagent lot | `ReagentLotRule.cs`, `ReagentQcService.cs`, `ReagentEndpoints.cs`, `Reagents.razor` | TEST-BB-986..988 | U, I | |
| URS-BB-758 / FRS-BB-876 | Retire and restore equipment and checks on the page | `EquipmentService.cs`, `EquipmentEndpoints.cs`, `EquipmentPage.razor` | TEST-BB-989..991 | U, I | |
| URS-BB-759 / FRS-BB-877 | Equipment checks coming up | `EquipmentService.cs`, `EquipmentEndpoints.cs`, `EquipmentPage.razor` | TEST-BB-992..994 | U, I | |
| URS-BB-760 / FRS-BB-878 | End-user testing pass 1: accession for a waiting order, panel result display, ABO/Rh save label | `TestWorklistDtos.cs`, `ResultValueText.cs`, `TestWorklist.razor`, `PatientChartOrdersTab.razor`, `SupervisorQueueService.cs`, `TestResultEntryPanel.razor` | TEST-BB-995 | U | |
| URS-BB-761 / FRS-BB-879 | End-user testing pass 2: type and screen for a blood order's tube; repeat an expired crossmatch | `BloodOrderPreparationRule.cs`, `BloodOrderWorklistService.cs`, `PatientDetail.razor`, `CrossmatchAttachmentService.cs`, `Compatibility.razor`, `Issuing.razor` | TEST-BB-996..997 | U, I | |
| URS-BB-762 / FRS-BB-880 | End-user testing pass 3: bedside vitals to the reaction workup | `TransfusionVitals.cs`, `IssuingService.cs`, `IssuingDtos.cs`, `TransfusionVitalsFields.razor`, `Issuing.razor`, `ReactionInvestigationService.cs`, `ReactionReport.razor`, `Reactions.razor` | TEST-BB-998..999 | U, I | |
| URS-BB-763 / FRS-BB-881 | End-user testing pass 4: instrument grades and merged readings | `RuleValue.cs`, `AstmInboundProcessor.cs` | TEST-BB-1000..1002 | U, I | |
| URS-BB-764 / FRS-BB-882 | End-user testing pass 5: RhIG lot register | `RhigLot.cs`, `RhigLotRule.cs`, `RhigLotService.cs`, `RhigEvaluationService.cs`, `ImmunohematologyEndpoints.cs`, `RhigQueue.razor`, `PatientChartRhigTab.razor` | TEST-BB-1003..1004 | U, I | |
| URS-BB-765 / FRS-BB-883 | End-user testing pass 5: HL7 translations with no endpoint | `Hl7InboundProcessor.cs` | TEST-BB-1005 | I | |
| URS-BB-766 / FRS-BB-884 | End-user testing pass 6: daily QC table | `Reagents.razor` | TEST-BB-1006 | U | |
| URS-BB-767 / FRS-BB-885 | End-user testing pass 6: scanned DIN at receipt | `InventoryService.cs`, `DeliveryReceive.razor` | TEST-BB-1007 | I | |
| URS-BB-768 / FRS-BB-886 | End-user testing pass 7: divided units by scan | `InventoryScanResolver.cs`, `InventoryCount.razor`, `InventoryMove.razor`, `CoolerCheck.razor` | TEST-BB-1008 | I | |
| URS-BB-769 / FRS-BB-887 | End-user testing pass 8: storage check at receipt, wrong storage in the count | `InventoryService.cs`, `InventoryCountDtos.cs`, `CountTable.razor`, `DatabaseSeeder.DemoScenarios.cs` | TEST-BB-1009 | I | |
| URS-BB-770 / FRS-BB-888 | End-user testing pass 8: crossmatch status in words | `ReadyToIssueFormCue.cs`, `PatientChartProductHistoryTab.razor` | TEST-BB-1010 | U | |
| URS-BB-771 / FRS-BB-889 | End-user testing pass 9: antigens and codes in words | `AntibodyIdentification.razor`, `Ui.cs`, `app.css` | TEST-BB-1011 | U | |
| URS-BB-772 / FRS-BB-890 | End-user testing pass 9: pattern probability | `AntibodyIdentificationAssistEvaluator.cs`, `OPEN_CLINICAL_DECISIONS.md` | TEST-BB-1012 | U | |
| URS-BB-773 / FRS-BB-891 | End-user testing pass 9: DAT reagent grades | `DatElutionWorkup.cs`, `DatElutionWorkupRule.cs`, `DatElutionWorkupService.cs`, `PatientChartDatElutionTab.razor`, migration | TEST-BB-1013..1014 | U, I | |
| URS-BB-774 / FRS-BB-892 | End-user testing pass 9: DAT tab with workups | `PatientChartDatElutionTab.razor` | TEST-BB-1015 | U | |
| URS-BB-775 / FRS-BB-893 | End-user testing pass 10: overdue coolers | `CoolerCheckService.cs`, `CoolerCheck.razor` | TEST-BB-1016 | I | |
| URS-BB-776 / FRS-BB-894 | End-user testing pass 10: instrument patient ID check | `AstmInboundProcessor.cs`, `InstrumentTranslationKeys.cs` | TEST-BB-1017 | I | |
| URS-BB-777 / FRS-BB-895 | End-user testing pass 10: simulator sends the preview | `InstrumentAdminDtos.cs`, `InstrumentEndpoints.cs`, `InstrumentSimulator.razor` | TEST-BB-1017 | I | |
| URS-BB-778 / FRS-BB-896 | End-user testing pass 11: verified results to the EHR | `ResultReleaseRule.cs`, `ResultService.cs`, `Hl7OutboundService.cs`, `FacilityPolicyCatalog.cs` | TEST-BB-1018 | U, I | |
| URS-BB-779 / FRS-BB-897 | End-user testing pass 11: C:T counts | `ReportSeedCatalog.cs`, `ReportSourceCatalog.cs`, `EfReportSourceReader.cs`, `ReportViewSql.cs` | TEST-BB-1019 | I | |
| URS-BB-780 / FRS-BB-898 | End-user testing pass 11: codes in words | `Billing.razor`, `AdminChargeRules.razor`, `TestWorklist.razor`, `TestResultEntryPanel.razor` | — | Inspection | |
| URS-BB-781 / FRS-BB-899 | End-user testing pass 12: antigen-negative on the downtime sheet | `BloodAttributeCompatLoader.cs`, `DowntimePatientSummaryService.cs` | TEST-BB-1021 | I | |
| URS-BB-782 / FRS-BB-900 | End-user testing pass 12: merge confirmation | `PatientChartHeader.razor` | TEST-BB-1020 | U | |
| URS-BB-783 / FRS-BB-901 | End-user testing pass 13: thaw result location | `ModificationDtos.cs`, `BloodProductModificationService.cs`, `Modifications.razor`, `InventoryLocationPolicyRule.cs`, `AdminInventoryLocations` | TEST-BB-1022 | I | |
| URS-BB-784 / FRS-BB-902 | End-user testing pass 14: products in the unit list | `UnitPickerComboBox.razor`, `CompatibleUnitSummary.cs`, `Compatibility.razor` | TEST-BB-1023 | U | |
| URS-BB-785 / FRS-BB-903 | End-user testing pass 15: special supplier orders | `SupplierOrder.cs`, `SupplierOrderService.cs`, `SupplierOrders.razor`, migration | TEST-BB-1024 | I | |
| URS-BB-786 / FRS-BB-904 | End-user testing pass 16: product attributes in the seed | `DatabaseSeeder.cs` | TEST-BB-1025 | I | |
| URS-BB-787 / FRS-BB-905 | End-user testing pass 17: crossmatch for an orderless reservation | `CrossmatchAttachmentService.cs`, `Compatibility.razor` | TEST-BB-1026 | I | |
| URS-BB-788 / FRS-BB-906 | End-user testing pass 18: units per product, Mixed blood orders | `PatientChartOrdersTab.razor`, `PatientDetail.razor`, `CrossmatchAttachmentService.cs` | TEST-BB-1026 | I, Inspection | |
| URS-BB-789 / FRS-BB-907 | End-user testing pass 19: culture, supplier, same-donation units | `ReactionInvestigation.cs`, `ReactionInvestigationService.cs`, `Reactions.razor`, migration | TEST-BB-1027 | I | |
| URS-BB-790 / FRS-BB-908 | End-user testing pass 20: lookback components | `LookbackService.cs`, `Lookback.razor` | TEST-BB-1028 | I | |
| URS-BB-791 / FRS-BB-909 | End-user testing pass 21: ward requests in the handoff | `ShiftHandoff.cs`, `ShiftHandoffService.cs`, `ShiftHandoffItems.cs`, migration | TEST-BB-1029 | U | |
| URS-BB-792 / FRS-BB-910 | End-user testing pass 22: RhIG give-by | `RhigEvaluationRule.cs`, `RhigEvaluationService.cs`, `RhigQueue.razor`, `FacilityPolicyCatalog.cs` | TEST-BB-1030 | U, I | |
| URS-BB-793 / FRS-BB-911 | End-user testing pass 23: units after an excursion | `Inventory.razor`, `StorageTemps.razor`, `Deviations.razor` | — | Inspection | |
| URS-BB-794 / FRS-BB-912 | End-user testing pass 24: deviation context names | `DeviationService.cs`, `ComplianceEndpoints.cs`, `Deviations.razor` | TEST-BB-1031 | I | |
| URS-BB-795 / FRS-BB-913 | End-user testing pass 24: excursion quarantine warning | `StorageTemperatureService.cs`, `StorageTemps.razor` | TEST-BB-1032 | I | |
| URS-BB-796 / FRS-BB-914 | End-user testing pass 25: release after an excursion | `Inventory.razor` | — | Inspection | |
| URS-BB-797 / FRS-BB-915 | End-user testing pass 26: reagent results to review after a repeat QC | `ReagentLotUseRule.cs`, `ReagentQcService.cs`, `ShiftHandoffService.cs`, `Reagents.razor`, `ResultValueText.cs` | TEST-BB-1033, TEST-BB-1034, TEST-BB-1035 | U, I | |
| URS-BB-798 / FRS-BB-916 | End-user testing pass 27: EHR cancel | `OrderService.cs`, `Hl7InboundProcessor.cs`, `Hl7Mappers.cs`, `InterfaceDataItemCatalog.cs` | TEST-BB-1036 | I | |
| URS-BB-799 / FRS-BB-917 | End-user testing pass 27: release while out of range | `QuarantineReleaseRule.cs`, `InventoryService.cs` | TEST-BB-1037, TEST-BB-1038 | U, I | |
| URS-BB-800 / FRS-BB-918 | End-user testing pass 27: reservation order link, time labels | `CompatibilityEndpoints.cs`, `StorageTemps.razor`, `StorageTempReport.razor` | — | Inspection | |
| URS-BB-801 / FRS-BB-919 | End-user testing pass 28: release of a reserved unit | `InventoryService.cs`, `InventoryStatusTransition.cs` | TEST-BB-1039 | I | |
| URS-BB-802 / FRS-BB-920 | End-user testing pass 29: phased screen display | `PanelResultValue.cs` | TEST-BB-1040 | U | |
| URS-BB-803 / FRS-BB-921 | End-user testing pass 29: simulator record layout | `AstmBuilder.cs` | TEST-BB-1041 | U | |
| URS-BB-804 / FRS-BB-922 | End-user testing pass 30: instrument run and flags on the worklist | `AstmInboundProcessor.cs`, `ResultSourceDetail.cs`, `TestWorklistService.cs`, `TestWorklist.razor` | TEST-BB-1042, TEST-BB-1043 | U, I | |
| URS-BB-805 / FRS-BB-923 | End-user testing pass 31: supervisor queue | `SupervisorQueueService.cs`, `OverrideReviewService.cs` | TEST-BB-1044 | I | |
| URS-BB-806 / FRS-BB-924 | End-user testing pass 32: print job list | `PrintService.cs`, `PrintEndpoints.cs`, `Printing.razor` | TEST-BB-1045 | I | |
| URS-BB-807 / FRS-BB-925 | End-user testing pass 33: downtime patient summary | `DowntimePatientSummaryService.cs`, `DowntimePatients.razor` | TEST-BB-1046 | I | |
| URS-BB-808 / FRS-BB-926 | End-user testing pass 34: demo crossmatch orders | `DatabaseSeeder.cs` | TEST-BB-1047 | I | |
| URS-BB-809 / FRS-BB-927 | End-user testing pass 35: facility days for checks and QC | `EquipmentService.cs`, `ReagentQcService.cs`, `ReagentQcRules.cs`, `Reagents.razor` | TEST-BB-1048, TEST-BB-1049 | U, I | |
| URS-BB-810 / FRS-BB-928 | End-user testing pass 36: expiry dates on the facility calendar | `IFacilityTimeZone.cs`, `RhigLotRule.cs`, `RhigEvaluationService.cs`, `AntibodyIdentificationService.cs`, `AntibodyPanelLotAdminService.cs` | TEST-BB-1050, TEST-BB-1051 | U, I | |
| URS-BB-811 / FRS-BB-929 | End-user testing pass 37: reagent lots in the lookup | `UniversalLookupService.cs`, `LookupDtos.cs`, `LookupRecordType.cs`, `GlobalLookupBar.razor` | TEST-BB-1052 | I | |
| URS-BB-812 / FRS-BB-930 | End-user testing pass 38: post-transfusion tube identifiers | `ReactionWorkupDtos.cs`, `ReactionWorkupService.cs`, `Reactions.razor` | TEST-BB-1053 | I | |
| URS-BB-813 / FRS-BB-931 | End-user testing pass 38: reaction workup and the expiry sweep | `ExpiredSpecimenOrderDisposition.cs`, `ExpiredSpecimenOrderService.cs` | TEST-BB-1054 | I | |
| URS-BB-814 / FRS-BB-932 | End-user testing pass 39: next test after a save | `TestWorklistDtos.cs`, `TestWorklist.razor`, `ResultSourceEntryCopy.cs` | TEST-BB-1055 | U | |
| URS-BB-815 / FRS-BB-933 | End-user testing pass 40: test comment save | `TestLineCommentEditor.razor` | TEST-BB-1056 | C | |
| URS-BB-816 / FRS-BB-934 | End-user testing pass 40: excursions back in range | `StorageTemperatureService.cs`, `DashboardQueueCatalog.cs`, `Home.razor`, `StorageTemps.razor` | TEST-BB-1057 | I | |
| URS-BB-817 / FRS-BB-935 | End-user testing pass 41: in transit and ward receipt | `ReadyToIssueFormCue.cs`, `Issuing.razor`, `PatientChartProductHistoryTab.razor` | TEST-BB-1058 | U | |
| URS-BB-818 / FRS-BB-936 | End-user testing pass 42: EHR identity change | `PatientIdentityChangeRule.cs`, `AlertRule.cs`, `Hl7InboundProcessor.cs`, `alerts.md` | TEST-BB-1059 | I | |
| URS-BB-819 / FRS-BB-937 | End-user testing pass 43: chart identity edits | `PatientService.cs`, `PatientIdentityChangeRule.cs`, `PatientChartHeader.razor` | TEST-BB-1060 | I | |
| URS-BB-820 / FRS-BB-938 | End-user testing pass 44: order defaults | `PatientDetail.razor`, `PatientChartOrdersTab.razor` | — | Inspection | |
| URS-BB-821 / FRS-BB-939 | End-user testing pass 45: supplier follow-up | `SupplierOrder.cs`, `SupplierOrderRule.cs`, `SupplierOrderService.cs`, `MinimumStockService.cs`, `SupplierOrderEndpoints.cs`, `SupplierOrders.razor` | TEST-BB-1061 | I | |
| URS-BB-822 / FRS-BB-940 | End-user testing pass 46: in transit after transfusion | `IssuingService.cs` | TEST-BB-1062 | I | |
| URS-BB-823 / FRS-BB-941 | End-user testing pass 47: possible duplicate on the chart | `PatientService.cs`, `PatientEndpoints.cs`, `PatientDetail.razor` | TEST-BB-1063 | I | |
| URS-BB-824 / FRS-BB-942 | End-user testing pass 48: audit trail | `Audit.razor`, `AuditEndpoints.cs` | — | Inspection | |
| URS-BB-825 / FRS-BB-943 | End-user testing pass 49: report date ranges | `StorageTempReport.razor`, `Utilization.razor` | — | Inspection | |
| URS-BB-826 / FRS-BB-944 | End-user testing pass 50: report date filters | `VisualReportCompiler.cs`, `ReportService.cs`, `ReportRun.razor` | TEST-BB-1064 | U | |
| URS-BB-827 / FRS-BB-945 | End-user testing pass 51: report months and the seeded discard | `EfReportSourceReader.cs`, `DatabaseSeeder.DemoScenarios.cs` | TEST-BB-1065, TEST-BB-345 | I | |
| URS-BB-828 / FRS-BB-946 | End-user testing pass 52: RhIG give-by with no window | `RhigEvaluationService.cs`, `RhigEvaluationRule.cs`, `RhigQueue.razor` | TEST-BB-1066, TEST-BB-1030 | U, I | |
| URS-BB-829 / FRS-BB-947 | End-user testing pass 53: instrument session log | `Instruments.razor`, `AstmListenerService.cs` | TEST-BB-1067 | U | |
| URS-BB-830 / FRS-BB-948 | End-user testing pass 54: discard expired second verifier | `InventoryDiscardExpired.razor`, `ReferenceEndpoints.cs` | TEST-BB-1068 | U | |
| URS-BB-831 / FRS-BB-949 | End-user testing pass 55: Expired on shelf card | `DashboardQueueCatalog.cs`, `Home.razor` | TEST-BB-1069 | U | |
| URS-BB-832 / FRS-BB-950 | End-user testing pass 56: a stale ward request | `ReadyToIssueAttentionRule.cs`, `Issuing.razor` | TEST-BB-1070 | U | |
| URS-BB-833 / FRS-BB-951 | End-user testing pass 57: forms take local time | `LocalEntry.cs`, chart specimen, order, RhIG tabs, `Reagents.razor`, delivery pages | TEST-BB-1071 | U | |
| URS-BB-834 / FRS-BB-952 | End-user testing pass 59: reaction workup steps | `ReactionWorkupCompletenessRule.cs`, `Reactions.razor` | TEST-BB-1072 | U | |
| URS-BB-835 / FRS-BB-953 | End-user testing pass 60: ADT naming another patient's visit | `EncounterService.cs`, `Hl7InboundProcessor.cs` | TEST-BB-1073 | I | |
| URS-BB-836 / FRS-BB-954 | End-user testing pass 61: ORM naming another patient's order | `Hl7InboundProcessor.cs` | TEST-BB-1074 | I | |
| URS-BB-837 / FRS-BB-955 | End-user testing pass 62: HL7 times and merged MRN on BPAM | `Hl7Mappers.cs`, `Hl7InboundProcessor.cs` | TEST-BB-1075 | U, I | |
| URS-BB-838 / FRS-BB-956 | End-user testing pass 63: simulator clock | `EchoResultSimulator.cs` | TEST-BB-1041 | U | |
| URS-BB-839 / FRS-BB-957 | End-user testing pass 64: reagent QC alert title | `ReagentQcRules.cs`, `AlertScanner.cs` | TEST-BB-1076 | U | |
| URS-BB-840 / FRS-BB-958 | End-user testing pass 65: transfusion stop time | `Issuing.razor` | — | Inspection | |
| URS-BB-841 / FRS-BB-959 | End-user testing pass 66: lookback notification age | `LookbackNotifyRule.cs`, `LookbackService.cs`, `Lookback.razor`, `FacilityPolicyCatalog.cs` | TEST-BB-1077, TEST-BB-885 | U | |
| URS-BB-842 / FRS-BB-960 | End-user testing pass 67: traceback without DINs | `Lookback.razor` | TEST-BB-1078 | U | |
| URS-BB-843 / FRS-BB-961 | End-user testing pass 68: display text in local time | `ClinicalTimeText.cs`, lookup, timelines, supervisor queue | TEST-BB-1079 | U | |
| URS-BB-844 / FRS-BB-962 | End-user testing pass 69: the facility day | the services named in FRS-BB-962 | TEST-BB-1080 | I | |
| URS-BB-845 / FRS-BB-963 | End-user testing pass 70: reagent QC on the handoff | `ShiftHandoffService.cs`, `ShiftHandoffItems.cs`, `ShiftHandoff.cs`, migration | TEST-BB-1081 | U | |
| URS-BB-846 / FRS-BB-964 | End-user testing pass 71: second ABO/Rh and supervisor queue on the handoff | `ShiftHandoffService.cs`, `ShiftHandoffItems.cs`, migration | TEST-BB-1082 | U | |
| URS-BB-847 / FRS-BB-965 | End-user testing pass 72: the last cooler check | `CoolerCheckService.cs`, `CoolerCheck.razor`, `Issuing.razor` | TEST-BB-1083 | I | |
| URS-BB-848 / FRS-BB-966 | End-user testing pass 73: deviation root cause and FDA reportability | `Deviation.cs`, `DeviationService.cs`, `DeviationFdaReportRule.cs`, `Deviations.razor`, migration | TEST-BB-1084 | I | |
| URS-BB-849 / FRS-BB-967 | End-user testing pass 74: equipment for tests | `Equipment.cs`, `EquipmentService.cs`, `EquipmentTestNotice.cs`, `TestWorklist.razor`, `EquipmentPage.razor`, migration | TEST-BB-1085 | U | |
| URS-BB-850 / FRS-BB-968 | End-user testing pass 75: equipment recorded with results | `Equipment.cs`, `EquipmentService.cs`, `ResultService.cs`, `TestWorklistService.cs`, `TestWorklist.razor`, migration | TEST-BB-1086 | I | |
| URS-BB-851 / FRS-BB-969 | End-user testing pass 76: equipment lookback | `EquipmentService.cs`, `EquipmentEndpoints.cs`, `EquipmentPage.razor` | TEST-BB-1086 | I | |
| URS-BB-852 / FRS-BB-970 | End-user testing pass 77: no UTC "today" | admin services and pages, ISBT parsers | TEST-BB-1087 | U | |
| URS-BB-853 / FRS-BB-971 | End-user testing pass 78: view months | `ReportViewSql.cs` | TEST-BB-1088 | I | |
| URS-BB-854 / FRS-BB-972 | End-user testing pass 79: transfused-unit charge date and dedupe | `BillingService.cs`, `IssuingEndpoints.cs`, `InterfaceTransfusionService.cs` | TEST-BB-1089 | I | |
| URS-BB-855 / FRS-BB-973 | End-user testing pass 80: antibody card facility | `AntibodyCard.razor`, `ReferenceEndpoints.cs`, appsettings | TEST-BB-1090 | U | |
| URS-BB-856 / FRS-BB-974 | OCD-088 decided: interface time convention | `InterfaceEndpoint.cs`, `Hl7FieldMap.cs`, `Hl7Mappers.cs`, `Hl7InboundProcessor.cs`, `Hl7OutboundService.cs`, builders, `AdminHl7Endpoints.razor`, migration | TEST-BB-1091 | U | |
| URS-BB-857 / FRS-BB-975 | OCD-089 decided: lookback notify within 84 days | `FacilityPolicyCatalog.cs`, `FacilityPolicyService.cs`, `DatabaseSeeder.cs` | TEST-BB-1092 | I | |
| URS-BB-858 / FRS-BB-976 | OCD-090 decided: deviation close needs reportability | `DeviationFdaReportRule.cs`, `DeviationService.cs`, `Deviations.razor` | TEST-BB-1093 | I | |
| URS-BB-859 / FRS-BB-977 | End-user testing pass 81: modification device checks | `EquipmentTestNotice.cs`, `Modifications.razor` | TEST-BB-1094 | U | |
| URS-BB-860 / FRS-BB-978 | End-user testing pass 82: shipment packing temperature against the container range | `ShipOutRule.cs`, `InventoryService.cs`, `InventoryShipOut.razor` | TEST-BB-1095 | U, I | |
| URS-BB-861 / FRS-BB-979 | End-user testing pass 83: completing a delivery that differs from its packing list | `DeliveryCompletionRule.cs`, `DeliveryService.cs`, `InventoryEndpoints.cs`, `Delivery.razor`, `DeliveryReceive.razor`, migration | TEST-BB-1096 | U, I | |
| URS-BB-862 / FRS-BB-980 | End-user testing pass 84: instrument QC samples | `InstrumentQcSample.cs`, `AstmInboundProcessor.cs`, `InstrumentInterfaceAdminService.cs`, `AdminInstruments.razor`, `Instruments.razor`, migration | TEST-BB-1097 | U, I | |
| URS-BB-863 / FRS-BB-981 | End-user testing pass 85: time tested for results entered later | `ResultTestedTimeRule.cs`, `ResultService.cs`, `TestWorklistService.cs`, `TestResultEntryPanel.razor` | TEST-BB-1098 | U, I | |
| URS-BB-864 / FRS-BB-982 | End-user testing pass 86: reaction imputability and hemovigilance report | `ReactionInvestigation.cs`, `ReactionHemovigilanceRule.cs`, `ReactionInvestigationService.cs`, `Reactions.razor`, `ReactionReport.razor`, migration | TEST-BB-1099 | I | |
| URS-BB-865 / FRS-BB-983 | OCD-091 decided: back-entry on a since-expired specimen | `ExpiredSpecimenBackEntryRule.cs`, `ResultService.cs`, `CompatibilityService.cs`, `IssuingService.cs`, `TestWorklistService.cs`, `TestResultEntryPanel.razor`, migration | TEST-BB-1100 | U, I | |
| URS-BB-866 / FRS-BB-984 | End-user testing pass 87: temperature readings due | `TemperatureReadingDueRule.cs`, `FacilityPolicyCatalog.cs`, `StorageTemperatureService.cs`, `StorageTemps.razor`, `DashboardQueueCatalog.cs`, `Home.razor` | TEST-BB-1101 | U, I | |
| URS-BB-867 / FRS-BB-985 | End-user testing pass 88: quarantine hold time and expiry on the supervisor queue | `QuarantineHoldText.cs`, `InventoryService.cs`, `BloodUnitDtos.cs`, `SupervisorQueueService.cs` | TEST-BB-1102 | I | |
| URS-BB-868 / FRS-BB-986 | End-user testing pass 89: wrong storage on inventory search | `InventoryLocationPolicyRule.cs`, `ReferenceDtos.cs`, `Inventory.razor` | TEST-BB-1103 | U | |
| URS-BB-869 / FRS-BB-987 | End-user testing pass 90: missing and damaged units since when | `QuarantineHoldText.cs`, `InventoryService.cs`, `BloodUnitDtos.cs`, `SupervisorQueueService.cs` | TEST-BB-1104 | I | |
| URS-BB-870 / FRS-BB-988 | End-user testing pass 91: antigen-negative in the compatible-unit note | `CompatibleUnitSummary.cs`, `CrossmatchUnitOffer.cs` | TEST-BB-1105 | U | |
| URS-BB-871 / FRS-BB-989 | End-user testing pass 92: antigen-negative inventory search | `InventorySearchCriteria.cs`, `InventoryRepository.cs`, `InventoryEndpoints.cs`, `BloodBankApiClient.cs`, `Inventory.razor` | TEST-BB-1106 | I | |
| URS-BB-872 / FRS-BB-990 | End-user testing pass 93: reagent QC controls | `Reagent.cs`, `ReagentQcControls.cs`, `ReagentQcWorklistRule`, `ReagentQcService.cs`, `Reagents.razor`, migration | TEST-BB-1107 | I | |
| URS-BB-873 / FRS-BB-991 | End-user testing pass 94: excursion quarantine alerts kept current | `AlertService.cs`, `AlertScanner.cs`, `ExcursionQuarantineAlert.cs` | TEST-BB-1108 | U | |
| URS-BB-874 / FRS-BB-992 | End-user testing pass 95: expired-units alert kept current | `ExpiredUnitsAlert.cs`, `AlertScanner.cs` | TEST-BB-1109 | U | |
| URS-BB-875 / FRS-BB-993 | End-user testing pass 96: HL7 message log search | `Hl7MessageSearch.cs`, `Hl7Endpoints.cs`, `BloodBankApiClient.cs`, `Hl7.razor` | TEST-BB-1110 | I | |
| URS-BB-876 / FRS-BB-994 | End-user testing pass 97: instrument message search | `InstrumentMessageSearch.cs`, `InstrumentEndpoints.cs`, `BloodBankApiClient.cs`, `Instruments.razor` | TEST-BB-1111 | I | |
| URS-BB-877 / FRS-BB-995 | End-user testing pass 98: deviation owner and due date | `Deviation.cs`, `DeviationDueRule.cs`, `DeviationService.cs`, `DashboardQueueCatalog.cs`, `Deviations.razor`, `Home.razor`, migration | TEST-BB-1112 | U, I | |
| URS-BB-878 / FRS-BB-996 | End-user testing pass 99: patient search by name as written and date of birth | `PatientDtos.cs`, `Patients.razor` | TEST-BB-1113 | U | |
| URS-BB-879 / FRS-BB-997 | End-user testing pass 100: top-bar lookup by name and date of birth | `PatientSearchMatch.cs`, `UniversalLookupService.cs`, `PatientDtos.cs` | TEST-BB-1114 | I | |
| URS-BB-880 / FRS-BB-998 | End-user testing pass 101: issue charges for units returned unused | `BillingDtos.cs`, `BillingService.cs`, `Billing.razor` | TEST-BB-1115 | I | |
| URS-BB-881 / FRS-BB-999 | End-user testing pass 102: component labels only for units in use | `ComponentLabelRule.cs`, `PrintService.cs` | TEST-BB-1116 | I | |
| URS-BB-882 / FRS-BB-1000 | End-user testing pass 103: storage temperature on the shift handoff | `ShiftHandoff.cs`, `ShiftHandoffService.cs`, `ShiftHandoffItems.cs`, migration | TEST-BB-1117 | U | |
| URS-BB-883 / FRS-BB-1001 | End-user testing pass 104: prior reactions on the downtime patient summary | `DowntimePatientSummaryService.cs`, `DowntimePatients.razor` | TEST-BB-1118 | I | |
| URS-BB-884 / FRS-BB-1002 | End-user testing pass 105: minimum stock by Rh(D) | `MinimumStockLevel.cs`, `MinimumStockRule.cs`, `MinimumStockService.cs`, `MinimumStock.razor`, migration | TEST-BB-1119, TEST-BB-1120 | U, I | |
| URS-BB-885 / FRS-BB-1003 | End-user testing pass 106: STAT turnaround target on the test worklist | `RushTurnaroundRule.cs`, `TestWorklistService.cs`, `TestWorklist.razor`, `FacilityPolicyCatalog.cs` | TEST-BB-1121, TEST-BB-1122 | U, I | |
| URS-BB-886 / FRS-BB-1004 | End-user testing pass 107: patient death from the EHR | `PatientDeathRule.cs`, `Hl7Mappers.cs`, `Hl7InboundProcessor.cs`, `PatientChartHeader.razor` | TEST-BB-1123, TEST-BB-1124 | U, I | |
| URS-BB-887 / FRS-BB-1005 | End-user testing pass 108: deceased patient in list, pickers and issue form | `PatientDtos.cs`, `Patients.razor`, `Issuing.razor` | TEST-BB-1125 | U | |
| URS-BB-888 / FRS-BB-1006 | End-user testing pass 109: instrument QC samples on Reagent QC | `InstrumentQcSampleSummary.cs`, `InstrumentEndpoints.cs`, `Reagents.razor`, `Instruments.razor` | TEST-BB-1126 | U | |
| URS-BB-889 / FRS-BB-1007 | End-user testing pass 110: maternal antibody antigen-negative requirement offered on the infant chart | `PatientService.cs`, `PatientDtos.cs`, `PatientChartHeader.razor`, `DatabaseSeeder.MotherInfant.cs` | TEST-BB-1127 | I | |
| URS-BB-890 / FRS-BB-1008 | End-user testing pass 111: confirmation and reserved-unit check after a header requirement | `PatientDetail.razor` | Live retest (UI) | M | |
| URS-BB-891 / FRS-BB-1009 | End-user testing pass 112: how long reaction investigations have been open | `Reactions.razor`, `DashboardQueueCatalog.cs`, `Home.razor` | TEST-BB-1128 | U | |
| URS-BB-892 / FRS-BB-1010 | End-user testing pass 113: patient needs on special order lines; Unknown group not orderable | `SupplierOrderService.cs`, `SupplierOrders.razor` | TEST-BB-1129 | I | |
| URS-BB-893 / FRS-BB-1011 | End-user testing pass 114: no unit received with an unknown type | `InventoryService.cs`, `DeliveryReceive.razor` | TEST-BB-1130 | I | |
| URS-BB-894 / FRS-BB-1012 | End-user testing pass 115: consent confirmation at the bedside | `TransfusionConsentRule.cs`, `IssuingService.cs`, `Issuing.razor`, `FacilityPolicyCatalog.cs`, migration | TEST-BB-1131, TEST-BB-1132 | I, U | |
| URS-BB-895 / FRS-BB-1013 | End-user testing pass 116: lookback notifications on the home page and handoff | `DashboardQueueCatalog.cs`, `DashboardHomeLayout.cs`, `Home.razor`, `ShiftHandoffService.cs`, `ShiftHandoffItems.cs`, migration | TEST-BB-1133 | U | |
| URS-BB-896 / FRS-BB-1014 | End-user testing pass 117: physician statement of urgency for emergency release | `UrgencyStatementRule.cs`, `IssuingService.cs`, `IssuingEndpoints.cs`, `Issuing.razor`, `Home.razor`, migration | TEST-BB-1134, TEST-BB-1135 | U, I | |
| URS-BB-897 / FRS-BB-1015 | End-user testing pass 118: requested volume on product orders | `OrderLine.cs`, `RequestedVolumeRule.cs`, `OrderService.cs`, `BloodOrderWorklistService.cs`, `PatientChartOrdersTab.razor`, migration | TEST-BB-1136, TEST-BB-1137 | U, I | |
| URS-BB-898 / FRS-BB-1016 | End-user testing pass 119: blood product orders from the EHR | `ProductOrderQuantityRule.cs`, `Hl7Mappers.cs`, `Hl7InboundProcessor.cs`, `InterfaceValueSets.cs`, `InterfaceDataItemCatalog.cs` | TEST-BB-1138, TEST-BB-1139 | U, I | |
| URS-BB-899 / FRS-BB-1017 | End-user testing pass 120: physician statement on the emergency releases report | `UrgencyStatementRule.cs`, `EfReportSourceReader.cs`, `ReportViewSql.cs`, `ReportSourceCatalog.cs`, `ReportSeedCatalog.cs`, `DatabaseSeeder.Reports.cs`, migration | TEST-BB-1140 | I | |
| URS-BB-900 / FRS-BB-1018 | End-user testing pass 121: RhIG report | `ReportSourceCatalog.cs`, `ReportViewCatalog.cs`, `EfReportSourceReader.cs`, `ReportViewSql.cs`, `ReportSeedCatalog.cs`, migration | TEST-BB-1141 | I | |
| URS-BB-901 / FRS-BB-1019 | End-user testing pass 122: neonatal type and screen records the newborn's type | `ResultService.cs`, `DatabaseSeeder.DemoScenarios.cs` | TEST-BB-1142 | I | |
| URS-BB-902 / FRS-BB-1020 | End-user testing pass 123: the neonatal type takes the ABO/Rh checks | `PatientTypingTestRule.cs`, `TestWorklistService.cs`, `TestWorklistDtos.cs`, `ResultService.cs` | TEST-BB-1143, TEST-BB-1144 | I, U | |
| URS-BB-903 / FRS-BB-1021 | End-user testing pass 124: records that did not follow a merge | `PatientMergeService.cs` | TEST-BB-1145 | I | |
| URS-BB-904 / FRS-BB-1022 | End-user testing pass 125: no merge into two active massive transfusion protocols | `PatientMergeService.cs` | TEST-BB-1146 | I | |
| URS-BB-905 / FRS-BB-1023 | End-user testing pass 126: a unit out of the bank is not shown in its last location | `StorageLocationLabel.cs`, `UnitDetail.razor`, `Inventory.razor` | TEST-BB-1147 | U | |
| URS-BB-906 / FRS-BB-1024 | End-user testing pass 127: one excursion quarantine alert per location | `StorageTemperatureService.cs`, `ExcursionQuarantineAlert.cs`, `AlertScanner.cs` | TEST-BB-1148 | U | |
| URS-BB-907 / FRS-BB-1025 | End-user testing pass 128: on-screen times in local time | Domain rules listed in FRS-BB-1025 | TEST-BB-1149 | U | |
| URS-BB-908 / FRS-BB-1026 | End-user testing pass 129: outbound messages go only to an interface of their kind | `OutboundMessageRoute.cs`, `Hl7OutboundSender.cs` | TEST-BB-1150, TEST-BB-1151 | U, I | |
| URS-BB-909 / FRS-BB-1027 | End-user testing pass 130: a disabled interface stops sending | `Hl7OutboundSender.cs` | TEST-BB-1152 | I | |
| URS-BB-910 / FRS-BB-1028 | End-user testing pass 131: out-of-service equipment not recorded as used | `EquipmentTestNotice.cs`, `EquipmentService.cs` | TEST-BB-1153 | U | |
| URS-BB-911 / FRS-BB-1029 | End-user testing pass 132: retype board expiry, waiting time and order | `RetypeQueueOrder.cs`, `ProductRetypeService.cs`, `Inventory.razor` | TEST-BB-1154 | U | |
| URS-BB-912 / FRS-BB-1030 | End-user testing pass 133: reagent QC worklist says what is being reviewed | `ReagentQcRules.cs`, `ReagentQcService.cs` | TEST-BB-1155 | U | |
| URS-BB-913 / FRS-BB-1031 | End-user testing pass 134: where an overdue issued unit went | `IssuedUnitWhereabouts.cs`, `FinalDispositionBoardService.cs`, `Issuing.razor` | TEST-BB-1156 | U | |
| URS-BB-914 / FRS-BB-1032 | End-user testing pass 135: received tubes never put away | `SpecimenStorageRule.cs`, `SpecimenStorageService.cs`, `SpecimenEndpoints.cs`, `StoreTubes.razor` | TEST-BB-1157 | I | |
| URS-BB-915 / FRS-BB-1033 | End-user testing pass 136: how long a unit has been on operational hold | `BloodUnitDtos.cs`, `InventoryService.cs`, `Inventory.razor` | TEST-BB-1158 | I | |
| URS-BB-916 / FRS-BB-1034 | End-user testing pass 137: operational holds on the supervisor queue | `SupervisorQueueRule.cs`, `SupervisorQueueService.cs`, `DashboardQueueCatalog.cs`, `SupervisorQueue.razor` | TEST-BB-1159 | I, U | |
| URS-BB-917 / FRS-BB-1035 | End-user testing pass 138: the recent pregnancy's date | `RecentPregnancyRule.cs`, `PatientService.cs`, `PatientChartOverviewTab.razor`, `PatientDetail.razor` | TEST-BB-1160 | U, I | |
| URS-BB-918 / FRS-BB-1036 | End-user testing pass 139: the reagent QC record for a period | `ReportSourceCatalog.cs`, `ReportSeedCatalog.cs`, `ReportViewCatalog.cs`, `ReportViewSql.cs`, `EfReportSourceReader.cs`, `20270206000000_ReagentQcReport.cs` | TEST-BB-1161 | I | |
| URS-BB-919 / FRS-BB-1037 | End-user testing pass 140: the equipment check record across equipment | `ReportSourceCatalog.cs`, `ReportSeedCatalog.cs`, `ReportViewCatalog.cs`, `ReportViewSql.cs`, `EfReportSourceReader.cs`, `20270207000000_EquipmentCheckReport.cs` | TEST-BB-1162 | I | |
| URS-BB-920 / FRS-BB-1038 | End-user testing pass 141: why an instrument message failed, on its row | `InstrumentFailureRows.cs`, `Instruments.razor` | TEST-BB-1163 | U | |
| URS-BB-921 / FRS-BB-1039 | End-user testing pass 142: deliveries entered but never completed | `OpenDeliveryStatus.cs`, `Inventory.razor` | TEST-BB-1164 | U | |
| URS-BB-922 / FRS-BB-1040 | End-user testing pass 143: units to retype on the home page and handoff | `DashboardQueueCatalog.cs`, `DashboardHomeLayout.cs`, `ShiftHandoffService.cs`, `ShiftHandoffItems.cs`, `ShiftHandoff.cs`, `Home.razor` | TEST-BB-1165 | U | |
| URS-BB-923 / FRS-BB-1041 | End-user testing pass 144: open deliveries on the home page and handoff | `DashboardQueueCatalog.cs`, `DashboardHomeLayout.cs`, `ShiftHandoffService.cs`, `ShiftHandoffItems.cs`, `ShiftHandoff.cs`, `Home.razor` | TEST-BB-1166 | U | |
| URS-BB-924 / FRS-BB-1042 | End-user testing pass 145: tubes to store on the home page and handoff | `DashboardQueueCatalog.cs`, `DashboardHomeLayout.cs`, `ShiftHandoffService.cs`, `ShiftHandoffItems.cs`, `ShiftHandoff.cs`, `Home.razor` | TEST-BB-1167 | U | |
| URS-BB-925 / FRS-BB-1043 | End-user testing pass 146: a newborn's delivery not recorded on the mother's chart | `MaternalDeliveryRule.cs`, `PatientChartHeader.razor`, `PatientDetail.razor` | TEST-BB-1168 | U | |
| URS-BB-926 / FRS-BB-1044 | End-user testing pass 147: LIS codes listed as unmapped | `InterfaceValueTranslator.cs`, `Hl7InboundProcessor.cs`, `InterfaceUnmappedValueService.cs` | TEST-BB-1169 | I | |
| URS-BB-927 / FRS-BB-1045 | End-user testing pass 148: instrument interpretations listed as unmapped | `InstrumentInterpretationValue.cs`, `AstmInboundProcessor.cs`, `InterfaceUnmappedValueService.cs` | TEST-BB-1170 | U, I | |
| URS-BB-928 / FRS-BB-1046 | End-user testing pass 149: reserved units awaiting retype on Ready to issue | `IssueGate.cs`, `IssuingDtos.cs`, `IssuingService.cs`, `IssueRun.cs`, `Issuing.razor` | TEST-BB-1171 | U | |
| URS-BB-929 / FRS-BB-1047 | End-user testing pass 150: reserved units on the retype board | `ProductRetypeService.cs`, `ProductRetypeDtos.cs`, `Inventory.razor` | TEST-BB-1172 | I | |
| URS-BB-930 / FRS-BB-1048 | End-user testing pass 151: the worklist's retype tab matches the board | `TestWorklist.razor` | TEST-BB-1173 | U | |
| URS-BB-931 / FRS-BB-1049 | End-user testing pass 152: reserved units named on the Units to retype card | `DashboardQueueCatalog.cs` | TEST-BB-1174 | U | |
| URS-BB-932 / FRS-BB-1050 | End-user testing pass 153: supplier orders left in draft | `DashboardQueueCatalog.cs`, `DashboardHomeLayout.cs`, `Home.razor` | TEST-BB-1175 | U | |
| URS-BB-933 / FRS-BB-1051 | End-user testing pass 154: reserving for a patient with no type | `UntypedPatientAllocationRule.cs`, `CompatibilityService.cs` | TEST-BB-1176 | U | |
| URS-BB-934 / FRS-BB-1052 | End-user testing pass 155: the unit list for an untyped patient | `PatientAllocationService.cs`, `ProductSelectionOrder.cs`, `CompatibleUnitSummary.cs` | TEST-BB-1177 | I, U | |
| URS-BB-935 / FRS-BB-1053 | End-user testing pass 156: units reserved for someone else offered as compatible | `PatientAllocationService.cs` | TEST-BB-1178 | I | |
| URS-BB-936 / FRS-BB-1054 | End-user testing pass 157: who a unit is reserved for, on the stock list | `BloodUnitDtos.cs`, `InventoryService.cs`, `InventoryEndpoints.cs`, `Inventory.razor` | TEST-BB-1179 | U | |
| URS-BB-937 / FRS-BB-1055 | End-user testing pass 158: units awaiting retype on the downtime sheet | `DowntimePatientSummaryService.cs`, `DowntimePatients.razor` | TEST-BB-1180 | I | |
| URS-BB-938 / FRS-BB-1056 | End-user testing pass 159: reserved units to retype on the handoff | `ShiftHandoff.cs`, `ShiftHandoffService.cs`, `ShiftHandoffItems.cs` | TEST-BB-1181 | U | |
| URS-BB-939 / FRS-BB-1057 | End-user testing pass 160: units out or reserved on one investigation | `ReactionInvestigationService.cs` | TEST-BB-1182 | I | |
| URS-BB-940 / FRS-BB-1058 | End-user testing pass 161: an ISBT expiration read a century off | `ExpirationPlausibilityRule.cs`, `ScanSessionService.cs`, `IsbtParsingService.cs` | TEST-BB-1183 | U | |
| URS-BB-941 / FRS-BB-1059 | OCD-092 decided: ISBT 128 century digit | `ExpirationParser.cs`, `DatabaseSeeder.cs`, `DatabaseSeeder.DemoScenarios.cs`, `ExpirationPlausibilityRule.cs` | TEST-BB-1184 | U | |
| URS-BB-942 / FRS-BB-1060 | End-user testing pass 162: reaction workup progress on the board | `ReactionWorkupProgress.cs`, `Reactions.razor` | TEST-BB-1185 | U | |
| URS-BB-943 / FRS-BB-1061 | End-user testing pass 163: reaction ABO check with no type on file | `ReactionInvestigationService.cs` | TEST-BB-1186 | I | |
| URS-BB-944 / FRS-BB-1062 | End-user testing pass 164: what an open RhIG evaluation needs | `RhigEvaluationService.cs`, `RhigQueue.razor` | TEST-BB-1187 | I | |
| URS-BB-945 / FRS-BB-1063 | End-user testing pass 165: how long a cooler is overdue | `CoolerCheckService.cs`, `CoolerCheck.razor` | TEST-BB-1188 | I | |
| URS-BB-946 / FRS-BB-1064 | End-user testing pass 166: QC sample patient column | `InstrumentMessagePatientText.cs`, `Instruments.razor` | TEST-BB-1189 | U | |
| URS-BB-947 / FRS-BB-1065 | End-user testing pass 167: how long a blood order has waited | `BloodOrderWaitText.cs`, `BloodOrders.razor` | TEST-BB-1190 | U | |
| URS-BB-948 / FRS-BB-1066 | End-user testing pass 168: how long a pending test has waited | `BloodOrderWaitText.cs`, `TestWorklist.razor` | TEST-BB-1191 | U | |
| URS-BB-949 / FRS-BB-1067 | End-user testing pass 169: Minimum stock while loading | `MinimumStock.razor` | TEST-BB-1192 | U | |
| URS-BB-950 / FRS-BB-1068 | End-user testing pass 170: issue desk lists before they are read | `WorklistEmptyText.cs`, `Issuing.razor` | TEST-BB-1193 | U | |
| URS-BB-951 / FRS-BB-1069 | End-user testing pass 171: Reactions and Deviations before they are read | `Reactions.razor`, `Deviations.razor` | TEST-BB-1194 | U | |
| URS-BB-952 / FRS-BB-1070 | End-user testing pass 172: Inventory boards before they are read | `Inventory.razor` | TEST-BB-1195 | U | |
| URS-BB-953 / FRS-BB-1071 | End-user testing pass 173: QC, equipment, storage and supplier lists before they are read | `Reagents.razor`, `EquipmentPage.razor`, `StorageTemps.razor`, `SupplierOrders.razor` | TEST-BB-1196 | U | |
| URS-BB-954 / FRS-BB-1072 | End-user testing pass 174: electronic crossmatch offered while off | `CrossmatchMethodOption.cs`, `Compatibility.razor` | TEST-BB-1197 | U | |
| URS-BB-955 / FRS-BB-1073 | End-user testing pass 175: bench policy reads are readable | `ReferenceEndpoints.cs` | TEST-BB-1198 | U | |
| URS-BB-956 / FRS-BB-1074 | End-user testing pass 176: why a charge's DFT has not gone | `BillingEndpoints.cs`, `BillingDftWaitingNote.cs`, `Billing.razor` | TEST-BB-1199 | I | |
| URS-BB-957 / FRS-BB-1075 | End-user testing pass 177: reagent QC on the supervisor queue | `SupervisorQueueRule.cs`, `SupervisorQueueService.cs`, `SupervisorQueue.razor` | TEST-BB-1200 | I | |
| URS-BB-958 / FRS-BB-1076 | End-user testing pass 178: QC results to review on the home cards | `DashboardQueueCatalog.cs` | TEST-BB-1201 | U | |
| URS-BB-959 / FRS-BB-1077 | End-user testing pass 179: QC results to review on the handoff | `ShiftHandoffItems.cs`, `ShiftHandoffService.cs` | TEST-BB-1202 | U | |
| URS-BB-960 / FRS-BB-1078 | End-user testing pass 180: what results to review after failed QC are | `ReagentQcService.cs`, `DashboardQueueCatalog.cs`, `ShiftHandoffItems.cs`, `ShiftHandoffService.cs` | TEST-BB-1203 | U | |
| URS-BB-961 / FRS-BB-1079 | End-user testing pass 181: blood type under QC review on the chart | `ReagentQcService.cs`, `ReagentEndpoints.cs`, `QcReviewText.cs`, `PatientChartHeader.razor` | TEST-BB-1204 | U, I | |
| URS-BB-962 / FRS-BB-1080 | End-user testing pass 182: units issued since a result under QC review | `ReagentQcService.cs`, `Reagents.razor` | TEST-BB-1205 | I | |
| URS-BB-963 / FRS-BB-1081 | End-user testing pass 183: downtime snapshot retrospective count | `DowntimeReconciliationService.cs` | TEST-BB-1206 | I | |
| URS-BB-964 / FRS-BB-1082 | End-user testing pass 184: outside antibody reports before they are read | `AntibodyIdWorklist.razor` | TEST-BB-1207 | U | |
| URS-BB-965 / FRS-BB-1083 | End-user testing pass 185: when an unstored tube was received | `SpecimenStorageService.cs`, `StoreTubes.razor` | TEST-BB-1208 | I | |
| URS-BB-966 / FRS-BB-1084 | End-user testing pass 186: report aggregate headings | `VisualReportCompiler.cs` | TEST-BB-1209 | U | |
| URS-BB-967 / FRS-BB-1085 | End-user testing pass 187: reaction under investigation on the patient list | `PatientService.cs`, `PatientDtos.cs`, `Patients.razor` | TEST-BB-1210 | I | |
| URS-BB-968 / FRS-BB-1086 | End-user testing pass 188: reaction under investigation in the lookup | `UniversalLookupService.cs`, `LookupDtos.cs`, `GlobalLookupBar.razor` | TEST-BB-1211 | I | |
| URS-BB-969 / FRS-BB-1087 | End-user testing pass 189: local times in alerts and notes | `AlertScanner.cs`, `StorageTemperatureService.cs`, `TransfusionCompletionRule.cs`, `PatientDeathRule.cs`, `DatabaseBackupService.cs` and others | TEST-BB-1212 | U | |
| URS-BB-970 / FRS-BB-1088 | End-user testing pass 190: quarantine reason in words | `UnitDetail.razor` | TEST-BB-1213 | U | |
| URS-BB-971 / FRS-BB-1089 | End-user testing pass 191: words, not codes, in status columns | `Reactions.razor`, `PatientChartTestsTab.razor`, `PatientChartProductHistoryTab.razor`, `UnitDetail.razor`, `Hl7.razor`, `Instruments.razor` and others | TEST-BB-1214 | U | |
| URS-BB-972 / FRS-BB-1090 | End-user testing pass 193: link a specimen to the reservation's order | `PatientAllocationService.cs`, `PatientAllocationDtos.cs`, `PatientChartProductsTab.razor` | TEST-BB-1215 | I | |
| URS-BB-973 / FRS-BB-1091 | End-user testing pass 194: Ready to issue's crossmatch link | `Issuing.razor` | TEST-BB-1216 | U | |
| URS-BB-974 / FRS-BB-1092 | End-user testing pass 195: how long an MTP has been open | `ElapsedText.cs`, `Issuing.razor` | TEST-BB-1217 | U | |
| URS-BB-975 / FRS-BB-1093 | End-user testing pass 196: MTP idle time in days | `ElapsedWords.cs`, `MtpIdleRule.cs`, `ElapsedText.cs` | TEST-BB-1218 | U | |
| URS-BB-976 / FRS-BB-1094 | End-user testing pass 197: reaction DATs on the DAT / Elution tab | `ReactionDatText.cs`, `PatientChartDatElutionTab.razor` | TEST-BB-1219 | U | |
| URS-BB-977 / FRS-BB-1095 | End-user testing pass 198: antibody card with a type under QC review | `AntibodyCard.razor` | TEST-BB-1220 | U | |
| URS-BB-978 / FRS-BB-1096 | End-user testing pass 199: downtime sheet and a type under QC review | `DowntimePatientSummaryService.cs`, `DowntimePatients.razor` | TEST-BB-1221 | I | |
| URS-BB-979 / FRS-BB-1097 | End-user testing pass 200: results under QC review in Test history | `PatientChartTestHistoryTab.razor` | TEST-BB-1222 | U | |
| URS-BB-980 / FRS-BB-1098 | End-user testing pass 201: audit record types in words | `Audit.razor` | TEST-BB-1223 | U | |
| URS-BB-981 / FRS-BB-1099 | End-user testing pass 202: remaining UTC times in staff text | `StorageTemperatureService.cs`, `InventoryService.cs`, `Reactions.razor`, `AdminBackups.razor` | TEST-BB-1224 | U | |
| URS-BB-982 / FRS-BB-1100 | End-user testing pass 203: message segments on separate lines | `MessageRawText.cs`, `Hl7.razor`, `Instruments.razor`, `InstrumentSimulator.razor` | TEST-BB-1225 | U | |
| URS-BB-983 / FRS-BB-1101 | End-user testing pass 204: unmapped order codes that are LIS codes | `InterfaceUnmappedValueService.cs`, `AdminDtos.cs`, `AdminHl7Translations.razor` | TEST-BB-1226 | I | |
| URS-BB-984 / FRS-BB-1102 | End-user testing pass 205: unmapped values card note | `DashboardQueueCatalog.cs`, `Home.razor` | TEST-BB-1227 | U | |
| URS-BB-985 / FRS-BB-1103 | End-user testing pass 206: EXM checklist folded while off | `PatientChartOverviewTab.razor` | TEST-BB-1228 | U | |
| URS-BB-986 / FRS-BB-1104 | End-user testing pass 207: infant with no mother linked | `PatientChartHeader.razor` | TEST-BB-1229 | U | |
| URS-BB-987 / FRS-BB-1105 | End-user testing pass 208: maternal antibodies on the downtime sheet | `DowntimePatientSummaryService.cs`, `DowntimePatients.razor` | TEST-BB-1230 | I | |
| URS-BB-988 / FRS-BB-1106 | End-user testing pass 209: maternal antibodies on the patient list | `PatientDtos.cs`, `PatientService.cs`, `Patients.razor` | TEST-BB-1231 | I | |
| URS-BB-989 / FRS-BB-1107 | End-user testing pass 210: maternal antibodies in the top-bar lookup | `LookupDtos.cs`, `UniversalLookupService.cs`, `GlobalLookupBar.razor` | TEST-BB-1232 | I | |
| URS-BB-990 / FRS-BB-1108 | End-user testing pass 211: maternal antibodies on Blood orders to prepare | `BloodOrderWorklistService.cs`, `BloodOrders.razor` | TEST-BB-1233 | I | |
| URS-BB-991 / FRS-BB-1109 | End-user testing pass 212: expired units in the wrong storage | `InventoryLocationPolicyRule.cs`, `Inventory.razor` | TEST-BB-1234 | D | |
| URS-BB-992 / FRS-BB-1110 | End-user testing pass 213: Review not offered on one's own QC | `ReagentQcService.cs`, `Reagents.razor` | TEST-BB-1235 | I | |
| URS-BB-993 / FRS-BB-1111 | End-user testing pass 214: maternal antibodies on Ready to issue | `IssuingDtos.cs`, `IssuingService.cs`, `Issuing.razor` | TEST-BB-1236 | I | |
| URS-BB-994 / FRS-BB-1112 | End-user testing pass 215: next step on an instrument failure | `InstrumentFailureNextStep.cs`, `Instruments.razor` | TEST-BB-1237 | U | |
| URS-BB-995 / FRS-BB-1113 | End-user testing pass 216: donation components still in stock on the DIN lookback | `LookbackRecallRule.cs`, `Lookback.razor` | TEST-BB-1238 | D | |
| URS-BB-996 / FRS-BB-1114 | End-user testing pass 217: lookback flag on the retype lists | `ProductRetypeDtos.cs`, `ProductRetypeService.cs`, `Inventory.razor`, `TestWorklist.razor` | TEST-BB-1239 | I | |
| URS-BB-997 / FRS-BB-1115 | End-user testing pass 218: lookback banner on the unit page | `UnitLookbackNotifications.cs`, `UnitDetail.razor`, `Lookback.razor` | TEST-BB-1240 | U | |
| URS-BB-998 / FRS-BB-1116 | End-user testing pass 219: no Send with no interface | `Hl7.razor` | TEST-BB-1241 | U | |
| URS-BB-999 / FRS-BB-1117 | End-user testing pass 220: how long an antibody workup has been open | `AntibodyIdWorklist.razor` | TEST-BB-1242 | U | |
| URS-BB-1000 / FRS-BB-1118 | End-user testing pass 221: how late a supplier order is | `SupplierOrderArrivalText.cs`, `SupplierOrders.razor` | TEST-BB-1243 | U | |
| URS-BB-1001 / FRS-BB-1119 | End-user testing pass 222: event age on the chart's RhIG tab | `RhigEventAgeText.cs`, `PatientChartRhigTab.razor` | TEST-BB-1244 | U | |
| URS-BB-1002 / FRS-BB-1120 | End-user testing pass 223: reading age and storage never read | `StorageReadingText.cs`, `StorageTemps.razor` | TEST-BB-1245 | U | |
| URS-BB-1003 / FRS-BB-1121 | End-user testing pass 224: own QC on the supervisor queue | `SupervisorQueueService.cs` | TEST-BB-1246 | I | |
| URS-BB-1004 / FRS-BB-1122 | End-user testing pass 225: expired specimen wording on Compatibility | `SpecimenChoiceText.cs`, `Compatibility.razor` | TEST-BB-1247 | U | |
| URS-BB-1005 / FRS-BB-1123 | End-user testing pass 226: breadcrumbs for pages opened by id | `AppBreadcrumbTrail.cs` | TEST-BB-1248 | U | |
| URS-BB-1006 / FRS-BB-1124 | End-user testing pass 227 (OCD-093): results entered in date survive specimen expiry | `ExpiredSpecimenOrderService.cs`, `ExpiredSpecimenVerificationRule.cs`, `VerificationDeadlineRule.cs`, `ResultService.cs`, `TestWorklistService.cs` | TEST-BB-1249, TEST-BB-1250, TEST-BB-1251 | D, I | |
| URS-BB-1007 / FRS-BB-1125 | End-user testing pass 228: paper results per outage | `DowntimeEpisodeService.cs`, `DowntimeReconciliation.razor` | TEST-BB-1252 | I | |
| URS-BB-1008 / FRS-BB-1126 | End-user testing pass 229: expired-units alert opens Discard expired | `ExpiredUnitsAlert.cs`, `AlertScanner.cs`, `AlertService.cs` | TEST-BB-1253 | A | |
| URS-BB-1009 / FRS-BB-1127 | End-user testing pass 230: how long a unit in transit is overdue | `OverdueText.cs`, `Issuing.razor` | TEST-BB-1254 | U | |
| URS-BB-1010 / FRS-BB-1128 | End-user testing pass 231: open orders on Minimum stock match Blood orders to prepare | `MinimumStockService.cs` | TEST-BB-1255 | I | |
| URS-BB-1011 / FRS-BB-1129 | End-user testing pass 232: reservation ended on the chart | `ReservationEndedText.cs`, `PatientChartProductsTab.razor` | TEST-BB-1256 | U | |
| URS-BB-1012 / FRS-BB-1130 | End-user testing pass 233: discrepant ABO/Rh on the timeline | `PatientTimelineService.cs` | TEST-BB-1257 | I | |
| URS-BB-1013 / FRS-BB-1131 | End-user testing pass 234: discrepant ABO/Rh on order and specimen history | `OrderTimelineService.cs`, `SpecimenTimelineService.cs` | TEST-BB-1258 | I | |
| URS-BB-1014 / FRS-BB-1132 | End-user testing pass 235: when issued and how late, at ward receipt | `WardReceiptTimingText.cs`, `Issuing.razor` | TEST-BB-1259 | U | |
| URS-BB-1015 / FRS-BB-1133 | End-user testing pass 236: issue and ward receipt times before starting | `WardReceiptTimingText.cs`, `Issuing.razor` | TEST-BB-1260 | U | |
| URS-BB-1016 / FRS-BB-1134 | End-user testing pass 237: no pregnancy section on an infant's chart | `PatientChartOverviewTab.razor`, `PatientDetail.razor` | TEST-BB-1261 | U | |
| URS-BB-1017 / FRS-BB-1135 | End-user testing pass 238: RhIG on an infant's chart | `PatientChartRhigTab.razor`, `PatientDetail.razor` | TEST-BB-1262 | U | |
| URS-BB-1018 / FRS-BB-1136 | End-user testing pass 239: instrument list columns | `AdminInstruments.razor` | TEST-BB-1263 | U | |
| URS-BB-1019 / FRS-BB-1137 | End-user testing pass 240: Interface Setup with no interface | `AdminHl7Endpoints.razor` | TEST-BB-1264 | U | |
| URS-BB-1020 / FRS-BB-1138 | End-user testing pass 241: unmapped values now translated | `InterfaceUnmappedValueService.cs`, `AdminDtos.cs`, `AdminHl7Translations.razor`, `DashboardQueueCatalog.cs` | TEST-BB-1265 | I, A | |
| URS-BB-1021 / FRS-BB-1139 | End-user testing pass 242: unit tests not on a patient order | `UnitOnlyTestRule.cs`, `PatientChartOrdersTab.razor` | TEST-BB-1266 | D | |
| URS-BB-1022 / FRS-BB-1140 | End-user testing pass 243: report code names in words | `ReportLayout.cs`, `ReportSourceCatalog.cs`, `VisualReportCompiler.cs` | TEST-BB-1267 | A | |
| URS-BB-1023 / FRS-BB-1141 | End-user testing pass 244: unit status wording in reports | `ReportLayout.cs`, `ReportSourceCatalog.cs`, `VisualReportCompiler.cs` | TEST-BB-1268 | A | |
| URS-BB-1024 / FRS-BB-1142 | End-user testing pass 245: overrides report names unit and patient | `EfReportSourceReader.cs`, `ReportViewSql.cs`, `20270212000000_OverridesReportContext.cs`, `ReportSourceCatalog.cs` | TEST-BB-1269 | I | |
| URS-BB-1025 / FRS-BB-1143 | End-user testing pass 246: lookback report names unit and opened date | `EfReportSourceReader.cs`, `ReportViewSql.cs`, `20270213000000_LookbackReportUnit.cs`, `ReportSourceCatalog.cs`, `ReportSeedCatalog.cs` | TEST-BB-1270 | I | |
| URS-BB-1026 / FRS-BB-1144 | End-user testing pass 247: deviations report names related record and follow-up | `EfReportSourceReader.cs`, `ReportViewSql.cs`, `20270214000000_DeviationsReportRecord.cs`, `ReportSourceCatalog.cs`, `ReportSeedCatalog.cs` | TEST-BB-1271 | I | |
| URS-BB-1027 / FRS-BB-1145 | End-user testing pass 248: patient list marks possible duplicates | `PossibleDuplicateFlags.cs`, `Patients.razor` | TEST-BB-1272 | A | |
| URS-BB-1028 / FRS-BB-1146 | End-user testing pass 249: not-stored tube can be picked to discard | `StoreTubes.razor` | TEST-BB-1273 | U | |
| URS-BB-1029 / FRS-BB-1147 | End-user testing pass 250: MTP issue names the physician who called the protocol | `IssueAuthorizerText.cs`, `IssuingService.cs`, `PatientProductHistoryService.cs` | TEST-BB-1274, TEST-BB-1275 | D, I | |
| URS-BB-1030 / FRS-BB-1148 | End-user testing pass 251: overrides report says who authorized | `EfReportSourceReader.cs`, `ReportViewSql.cs`, `20270215000000_OverridesReportAuthorizer.cs`, `ReportSourceCatalog.cs`, `ReportSeedCatalog.cs` | TEST-BB-1276 | I | |
| URS-BB-1031 / FRS-BB-1149 | End-user testing pass 252: equipment card names equipment out of service | `DashboardQueueCatalog.cs`, `Home.razor` | TEST-BB-1277 | A | |
| URS-BB-1032 / FRS-BB-1150 | End-user testing pass 253: blood order names units reserved off the order | `BloodOrderWorklistService.cs`, `BloodOrders.razor` | TEST-BB-1278 | I | |
| URS-BB-1033 / FRS-BB-1151 | End-user testing pass 254: instrument rule trace as a table | `InstrumentRuleTraceView.cs`, `Instruments.razor` | TEST-BB-1279 | A | |
| URS-BB-1034 / FRS-BB-1152 | End-user testing pass 255: worklist says a specimen expired | `WorklistSpecimenExpiryText.cs`, `TestWorklist.razor` | TEST-BB-1280 | A | |
| URS-BB-1034 / FRS-BB-1152 | End-user testing pass 256: reaction workup row on an expired tube | `WorklistSpecimenExpiryText.cs`, `TestWorklist.razor` | TEST-BB-1281 | A | |
| URS-BB-1035 / FRS-BB-1153 | End-user testing pass 256: screen result read as readings on the reaction pages | `Reactions.razor`, `ReactionReport.razor`, `PatientDetail.razor` | TEST-BB-1282 | A | |
| URS-BB-1035 / FRS-BB-1153 | End-user testing pass 257: batch verify and equipment results read as readings | `TestWorklist.razor`, `EquipmentPage.razor` | TEST-BB-1283 | U | |
| URS-BB-1036 / FRS-BB-1154 | End-user testing pass 258: return window in words on the issued board | `ReadyToIssueFormCue.cs`, `Issuing.razor` | TEST-BB-1284 | A | |
| URS-BB-1037 / FRS-BB-1155 | End-user testing pass 259: quarantine board says how long held | `Inventory.razor` | TEST-BB-1285 | I | |
| URS-BB-1038 / FRS-BB-1156 | End-user testing pass 260: discrepancy board says how long missing | `Inventory.razor` | TEST-BB-1286 | I | |
| URS-BB-1039 / FRS-BB-1157 | End-user testing pass 261: expected inbound says how long overdue | `Inventory.razor` | TEST-BB-1287 | U | |
| URS-BB-1040 / FRS-BB-1158 | End-user testing pass 262: utilization by product | `UtilizationService.cs`, `Utilization.razor` | TEST-BB-1288 | I | |
| URS-BB-1041 / FRS-BB-1159 | End-user testing pass 263: lookup finds a deviation by its reference | `UniversalLookupService.cs`, `LookupDtos.cs`, `LookupRecordType.cs`, `GlobalLookupBar.razor` | TEST-BB-1289 | I | |
| URS-BB-1042 / FRS-BB-1160 | End-user testing pass 264: lookup finds an instrument sample ID | `UniversalLookupService.cs`, `LookupDtos.cs`, `LookupRecordType.cs`, `GlobalLookupBar.razor` | TEST-BB-1290 | I | |
| URS-BB-1043 / FRS-BB-1161 | End-user testing pass 265: lookup finds a packing list and an inbound shipment | `UniversalLookupService.cs`, `LookupDtos.cs`, `LookupRecordType.cs`, `GlobalLookupBar.razor` | TEST-BB-1291 | I | |
| URS-BB-1044 / FRS-BB-1162 | End-user testing pass 266: lookup finds an HL7 control ID | `UniversalLookupService.cs`, `LookupDtos.cs`, `LookupRecordType.cs`, `GlobalLookupBar.razor` | TEST-BB-1292 | I | |
| URS-BB-1045 / FRS-BB-1163 | End-user testing pass 267: lookup finds equipment and storage codes | `UniversalLookupService.cs`, `LookupDtos.cs`, `LookupRecordType.cs`, `GlobalLookupBar.razor`, `EquipmentPage.razor` | TEST-BB-1293 | I | |
| URS-BB-1046 / FRS-BB-1164 | End-user testing pass 268: reservation ended note with an expired crossmatch | `ReservationEndedText.cs`, `PatientChartProductsTab.razor` | TEST-BB-1294 | U | |
| URS-BB-1047 / FRS-BB-1165 | End-user testing pass 269: timeline results as readings, statuses in words | `PatientTimelineService.cs`, `OrderTimelineService.cs`, `SpecimenTimelineService.cs` | TEST-BB-1295 | I | |
| URS-BB-1048 / FRS-BB-1166 | End-user testing pass 270: timeline issue and type sources in words | `PatientTimelineService.cs`, `OrderTimelineService.cs` | TEST-BB-1296 | I | |
| URS-BB-1049 / FRS-BB-1167 | End-user testing pass 271: lookback location only for stored components | `LookbackRecallRule.cs`, `Lookback.razor` | TEST-BB-1297 | D | |
| URS-BB-1050 / FRS-BB-1168 | End-user testing pass 272: recipient traceback in words | `Lookback.razor` | TEST-BB-1298 | U | |
| URS-BB-1051 / FRS-BB-1169 | End-user testing pass 273: statuses in words across pages | `LinkedDeviations.razor`, `Reagents.razor`, `PatientChartOrdersTab.razor`, `SupplierOrders.razor`, `Instruments.razor` | TEST-BB-1299 | U | |
| URS-BB-1052 / FRS-BB-1170 | End-user testing pass 274: antigen results in words | `UnitDetail.razor`, `PatientChartOverviewTab.razor`, `AntibodyIdentification.razor` | TEST-BB-1300 | U | |
| URS-BB-1053 / FRS-BB-1171 | End-user testing pass 275: supplier order list says how long overdue | `SupplierOrderArrivalText.cs`, `SupplierOrders.razor` | TEST-BB-1301 | U | |
| URS-BB-1054 / FRS-BB-1172 | End-user testing pass 276: unmapped value opens its message | `UnmappedMessageLink.cs`, `AdminHl7Translations.razor`, `Hl7.razor` | TEST-BB-1302 | U | |
| URS-BB-1055 / FRS-BB-1173 | End-user testing pass 277: issued and transfused report shows issue status | `ReportSeedCatalog.cs` | TEST-BB-1303 | I | |
| URS-BB-1056 / FRS-BB-1174 | End-user testing pass 278: turnaround from the later of receipt and order | `EfReportSourceReader.cs`, `ReportViewSql.cs`, `20270216000000_TurnaroundFromLaterStart.cs` | TEST-BB-1304 | I | |
| URS-BB-1057 / FRS-BB-1175 | End-user testing pass 279: missed needed-by with nothing ready | `BloodOrderTurnaroundRule.cs`, `EfReportSourceReader.cs`, `ReportViewSql.cs`, `20270217000000_ReadyByNeededByMissed.cs` | TEST-BB-1305 | D, I | |
| URS-BB-1058 / FRS-BB-1176 | End-user testing pass 280: block reason in view | `TestWorklist.razor`, `PatientChartTestsTab.razor` | TEST-BB-1306 | U | |
| URS-BB-1059 / FRS-BB-1177 | End-user testing pass 281: Ready to issue reasons in view | `ReadyToIssueFormCue.cs`, `Issuing.razor` | TEST-BB-1307 | A | |
| URS-BB-1060 / FRS-BB-1178 | End-user testing pass 282: ABO/Rh discrepancy detail in view | `TestWorklist.razor`, `PatientChartTestsTab.razor`, `Reactions.razor` | TEST-BB-1308 | U | |
| URS-BB-1061 / FRS-BB-1179 | End-user testing pass 283: QC review, recall and hold reasons in view | `PatientChartHeader.razor`, `Issuing.razor`, `Reactions.razor` | TEST-BB-1309 | U | |
| URS-BB-1062 / FRS-BB-1180 | End-user testing pass 284: instrument failure on an expired specimen | `InstrumentAdminDtos.cs`, `InstrumentEndpoints.cs`, `InstrumentFailureNextStep.cs`, `Instruments.razor` | TEST-BB-1310 | U | |
| URS-BB-1063 / FRS-BB-1181 | End-user testing pass 285: retype test named before a retype is started | `ProductRetypeService.cs`, `ProductRetypeDtos.cs`, `Inventory.razor` | TEST-BB-1311 | I | |
| URS-BB-1064 / FRS-BB-1182 | End-user testing pass 286: which message applied an errored HL7 copy | `Hl7Endpoints.cs`, `ViewModels.cs`, `Hl7.razor` | TEST-BB-1312 | U | |
| URS-BB-1065 / FRS-BB-1183 | End-user testing pass 287: crossmatch form says what is missing | `CrossmatchMissingText.cs`, `Compatibility.razor` | TEST-BB-1313 | U | |
| URS-BB-1066 / FRS-BB-1184 | End-user testing pass 288: failed QC first on the supervisor queue | `ReagentQcService.cs`, `SupervisorQueueService.cs`, `SupervisorQueueRule.cs`, `SupervisorQueue.razor`, `Reagents.razor` | TEST-BB-1314, TEST-BB-1315 | U, I | |
| URS-BB-1067 / FRS-BB-1185 | End-user testing pass 289: bedside report on the reaction case | `ReactionBedsideReportText.cs`, `Reactions.razor` | TEST-BB-1316 | U | |
| URS-BB-1068 / FRS-BB-1186 | End-user testing pass 290: cooler differences in view | `CoolerCheckNoteText.cs`, `Issuing.razor` | TEST-BB-1317 | U | |
| URS-BB-1069 / FRS-BB-1187 | End-user testing pass 291: count summaries without zeros | `CountPartsText.cs`, `CoolerCheckService.cs`, `InventoryService.cs`, `DatabaseSeeder.DemoScenarios.cs` | TEST-BB-1318 | U | |
| URS-BB-1070 / FRS-BB-1188 | End-user testing pass 292: active MTP on the downtime sheet | `DowntimePatientSummaryService.cs`, `DowntimePatients.razor` | TEST-BB-1319 | I | |
| URS-BB-1071 / FRS-BB-1189 | End-user testing pass 293: kept tubes say why | `SpecimenStorageService.cs`, `StoreTubes.razor` | TEST-BB-1320 | I | |
| URS-BB-1072 / FRS-BB-1190 | End-user testing pass 294: reserved units not counted as stock | `MinimumStockService.cs`, `MinimumStock.razor` | TEST-BB-1321 | I | |
| URS-BB-1073 / FRS-BB-1191 | End-user testing pass 295: unsent drafts say so | `SupplierOrderDraftText.cs`, `SupplierOrders.razor` | TEST-BB-1322 | U | |
| URS-BB-1074 / FRS-BB-1192 | End-user testing pass 296: a zero card with work left is not clear | `DashboardHomeLayout.cs` | TEST-BB-1323 | U | |
| URS-BB-1075 / FRS-BB-1193 | End-user testing pass 297: reserved units on the available tile | `AvailableStockText.cs`, `Home.razor` | TEST-BB-1324 | U | |
| URS-BB-1076 / FRS-BB-1194 | End-user testing pass 298: hemovigilance fields on the reactions report | `ReportViewSql.cs`, `EfReportSourceReader.cs`, `ReportSourceCatalog.cs`, `ReportSeedCatalog.cs`, migration `20270218000000_ReactionsReportHemovigilance` | TEST-BB-1325 | I | |
| URS-BB-1077 / FRS-BB-1195 | End-user testing pass 299: requirements a reserved unit meets | `SpecialTransfusionRequirementRule.cs`, `PatientAllocationService.cs`, `PatientAllocationDtos.cs`, `PatientChartProductsTab.razor` | TEST-BB-1326 | U | |
| URS-BB-1078 / FRS-BB-1196 | End-user testing pass 300: requirements met at the issue window | `IssuingService.cs`, `IssuingDtos.cs`, `Issuing.razor` | TEST-BB-1327 | I | |
| URS-BB-1079 / FRS-BB-1197 | End-user testing pass 301: choose the mother rather than type her MRN | `MotherCandidates.cs`, `PatientChartHeader.razor` | TEST-BB-1328 | U | |
| URS-BB-1080 / FRS-BB-1198 | End-user testing pass 302: saved UTC times shown in local time | `SavedTimeText.cs`, `Deviations.razor`, `Alerts.razor` | TEST-BB-1329 | U | |
| URS-BB-1081 / FRS-BB-1199 | End-user testing pass 303: count buttons agree with one item | `CountVerb.cs`, `AntibodyIdWorklist.razor` | TEST-BB-1330 | U | |
| URS-BB-1082 / FRS-BB-1200 | End-user testing pass 304: patient antigen type on a possible specificity | `AntibodyIdentificationAssistEvaluator.cs` | TEST-BB-1331 | U | |
| URS-BB-1083 / FRS-BB-1201 | End-user testing pass 305: patient typing refreshes open workup assistance | `AntibodyIdentificationService.cs`, `ImmunohematologyEndpoints.cs` | TEST-BB-1332 | I | |
| URS-BB-1084 / FRS-BB-1202 | End-user testing pass 306: opening a workup picks up a later patient type | `AntibodyIdentificationService.cs` | TEST-BB-1333 | I | |
| URS-BB-1085 / FRS-BB-1203 | End-user testing pass 307: Modify names the product | `UnitProductText.cs`, `Modifications.razor` | TEST-BB-1334 | U | |
| URS-BB-1086 / FRS-BB-1204 | End-user testing pass 308: instrument last message in the status | `InstrumentAdminDtos.cs`, `InstrumentEndpoints.cs`, `InstrumentLastMessageText.cs`, `Instruments.razor` | TEST-BB-1335 | U | |
| URS-BB-1087 / FRS-BB-1205 | End-user testing pass 309: recent pregnancy in the chart header | `SpecimenWindowBanner.cs`, `PatientChartHeader.razor` | TEST-BB-1336 | U | |
| URS-BB-1088 / FRS-BB-1206 | End-user testing pass 310: recent transfusion and the facility window in the chart header | `SpecimenService.cs`, `SpecimenDtos.cs`, `SpecimenEndpoints.cs`, `SpecimenWindowBanner.cs`, `PatientChartHeader.razor` | TEST-BB-1336, TEST-BB-1337 | U, I | |
| URS-BB-1089 / FRS-BB-1207 | End-user testing pass 311: Document transfusion only while out | `PatientChartProductHistoryTab.razor` | TEST-BB-1338 | U | |
| URS-BB-1090 / FRS-BB-1208 | End-user testing pass 312: missing-from-cooler on the unit's row | `CoolerCheckService.cs`, `CoolerMissingText.cs`, `Issuing.razor` | TEST-BB-1339 | U | |
| URS-BB-1091 / FRS-BB-1209 | End-user testing pass 313: cooler check on Issued units | `Issuing.razor` | TEST-BB-1340 | U | |
| URS-BB-1092 / FRS-BB-1210 | End-user testing pass 314: label times in local time | `LabelTime.cs`, `LabelModels.cs`, `CompatibilityTagTemplate.cs`, `ComponentLabelTemplate.cs`, `SpecimenLabelTemplate.cs`, `LabelLayoutComposer.cs`, `PrintService.cs` | TEST-BB-1341 | U | |
| URS-BB-1093 / FRS-BB-1211 | End-user testing pass 315: MTP caller on physician statements | `IssuingService.cs` | TEST-BB-1342 | I | |
| URS-BB-1094 / FRS-BB-1212 | End-user testing pass 316: MTP on the patient timeline | `PatientTimelineService.cs` | TEST-BB-1343 | I | |
| URS-BB-1095 / FRS-BB-1213 | End-user testing pass 317: open MTP on the chart | `MtpChartBanner.cs`, `PatientChartHeader.razor` | TEST-BB-1344 | U | |
| URS-BB-1096 / FRS-BB-1214 | End-user testing pass 318: what each possible duplicate holds | `PatientService.cs`, `PatientDtos.cs`, `PatientDuplicates.razor` | TEST-BB-1345 | I | |
| URS-BB-1097 / FRS-BB-1215 | End-user testing pass 319: unreviewed failed QC on the handoff | `ShiftHandoffService.cs`, `ShiftHandoffItems.cs`, `ShiftHandoff.cs` | TEST-BB-1346 | U | |
| URS-BB-1098 / FRS-BB-1216 | End-user testing pass 320: lookback reason on the notification lists | `LookbackService.cs`, `Lookback.razor` | TEST-BB-1347 | I | |
| URS-BB-1099 / FRS-BB-1217 | End-user testing pass 321: screen times in local time | `SupplierOrders.razor`, `UnitDetail.razor`, `AccountMfa.razor` | TEST-BB-1348 | U | |
| URS-BB-1100 / FRS-BB-1218 | End-user testing pass 322: unreviewed failed QC alert stands apart | `AlertScanner.cs` | TEST-BB-1349 | I | |
| URS-BB-1101 / FRS-BB-1219 | End-user testing pass 323: reading interval not set on Storage temperatures | `StorageTemperatureService.cs`, `StorageReadingText.cs`, `StorageTemps.razor` | TEST-BB-1350 | U, I | |
| URS-BB-1102 / FRS-BB-1220 | End-user testing pass 324: STAT turnaround target not set on the test worklist | `TestWorklistService.cs`, `TestWorklistDtos.cs`, `TestWorklist.razor` | TEST-BB-1351 | I | |
| URS-BB-1103 / FRS-BB-1221 | Medical director decisions as facility settings | `FacilityPolicyKeys.cs`, `FacilityPolicyCatalog.cs`, `FacilityPolicyService.cs`, rules and services named in FRS-BB-1221 | TEST-BB-1352 to TEST-BB-1363 | U, I | |
| URS-BB-1104 / FRS-BB-1222 | End-user testing pass 325: second ABO/Rh due among the Ready to issue reasons | `ReadyToIssueFormCue.cs` | TEST-BB-1364 | U | |
| URS-BB-1105 / FRS-BB-1223 | End-user testing pass 326: record an issued unit missing | `UnitDetail.razor`, `FinalDispositionBoardService.cs`, `IssuingService.cs`, `CoolerMissingText.cs` | TEST-BB-1365 | I | |
| URS-BB-1106 / FRS-BB-1224 | End-user testing pass 327: the way out for a missing or damaged unit | `SupervisorQueueService.cs` | TEST-BB-1366 | I | |
| URS-BB-1107 / FRS-BB-1225 | End-user testing pass 328: patient antibody record report | `ReportViewSql.cs`, `ReportSourceCatalog.cs`, `ReportSeedCatalog.cs`, `EfReportSourceReader.cs` | TEST-BB-1367 | I | |
| URS-BB-1108 / FRS-BB-1226 | End-user testing pass 329: patient special requirements report | `ReportViewSql.cs`, `ReportSourceCatalog.cs`, `ReportSeedCatalog.cs`, `EfReportSourceReader.cs` | TEST-BB-1368 | I | |
| URS-BB-1109 / FRS-BB-1227 | End-user testing pass 330: chart's Document transfusion opens ward receipt first | `Issuing.razor`, `ReferenceEndpoints.cs` | TEST-BB-1369 | U | |
| URS-BB-1110 / FRS-BB-1228 | End-user testing pass 331: reaction under investigation on a blood order | `BloodOrderWorklistService.cs`, `BloodOrders.razor` | TEST-BB-1370 | I | |
| URS-BB-1111 / FRS-BB-1229 | End-user testing pass 332: no thawed unit into a freezer | `InventoryService.cs`, `InventoryLocationPolicyRule.cs` | TEST-BB-1371 | I | |
| URS-BB-1112 / FRS-BB-1230 | End-user testing pass 333: thawed unit in a freezer marked wrong storage | `InventoryLocationPolicyRule.cs`, `InventoryService.cs`, `InventoryEndpoints.cs`, `ReferenceDtos.cs`, `Inventory.razor` | TEST-BB-1372 | U | |
| URS-BB-1113 / FRS-BB-1231 | End-user testing pass 334: temperature readings not tracked, not clear | `DashboardQueueCatalog.cs`, `Home.razor` | TEST-BB-1373 | U | |
| URS-BB-1114 / FRS-BB-1232 | End-user testing pass 335: tubes due for discard not tracked, not clear | `DashboardQueueCatalog.cs`, `Home.razor`, `ReferenceEndpoints.cs` | TEST-BB-1374 | U | |
| URS-BB-1115 / FRS-BB-1233 | End-user testing pass 336: keep the tube of an open antibody identification | `SpecimenDiscardRule.cs`, `SpecimenStorageService.cs` | TEST-BB-1375 | U, I | |
| URS-BB-1116 / FRS-BB-1234 | End-user testing pass 337: keep the tube of an open DAT/elution workup | `SpecimenDiscardRule.cs`, `SpecimenStorageService.cs` | TEST-BB-1376 | U, I | |
| URS-BB-1117 / FRS-BB-1235 | End-user testing pass 338: kept tubes not due for discard | `SpecimenStorageService.cs` | TEST-BB-1377 | I | |
| URS-BB-1118 / FRS-BB-1236 | End-user testing pass 339: post-transfusion specimen asked for early | `ReactionWorkupCompletenessRule.cs` | TEST-BB-1378 | U | |
| URS-BB-1119 / FRS-BB-1237 | End-user testing pass 340: open MTP flagged on the patient list | `PatientService.cs`, `Patients.razor` | TEST-BB-1379 | I | |
| URS-BB-1120 / FRS-BB-1238 | End-user testing pass 341: why no RhIG dose was calculated | `RhigQueue.razor` | TEST-BB-1380 | U | |
| URS-BB-1121 / FRS-BB-1239 | End-user testing pass 342: C:T ratio target | `UtilizationRule.cs`, `UtilizationService.cs`, `UtilizationRow.razor`, `FacilityPolicyCatalog.cs` | TEST-BB-1381 | U, I | |
| URS-BB-1122 / FRS-BB-1240 | End-user testing pass 343: reagents not linked to any test | `Reagents.razor` | TEST-BB-1382 | U | |
| URS-BB-1123 / FRS-BB-1241 | End-user testing loop 2: known ABO/RhD codes; no prefilled receipt codes | `UsPublicAboRhdCodeSeed.cs`, `DatabaseSeeder.cs`, `IsbtReceive.razor` | TEST-BB-1383 | I, U | |
| URS-BB-1124 / FRS-BB-1242 | End-user testing loop 2 tick 2: ABO/Rh and value types in words | `Ui.cs`, `AdminTests.razor` | TEST-BB-1384 | U | |
| URS-BB-1125 / FRS-BB-1243 | End-user testing loop 2 tick 3: freeze, deglycerolize, plasma reduction, rejuvenate | `Enums.cs`, `OrderActionValidator.cs`, `Modifications.razor`, `AdminActions.razor` | TEST-BB-1385 | U, I | |
| URS-BB-1126 / FRS-BB-1244 | End-user testing loop 2 tick 4: Administration menu by task | `NavMenu.razor` | TEST-BB-1386 | U | |
| URS-BB-1127 / FRS-BB-1245 | End-user testing loop 2 tick 5: product list in words with ISBT code | `AdminProducts.razor` | TEST-BB-1387 | U | |
| URS-BB-1128 / FRS-BB-1246 | End-user testing loop 2 tick 6: builder pages in words | `Ui.cs`, `AdminCompatibilityRules.razor`, `AdminIsbtProductCodes.razor`, `AdminProductBilling.razor`, `AdminTestServiceBilling.razor`, `AdminActionBilling.razor`, `AdminActions.razor` | TEST-BB-1388 | U | |
| URS-BB-1129 / FRS-BB-1247 | End-user testing loop 2 tick 7: audit and reaction list in words | `Audit.razor`, `Reactions.razor` | TEST-BB-1389 | U | |
| URS-BB-1130 / FRS-BB-1248 | End-user testing loop 2 tick 8: dropdown choices in words | `AdminProductBilling.razor`, `AdminTestServiceBilling.razor`, `AdminActionBilling.razor`, `AdminCompatibilityRules.razor` | TEST-BB-1390 | U | |
| URS-BB-1131 / FRS-BB-1249 | End-user testing loop 2 tick 9: copy a product or modification rule | `AdminProducts.razor`, `AdminModificationRules.razor` | TEST-BB-1391 | U | |
| URS-BB-1132 / FRS-BB-1250 | End-user testing loop 2 tick 10: frozen dating not capped at liquid dating | `ModificationExpirationRule.cs`, `BloodProductModificationService.cs` | TEST-BB-1392 | U | |
| URS-BB-1133 / FRS-BB-1251 | End-user testing loop 2 tick 11: reflex trigger value suggestions and warning | `ReflexTriggerValues.cs`, `AdminReflexRules.razor` | TEST-BB-1393 | U | |
| URS-BB-1134 / FRS-BB-1252 | End-user testing loop 2 tick 12: mixed field grade | `SubtestChoiceDefinition.cs` | TEST-BB-1394 | U | |
| URS-BB-1135 / FRS-BB-1253 | End-user testing loop 2 tick 13: subtests missing standard grades | `SubtestChoiceDefinition.cs`, `AdminSubtests.razor` | TEST-BB-1395 | U | |
| URS-BB-1136 / FRS-BB-1254 | End-user testing loop 2 tick 14: add one licensed product code | `AdminIsbtProductCodes.razor` | TEST-BB-1396 | U | |
| URS-BB-1137 / FRS-BB-1255 | Mixed-ABO pooling phase 1: pool components recorded | `PoolComponents.cs`, `BloodUnit.cs`, `BloodProductModificationService.cs`, `UnitDetail.razor` | TEST-BB-1397 | U, I | |
| URS-BB-1138 / FRS-BB-1256 | End-user testing loop 2 tick 16: freeze dating wording on the builders | `AdminExpirationModificationCodes.razor`, `AdminModificationRules.razor` | TEST-BB-1398 | U | |
| URS-BB-1139 / FRS-BB-1257 | End-user testing loop 2 tick 17: builder page links | `AdminTests.razor`, `AdminProducts.razor` | TEST-BB-1399 | U | |
| URS-BB-1140 / FRS-BB-1258 | End-user testing loop 2 tick 19: freeze and deglycerolize result storage | `ModificationResultStorageRule.cs`, `BloodProductModificationService.cs`, `Modifications.razor` | TEST-BB-1400 | U | |
| URS-BB-1141 / FRS-BB-1259 | End-user testing loop 2 tick 20: ABO/Rh reflex trigger suggestions as matched | `ReflexTriggerValues.cs` | TEST-BB-1401 | U | |
| URS-BB-1142 / FRS-BB-1260 | End-user testing loop 2 tick 22: retiring a test names its uses | `TestRetirementImpactRule.cs`, `TestDefinitionAdminService.cs` | TEST-BB-1402 | U, I | |
| URS-BB-1143 / FRS-BB-1261 | End-user testing loop 2 tick 23: retiring a product names its uses | `ProductRetirementImpactRule.cs`, `ProductAdminService.cs` | TEST-BB-1403 | U, I | |
| URS-BB-1144 / FRS-BB-1262 | End-user testing loop 2 tick 24: retiring a subtest or phase names its panels | `PanelPartRetirementImpactRule.cs`, `SubtestDefinitionAdminService.cs`, `PhaseDefinitionAdminService.cs` | TEST-BB-1404 | U, I | |
| URS-BB-1145 / FRS-BB-1263 | End-user testing loop 2 tick 26: retiring a specimen type names its tests | `SpecimenTypeAdminService.cs` | TEST-BB-1405 | I | |
| URS-BB-1146 / FRS-BB-1264 | End-user testing loop 2 tick 27: retiring a blood attribute names its uses | `BloodAttributeAdminService.cs` | TEST-BB-1406 | I | |
| URS-BB-1147 / FRS-BB-1265 | End-user testing loop 2 tick 29: enum fields in words on two more builders | `AdminCrossmatchSettings.razor`, `AdminTransfusionCriteria.razor` | TEST-BB-1407 | U | |
| URS-BB-1148 / FRS-BB-1266 | End-user testing loop 2 tick 31: Admin Home grouped like the menu | `AdminHome.razor` | TEST-BB-1408 | U | |
| URS-BB-1149 / FRS-BB-1267 | End-user testing loop 2 tick 33: grouper member picker | `AdminTestGroupers.razor` | TEST-BB-1409 | U | |
| URS-BB-1150 / FRS-BB-1268 | End-user testing loop 2 tick 34: product attribute picker and clickable controls | `AdminProducts.razor` | TEST-BB-1410 | U | |
| URS-BB-1151 / FRS-BB-1269 | End-user testing loop 2 tick 35: order action wording | `AdminActions.razor`, `modifications.md`, `patient-orders.md` | TEST-BB-1411 | U | |
| URS-BB-1152 / FRS-BB-1270 | End-user testing loop 2 tick 36: Modify products wording | `Modifications.razor`, `modifications.md` | TEST-BB-1412 | U | |
| URS-BB-1153 / FRS-BB-1271 | End-user testing loop 2 tick 37: value types explained in the Tests help | `tests.md` | TEST-BB-1413 | U | |
| URS-BB-1154 / FRS-BB-1272 | End-user testing loop 2 tick 39: test grouper naming | `AdminReactionWorkupSettings.razor`, `ReactionWorkupService.cs`, `ConfigValidators.cs` | TEST-BB-1414 | I | |
| URS-BB-1155 / FRS-BB-1273 | Mixed-ABO pooling phase 3: cryo setting and pool group | `ProductType.cs`, `UnitModificationEligibilityRule.cs`, `PoolComponents.cs`, `BloodProductModificationService.cs`, `AdminProducts.razor`, `Hl7BpsBuilder.cs` | TEST-BB-1415 | I | |
| URS-BB-1156 / FRS-BB-1274 | Mixed-ABO pooling phase 2: per-component compatibility, fail closed | `AboCompatibilityRule.cs`, `IssueGate.cs`, `CompatibilityService.cs`, `PatientAllocationService.cs` | TEST-BB-1416 | U | |
| URS-BB-1157 / FRS-BB-1275 | End-user testing loop 2 tick 43: mixed-pool note before pooling | `Ui.cs`, `Modifications.razor` | TEST-BB-1417 | U | |
| URS-BB-1158 / FRS-BB-1276 | End-user testing loop 2 tick 47: Exceptions page says which definitions are used | `ExceptionOverridePolicy.cs`, `AdminExceptions.razor` | TEST-BB-1418 | U | |
| URS-BB-1159 / FRS-BB-1277 | End-user testing loop 2 tick 48: product names on the Modification Rules list | `AdminModificationRules.razor` | TEST-BB-1419 | U | |
| URS-BB-1160 / FRS-BB-1278 | End-user testing loop 2 tick 50: unit pickers say when nothing matches | `FilterableComboBox.razor`, `UnitPickerComboBox.razor` | TEST-BB-1420 | U | |
| URS-BB-1161 / FRS-BB-1279 | End-user testing loop 2 tick 51: modify choices name the target product | `Modifications.razor` | TEST-BB-1421 | U | |
| URS-BB-1162 / FRS-BB-1280 | End-user testing loop 2 tick 53: Irradiator field suggests irradiators only | `Modifications.razor` | TEST-BB-1422 | U | |
| URS-BB-1163 / FRS-BB-1281 | End-user testing loop 2 tick 54: optional modification reason by facility policy | `ModificationReasonRule.cs`, `FacilityPolicyCatalog.cs`, `BloodProductModificationService.cs`, `Modifications.razor` | TEST-BB-1423 | I | |
| URS-BB-1164 / FRS-BB-1282 | End-user testing loop 2 tick 56: Allowed result values only where used | `AdminTests.razor` | TEST-BB-1424 | U | |
| URS-BB-1165 / FRS-BB-1283 | End-user testing loop 2 tick 58: one missing-grade summary and Add to all on Subtests | `AdminSubtests.razor` | TEST-BB-1425 | U | |
| URS-BB-1166 / FRS-BB-1284 | End-user testing loop 2 tick 59: check cells validate a chosen phase | `ConfigValidators.cs`, `PhaseDefinitionAdminService.cs`, `AdminPhases.razor` | TEST-BB-1426 | U | |
| URS-BB-1167 / FRS-BB-1285 | End-user testing loop 2 tick 62: product ISBT code suggested from the loaded catalog | `AdminProducts.razor` | TEST-BB-1427 | U | |
| URS-BB-1168 / FRS-BB-1286 | End-user testing loop 2 tick 63: unused product rule fields shown as notes | `AdminProducts.razor`, `docs/user-manual/admin/products.md` | TEST-BB-1428 | U | |
| URS-BB-1169 / FRS-BB-1287 | Tube storage days, automatic discard and medical director expiration extension as facility settings | `FacilityPolicyCatalog.cs`, `SpecimenStorageService.cs`, `SpecimenService.cs`, `ExpiredSpecimenOrderSweepService.cs`, `StoreTubes.razor`, `PatientChartSpecimensTab.razor`, `docs/user-manual/clinical/store-tubes.md`, `docs/user-manual/clinical/patient-specimens.md` | TEST-BB-1429, TEST-BB-1430 | D, I | |
| URS-BB-1170 / FRS-BB-1288 | End-user testing loop 3 tick 71: Facility Policies descriptions from the catalog | `FacilityPolicyAdminDtos.cs` | TEST-BB-1431 | A | |
| URS-BB-1171 / FRS-BB-1289 | End-user testing loop 3 tick 72: one Antibody ID group on Facility Policies | `FacilityPolicyCatalog.cs`, `DatabaseSeeder.AntibodyPanels.cs` | TEST-BB-1432 | D | |
| URS-BB-1172 / FRS-BB-1290 | Out-of-range transport container temperature refused, units quarantined | `TransportContainerRule.cs`, `MtpPackingService.cs`, `InventoryService.cs`, `Issuing.razor`, `InventoryShipOut.razor`, `docs/user-manual/admin/transport-containers.md` | TEST-BB-1433 | D, I | |
| URS-BB-1173 / FRS-BB-1291 | System cancellation reason marked on its builder | `AdminOrderCancellationReasons.razor`, `docs/user-manual/admin/order-cancellation-reasons.md` | TEST-BB-1434 | U | |
| URS-BB-1174 / FRS-BB-1292 | Blood Suppliers intro in plain words | `AdminBloodSuppliers.razor` | TEST-BB-1435 | U | |
| URS-BB-1175 / FRS-BB-1293 | Auto-thaw picker offers frozen plasma codes only | `IsbtFrozenStorageRule.cs`, `AdminAutoThawProducts.razor` | TEST-BB-1436 | D | |
| URS-BB-1176 / FRS-BB-1294 | Container without a validated range cannot be packed | `TransportContainerRule.cs`, `InventoryService.cs`, `Issuing.razor`, `InventoryShipOut.razor`, `docs/user-manual/admin/transport-containers.md` | TEST-BB-1437 | D, I | |
| URS-BB-1177 / FRS-BB-1295 | Empty reaction or treatment list is named on its builder | `AdminReactionCatalog.razor` | TEST-BB-1438 | U | |
| URS-BB-1178 / FRS-BB-1296 | Example modification charge codes carry matching CPT | `DatabaseSeeder.cs` | TEST-BB-1439 | I | |
| URS-BB-1179 / FRS-BB-1297 | Charge Rules explains the fallback and links every billing screen | `AdminChargeRules.razor`, `docs/user-manual/admin/charge-rules.md` | TEST-BB-1440 | U | |
| URS-BB-1180 / FRS-BB-1298 | Single-trigger billing maps drop the trigger column and field | `AdminActionBilling.razor`, `AdminTestServiceBilling.razor` | TEST-BB-1441 | U | |
| URS-BB-1181 / FRS-BB-1299 | Product Billing intro names both triggers | `AdminProductBilling.razor` | TEST-BB-1442 | U | |
| URS-BB-1182 / FRS-BB-1300 | Storage location edit reason beside Save; satellite said once | `AdminInventoryLocations.razor` | TEST-BB-1443 | U | |
| URS-BB-1183 / FRS-BB-1301 | MTP pack and transport container edit reason beside Save | `AdminMtpPacks.razor`, `AdminTransportContainers.razor` | TEST-BB-1444 | U | |
| URS-BB-1184 / FRS-BB-1302 | HL7 order keeps the ordering location name and mapping | `OrderingLocationService.cs`, `Hl7InboundProcessor.cs` | TEST-BB-1445 | I | |
| URS-BB-1185 / FRS-BB-1303 | Mapping and rule reference panels named apart from help | `InstrumentHelpPanel.razor`, `RuleHelpPanel.razor` | TEST-BB-1446 | U | |
| URS-BB-1186 / FRS-BB-1304 | SQL reference panel; security level explained on Roles | `SqlReportHelpPanel.razor`, `AdminRoles.razor` | TEST-BB-1447 | U | |
| URS-BB-1187 / FRS-BB-1305 | Reference-only exceptions show no level or override setting | `AdminExceptions.razor` | TEST-BB-1448 | U | |
| URS-BB-1188 / FRS-BB-1306 | Access review folded below the user list | `AdminUsers.razor` | TEST-BB-1449 | U | |
| URS-BB-1189 / FRS-BB-1307 | Seeded RBC-ABO-BASE row described in words | `DatabaseSeeder.cs` | TEST-BB-1450 | I | |
| URS-BB-1190 / FRS-BB-1308 | Electronic XM test cannot be a serologic default | `ConfigValidators.cs` | TEST-BB-1451 | U | |
| URS-BB-1190 / FRS-BB-1309 | Crossmatch Settings lists leave each other out | `AdminCrossmatchSettings.razor` | TEST-BB-1452 | U | |
| URS-BB-1191 / FRS-BB-1310 | P-tag layout heading matches its menu entry | `AdminPtag.razor` | TEST-BB-1453 | U | |
| URS-BB-1192 / FRS-BB-1311 | Edit an antibody panel lot's name and expiry with a reason | `AntibodyPanelLotAdminService.cs`, `AdminAntibodyPanelLots.razor` | TEST-BB-1454, TEST-BB-1455, TEST-BB-1456 | I, U | |
| URS-BB-1193 / FRS-BB-1312 | Rename an antibody panel manufacturer with a reason | `AntibodyPanelLotAdminService.cs`, `AdminAntibodyPanelLots.razor` | TEST-BB-1457, TEST-BB-1458, TEST-BB-1459 | I, U | |
| URS-BB-1194 / FRS-BB-1313 | History panel names its item and scrolls into view | `ConfigHistoryPanel.razor`, `AdminSpecimenTypes.razor` | TEST-BB-1460 | U | |
| URS-BB-1195 / FRS-BB-1314 | Phases page explains phase setup | `AdminPhases.razor` | TEST-BB-1461 | U | |
| URS-BB-1196 / FRS-BB-1315 | Blank-name label notes removed from builders and order entry | `AdminTestGroupers.razor`, `PatientChartOrdersTab.razor` | TEST-BB-1462 | U | |
| URS-BB-1197 / FRS-BB-1316 | Subtests help points to Tests for phases | `AdminSubtests.razor` | TEST-BB-1463 | U | |
| URS-BB-1198 / FRS-BB-1317 | Pathogen reduction modification type | `Enums.cs`, `AdminModificationRules.razor` | TEST-BB-1464, TEST-BB-1465 | I, U | |
| URS-BB-1199 / FRS-BB-1318 | Product shelf life shown in days | `AdminProducts.razor`, `Ui.cs` | TEST-BB-1466 | U | |
| URS-BB-1200 / FRS-BB-1319 | Modify shows the unit ISBT code from its product | `Modifications.razor` | TEST-BB-1467 | U | |
| URS-BB-1201 / FRS-BB-1320 | Interface Setup acronyms and single notes | `Ui.cs`, `AdminHl7Endpoints.razor` | TEST-BB-1468 | U | |
| URS-BB-1202 / FRS-BB-1321 | History entity names in words, Close only when it closes | `ConfigHistoryPanel.razor`, `AdminHistory.razor` | TEST-BB-1469 | U | |
| URS-BB-1203 / FRS-BB-1322 | Minimum stock short intro and How it works | `MinimumStock.razor` | TEST-BB-1470 | U | |
| URS-BB-1204 / FRS-BB-1323 | ISBT Receive plain intro and delivery names | `IsbtReceive.razor` | TEST-BB-1471 | U | |
| URS-BB-1205 / FRS-BB-1324 | Blood orders short intro and How it works | `BloodOrders.razor` | TEST-BB-1472 | U | |
| URS-BB-1206 / FRS-BB-1325 | Specimen type override on result entry (OCD-095) | `SpecimenTypeCompatibilityRule.cs`, `ResultService.cs`, `TestWorklistService.cs`, `TestResultEntryPanel.razor` | TEST-BB-1473, TEST-BB-1474, TEST-BB-1475, TEST-BB-1476 | U, I | |
| URS-BB-1207 / FRS-BB-1326 | Recall button says what it needs | `Lookback.razor` | TEST-BB-1477 | U | |
| URS-BB-1208 / FRS-BB-1327 | Reaction board report due only when due | `Reactions.razor` | TEST-BB-1478 | U | |
| URS-BB-1209 / FRS-BB-1328 | Deviation list long descriptions collapsed | `Deviations.razor` | TEST-BB-1479 | U | |
| URS-BB-1210 / FRS-BB-1329 | QC, RhIG, Rh, RhD spelled as written | `Ui.cs` | TEST-BB-1480 | U | |
| URS-BB-1211 / FRS-BB-1330 | Downtime audit chain and HL7 wording | `DowntimeReconciliation.razor` | TEST-BB-1481 | U | |
| URS-BB-1212 / FRS-BB-1331 | Shared DFT waiting reason shown once | `Billing.razor` | TEST-BB-1482 | U | |
| URS-BB-1213 / FRS-BB-1332 | Print buttons wait for their field | `Printing.razor` | TEST-BB-1483 | U | |
| URS-BB-1214 / FRS-BB-1333 | Shared HL7 waiting reason shown once | `Hl7.razor` | TEST-BB-1484 | U | |
| URS-BB-1215 / FRS-BB-1334 | Expired specimens not offered for crossmatch; extend first | `Compatibility.razor`; `CrossmatchSpecimenRule` | TEST-BB-1485 | U | |
| URS-BB-1216 / FRS-BB-1335 | Issue unit says what it waits for | `Issuing.razor` | TEST-BB-1486 | U | |
| URS-BB-1217 / FRS-BB-1336 | Antibody workup row links in place | `AntibodyIdWorklist.razor` | TEST-BB-1487 | U | |
| URS-BB-1218 / FRS-BB-1337 | RhIG queue short intro | `RhigQueue.razor` | TEST-BB-1488 | U | |
| URS-BB-1219 / FRS-BB-1338 | Reagent field notes collapsed | `Reagents.razor` | TEST-BB-1489 | U | |
| URS-BB-1220 / FRS-BB-1339 | Store tubes short intro | `StoreTubes.razor` | TEST-BB-1490 | U | |
| URS-BB-1221 / FRS-BB-1340 | Shared worklist block reason shown once | `TestWorklist.razor` | TEST-BB-1491 | U | |
| URS-BB-1222 / FRS-BB-1341 | Patient list rows trimmed | `Patients.razor` | TEST-BB-1492 | U | |
| URS-BB-1223 / FRS-BB-1342 | Expired-unit alert counted words | `AlertScanner.cs` | TEST-BB-1493 | U | |
| URS-BB-1224 / FRS-BB-1343 | Start here not repeated as a tile | `DashboardHomeLayout.cs`, `Home.razor` | TEST-BB-1494 | U | |
| URS-BB-1225 / FRS-BB-1344 | Uniform report marks hidden | `Reports.razor` | TEST-BB-1495 | U | |
| URS-BB-1226 / FRS-BB-1345 | Own-QC note said once | `SupervisorQueue.razor` | TEST-BB-1496 | U | |
| URS-BB-1227 / FRS-BB-1346 | Test builder related setup line | `AdminTests.razor` | TEST-BB-1497 | U | |
| URS-BB-1228 / FRS-BB-1347 | Product builder header and retype column | `AdminProducts.razor` | TEST-BB-1498 | U | |
| URS-BB-1229 / FRS-BB-1348 | Paper crossmatch on an expired specimen: extend first | `ExpiredSpecimenBackEntryRule.cs`, `TestWorklistService.cs` | TEST-BB-1499 | U | |
| URS-BB-1230 / FRS-BB-1349 | Admin related setup lines | `Admin*.razor` | TEST-BB-1500 | U | |
| URS-BB-1231 / FRS-BB-1350 | ISBT shared status and version said once | `AdminIsbtProductCodes.razor` | TEST-BB-1501 | U | |
| URS-BB-1232 / FRS-BB-1351 | Modify Products short intro and add-rule link | `Modifications.razor` | TEST-BB-1502 | U | |
| URS-BB-1233 / FRS-BB-1352 | Related setup line on every admin page | `Admin*.razor` | TEST-BB-1500 | U | |
| URS-BB-1234 / FRS-BB-1353 | Specimen-type warnings name the override | `AdminTests.razor`, `PatientChartForms.cs` | TEST-BB-1503 | U | |
| URS-BB-1235 / FRS-BB-1354 | Common expiration offsets, in time order | `DatabaseSeeder.DemoScenarios.cs`, `AdminDtos.cs` | TEST-BB-1504, TEST-BB-1505 | I, U | |
| URS-BB-1236 / FRS-BB-1355 | Subtest shared result type said once | `AdminSubtests.razor` | TEST-BB-1506 | U | |
| URS-BB-1237 / FRS-BB-1356 | Grouper picker names left-out drafts | `AdminTestGroupers.razor` | TEST-BB-1507 | U | |
| URS-BB-1238 / FRS-BB-1357 | Reflex pickers name left-out drafts | `AdminReflexRules.razor`, `DraftTestNote.cs` | TEST-BB-1508 | U | |
| URS-BB-1239 / FRS-BB-1358 | Every admin test picker names left-out drafts | `AdminSpecimenTypes.razor`, `DraftTestNote.cs` | TEST-BB-1509 | U | |
| URS-BB-1240 / FRS-BB-1359 | Plain words on admin screens | `AdminHome.razor`, `AdminAntibodyPanelLots.razor` | TEST-BB-1510 | U | |
| URS-BB-1241 / FRS-BB-1360 | Plain words on every screen | `AntibodyIdentification.razor`, `AntibodyIdWorklist.razor` | TEST-BB-1510 | U | |
| URS-BB-1242 / FRS-BB-1361 | Spaced Antibody ID count links | `AntibodyIdWorklist.razor` | TEST-BB-1511 | U | |
| URS-BB-1243 / FRS-BB-1362 | Spaced table-row buttons | `app.css` | TEST-BB-1512 | U | |
| URS-BB-1244 / FRS-BB-1363 | ABO/Rh presets only on ABO/Rh tests | `AdminTests.razor` | TEST-BB-1513 | U | |
| URS-BB-1245 / FRS-BB-1364 | Pick list starts blank | `AdminSubtests.razor` | TEST-BB-1514 | U | |
| URS-BB-1246 / FRS-BB-1365 | Plain words in rule messages | `AntibodyIdentificationHistoryPostRule`, `FacilityPolicyCatalog` | TEST-BB-1515 | U | |
| URS-BB-1247 / FRS-BB-1366 | Intro line on every builder | `AdminRules.razor` | TEST-BB-1516 | U | |
| URS-BB-1248 / FRS-BB-1367 | Add a product attribute from the product form | `AdminProducts.razor`, `ProductAdminService.cs`, `ProductAttributeRule.cs` | TEST-BB-1517, TEST-BB-1518, TEST-BB-1519 | I, U, D | |
| URS-BB-1249 / FRS-BB-1368 | Special Requirements points to where attributes are added | `AdminSpecialRequirements.razor` | TEST-BB-1520 | U | |
| URS-BB-1250 / FRS-BB-1369 | Admin headings match the menu | `Admin*.razor` | TEST-BB-1521 | U | |
| URS-BB-1251 / FRS-BB-1370 | Cancellation reason can require a comment | `OrderService.cs`, `AdminOrderCancellationReasons.razor`, `PatientDetail.razor` | TEST-BB-1522, TEST-BB-1523 | I, U | |
| URS-BB-1252 / FRS-BB-1371 | Cryoprecipitate codes offered for auto thaw | `AdminAutoThawProducts.razor` | TEST-BB-1524 | U | |
| URS-BB-1253 / FRS-BB-1372 | Transfusion Criteria in plain words | `AdminTransfusionCriteria.razor` | TEST-BB-1525 | U | |
| URS-BB-1254 / FRS-BB-1373 | Correct from Test history | `PatientChartTestHistoryTab.razor`, `PatientDetail.razor` | TEST-BB-1526 | U | |
| URS-BB-391 / FRS-BB-628 | Reagent QC on the home screen, failed and overdue named | `DashboardQueueCatalog.ReagentQcNote` | TEST-BB-494 | U | |
| URS-BB-391 / FRS-BB-629 | Reagent QC result block shown on the worklist before entry | `ReagentQcResultBlock` | TEST-BB-495 | U | |
| URS-BB-391 / FRS-BB-630 | Daily QC by lot scan, last expected offered, recent QC listed | `ReagentQcService.ListRecentQcAsync`; `ReagentQcHistory` | TEST-BB-496 | I | |
| URS-BB-494 / FRS-BB-556 | Several units for one patient at the bedside, with the next unit offered | `IssueRun.NextAtBedside`; `Issuing.razor` | TEST-BB-418 | D | |
| URS-BB-494 / FRS-BB-557 | Scan and Enter selects in pick lists; a picked unit brings its reserved patient | `FilterableComboBox`; `IssueRun.ForPickedUnit` | TEST-BB-419 | D | |
| URS-BB-494 / FRS-BB-558 | Unit page shows its reservation and issues from there | `UnitDetail.razor`; `IssueRun.RoutineIssueBlocks` | TEST-BB-420 | D | |
| URS-BB-494 / FRS-BB-559 | Issued unit page shows where it went and its next step | `UnitDetail.razor`; `IssueRun.NextStepForIssued` | TEST-BB-421 | D | |
| URS-BB-494 / FRS-BB-560 | Timelines show the crossmatch result and ward receipt | `PatientTimelineService`; `CrossmatchValidityRule.Shown` | TEST-BB-422 | D / I | |
| URS-BB-494 / FRS-BB-565 | Several units reserved for one order without reopening the panel | `PatientDetail.razor` | Run check | R | UI state only; exercised live in Cycle 390 |
| OCD-041 / FRS-BB-517 | Issue override fields stored as named and trimmed; blank authorizer refused | `IssuingService` | TEST-BB-378 | I | |
| URS-BB-435 / FRS-BB-472 | MTP pack report in facility local time | `IFacilityTimeZone`; `FacilityTimeZone`; `MtpPackingService`; `MtpPackReport.razor` | TEST-BB-328 | I | OCD-045 time decision |
| URS-BB-1337 / FRS-BB-1456 | Every page has one compact frame: a one-row top bar, a menu that folds and can be searched, and starred screens. | PR-004 | TEST-BB-1615 | Web, D | |
| URS-BB-1338 / FRS-BB-1457 | A reload or a new tab in the same browser stays signed in until the usual idle limit, sign-out, or the browser closes. A locked screen stays locked. | PR-004 | TEST-BB-1616 | Web, E2E | |
| URS-BB-1339 / FRS-BB-1458 | Ctrl+K opens any screen, common action, or record; the menu shows how much waits; going back returns to the same rows; a saved step links to the next one. | PR-004 | TEST-BB-1617 | API, Web, E2E | |
| URS-BB-1340 / FRS-BB-1459 | Entries typed and not saved can be put back for 24 hours by the person who typed them. Results, scans, signatures, and passwords are never kept. | PR-004 | TEST-BB-1618 | D, API, E2E | |
| URS-BB-1341 / FRS-BB-1460 | A form marks what it needs, points at the field an error names, ignores a second press, and asks before anything typed is lost. | PR-004 | TEST-BB-1619 | API, E2E | |
| URS-BB-1342 / FRS-BB-1461 | Each person can choose and order the columns of a list. A value always stays under its own heading, and columns with safety information stay on. | PR-004 | TEST-BB-1620 | E2E | |
| URS-BB-1343 / FRS-BB-1462 | A list shows its filters in use, its times relative to now, a preview of a patient or unit, and works on a phone. | PR-004 | TEST-BB-1621 | API, E2E | |
| URS-BB-1344 / FRS-BB-1463 | Alerts are grouped by severity and area. Several alerts or tasks can be handled together, each still recorded on its own. | PR-004 | TEST-BB-1622 | D, page | |
| URS-BB-1345 / FRS-BB-1464 | A date and time field shall offer the current facility time, quick choices, and typed short forms, and shall say how far away the entered time is. | PR-004 | TEST-BB-1623 | E2E | |
| URS-BB-1346 / FRS-BB-1465 | Where a form takes a patient, unit, or specimen number, it shall show whose or which record the number belongs to before the form is saved. Fields that check identity shall not be filled this way. | PR-004 | TEST-BB-1623 | E2E | |
| URS-BB-1347 / FRS-BB-1466 | Issuing one unit and receiving a delivery shall be able to go one step at a time, ending with a read-back or a count, and shall show the whole form for an emergency or massive transfusion issue. | PR-004 | TEST-BB-1624 | E2E | |
| URS-BB-1348 / FRS-BB-1467 | The system shall start a printer format or storage location choice with the person's last choice, and shall not do so for a clinical choice. | PR-004 | TEST-BB-1623 | E2E | |
| URS-BB-1349 / FRS-BB-1468 | Keep in view who the patient is and what matters about them, and show the patient and the unit side by side at the crossmatch. | PR-004 | TEST-BB-1625 | E2E | |
| URS-BB-1350 / FRS-BB-1469 | Show the test entry beside the list, stock at a glance, supervisor work by kind, and where a unit is in its life. | PR-004 | TEST-BB-1626 | Unit / API / E2E | |
| URS-BB-1351 / FRS-BB-1470 | Read and change one facility setting at a time in everyday words, without losing anything its description says. | PR-004 | TEST-BB-1627 | Component | |
| URS-BB-1352 / FRS-BB-1471 | Arrange my own dashboard without being able to hide overdue or safety work. | PR-004 | TEST-BB-1628 | Unit / E2E | |
| URS-BB-1353 / FRS-BB-1472 | Tell every status by a mark and words as well as a color, and learn the screens from a short tour and a list of what changed. | PR-004 | TEST-BB-1629 | E2E | |

Citations support validation evidence. They are **not** a claim that this software is AABB-accredited or FDA-cleared.

Stable ID map: `docs/requirements/USER_REQUIREMENTS.md`, `FUNCTIONAL_REQUIREMENTS.md`, `DESIGN_REQUIREMENTS.md`.
Living risk register: `docs/risk/RISK_REGISTER.md`.
