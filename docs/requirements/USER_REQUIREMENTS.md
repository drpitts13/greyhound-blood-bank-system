# User requirements

IDs are stable. Citations support validation evidence. They are **not** a claim
that this software is AABB-accredited or FDA-cleared.

| ID | Need | Priority | Related FRS |
|---|---|---|---|
| URS-BB-001 | Staff can identify a patient by enterprise identifiers (MRN and a second identifier), not by display name alone. | P1 | FRS-BB-001 |
| URS-BB-002 | Staff can see current ABO/Rh, historical types, antibodies (including currently undetectable), and special requirements on the patient record. | P0 | FRS-BB-002 |
| URS-BB-003 | Staff can accession a specimen with collection metadata and computed validity. | P1 | FRS-BB-010 |
| URS-BB-004 | Staff can enter, verify, and amend immunohematology results without destroying prior released values. | P0 | FRS-BB-020, FRS-BB-099, FRS-BB-101 |
| URS-BB-047 | Staff can distinguish manual, instrument, interface, and calculated result sources, and instrument/interface values wait for verification. | P3 | FRS-BB-079, FRS-BB-089, FRS-BB-124, FRS-BB-158, FRS-BB-159 |
| URS-BB-046 | Staff can invalidate a result with a reason without destroying the original row. | P0 | FRS-BB-077 |
| URS-BB-005 | Staff can evaluate compatibility with an explainable rule outcome (rule ID + reason). | P0 | FRS-BB-030 |
| URS-BB-006 | Staff can reserve, crossmatch, and issue a unit only when safety checks pass, or via a controlled emergency-release path. | P0 | FRS-BB-031, FRS-BB-040 |
| URS-BB-007 | Two users cannot reserve or issue the same unit. | P0 | FRS-BB-041 |
| URS-BB-008 | Autologous and directed units can be issued only to the designated recipient. | P0 | FRS-BB-032 |
| URS-BB-009 | Electronic (computer) XM is available only when configured prerequisites hold. | P0 | FRS-BB-033, FRS-BB-183 |
| URS-BB-010 | Inventory states and modifications remain historically traceable. | P3 | FRS-BB-050 |
| URS-BB-011 | Clinical and configuration changes are auditable (who/what/when/where/old/new/why). | P4 | FRS-BB-060, FRS-BB-078, FRS-BB-085, FRS-BB-087, FRS-BB-089, FRS-BB-093, FRS-BB-095, FRS-BB-104, FRS-BB-106, FRS-BB-109, FRS-BB-111, FRS-BB-114, FRS-BB-116, FRS-BB-119, FRS-BB-121, FRS-BB-126, FRS-BB-129, FRS-BB-131, FRS-BB-134, FRS-BB-136, FRS-BB-139, FRS-BB-141, FRS-BB-144, FRS-BB-146, FRS-BB-148, FRS-BB-149, FRS-BB-150, FRS-BB-151, FRS-BB-152, FRS-BB-153, FRS-BB-154, FRS-BB-155, FRS-BB-156, FRS-BB-157, FRS-BB-160, FRS-BB-161, FRS-BB-162, FRS-BB-163, FRS-BB-165, FRS-BB-166, FRS-BB-167, FRS-BB-168, FRS-BB-172, FRS-BB-173, FRS-BB-174, FRS-BB-175, FRS-BB-176, FRS-BB-177, FRS-BB-178, FRS-BB-179, FRS-BB-180, FRS-BB-181, FRS-BB-182 |
| URS-BB-012 | Administrators can configure tests, products, rules, and facility policies with versioning. | P5 | FRS-BB-070 |
| URS-BB-013 | Interfaces preserve raw messages and do not silently discard errors. | P8 | FRS-BB-080 |
| URS-BB-014 | The facility can operate and recover from downtime without losing traceability. | P5 | FRS-BB-090, FRS-BB-190 |
| URS-BB-015 | A merged (losing) patient record cannot be used for testing, allocation, or issue. Work continues on the surviving record. | P1 | FRS-BB-003 |
| URS-BB-017 | Authorized staff can merge a duplicate patient into the surviving record without deleting history. | P1 | FRS-BB-003 |
| URS-BB-016 | A result cannot be verified from an expired or rejected specimen. | P0 | FRS-BB-010 |
| URS-BB-018 | A unit that requires ABO/Rh retype is not Available until a matching retype is recorded. The retype is the second confirmation of the supplier type; a second reviewer is not required. | P0 | FRS-BB-051, FRS-BB-106, FRS-BB-126 |
| URS-BB-019 | Manually setting the current ABO/Rh (not from a verified result) is limited to authorized staff. | P0 | FRS-BB-021 |
| URS-BB-020 | The user who entered a patient ABO/Rh cannot verify it. Current type is established only after a second user verifies. | P0 | FRS-BB-022 |
| URS-BB-021 | Changing special transfusion requirements (irradiated, CMV-neg, antigen-negative, …) is limited to authorized immuno staff. | P0 | FRS-BB-023 |
| URS-BB-022 | A donor lookback recall must actually recall in-date components, including reserved or crossmatched units, or fail closed. | P0 | FRS-BB-024, FRS-BB-165 |
| URS-BB-023 | Releasing a unit from quality quarantine to Available is limited to staff with inventory.release. | P0 | FRS-BB-052 |
| URS-BB-024 | Converting an unused directed unit to allogeneic inventory is limited to staff with inventory.release. | P0 | FRS-BB-053, FRS-BB-136 |
| URS-BB-025 | Releasing a unit from operational hold to Available is limited to staff with inventory.release. | P0 | FRS-BB-054 |
| URS-BB-026 | Verifying a test result is limited to staff with result.verify. Recording a unit ABO/Rh retype is limited to staff with result.enter and confirms the unit without a second reviewer. | P0 | FRS-BB-055 |
| URS-BB-027 | Allocating a unit to a patient is limited to staff with compatibility.allocate. Recording a crossmatch is limited to staff with compatibility.crossmatch. | P0 | FRS-BB-056 |
| URS-BB-028 | Issuing a unit is limited to staff with issue.create. Emergency/MTP still also requires issue.emergency-release. | P0 | FRS-BB-057 |
| URS-BB-029 | Entering a result or unit ABO/Rh retype is limited to staff with result.enter. Correcting a verified result is limited to staff with result.correct. | P0 | FRS-BB-058 |
| URS-BB-030 | Accessioning a specimen is limited to staff with specimen.accession. Editing collection metadata requires specimen.edit. Rejecting a specimen requires specimen.reject. | P1 | FRS-BB-059 |
| URS-BB-031 | Updating patient name, date of birth, sex, status, or pregnancy history is limited to staff with patient.write. | P1 | FRS-BB-061, FRS-BB-153 |
| URS-BB-032 | Dividing, pooling, or applying a product modification is limited to staff with inventory.modify. | P0 | FRS-BB-062 |
| URS-BB-033 | Correcting a unit DIN, product code, ABO/Rh code, or related ISBT identity field is limited to staff with inventory.correct-identity. | P1 | FRS-BB-063 |
| URS-BB-034 | Releasing a reserved unit back to Available is limited to staff with compatibility.allocate. | P0 | FRS-BB-064 |
| URS-BB-035 | Receiving an ISBT unit by scan-session complete or manual entry is limited to staff with inventory.receive. | P0 | FRS-BB-065 |
| URS-BB-036 | Updating a transfusion-reaction investigation, including fatality CBER timestamps, is limited to staff with reaction.investigate. | P0 | FRS-BB-066, FRS-BB-163 |
| URS-BB-037 | Receiving a unit by walk-in, expected-arrival confirmation, or normalized component intake is limited to staff with inventory.receive. | P0 | FRS-BB-067 |
| URS-BB-038 | Returning an issued unit to inventory is limited to staff with issue.return. | P0 | FRS-BB-068 |
| URS-BB-039 | Documenting a transfusion is limited to staff with transfusion.document. | P0 | FRS-BB-069 |
| URS-BB-040 | Recording ward receipt of an issued unit is limited to staff with transfusion.document. | P0 | FRS-BB-071, FRS-BB-134 |
| URS-BB-041 | Discarding a unit is limited to staff with inventory.discard. | P0 | FRS-BB-072 |
| URS-BB-042 | Transferring a unit between storage locations is limited to staff with inventory.transfer. | P1 | FRS-BB-073 |
| URS-BB-043 | Recalling a unit from inventory (not via lookback DIN recall) is limited to staff with inventory.recall. | P0 | FRS-BB-074 |
| URS-BB-044 | Creating or closing a quality-system deviation is limited to staff with deviation.manage. | P4 | FRS-BB-075, FRS-BB-162 |
| URS-BB-045 | Creating a patient record is limited to staff with patient.write. | P1 | FRS-BB-076, FRS-BB-156 |
| URS-BB-046 | Saving a unit antigen or antibody attribute used at compatibility is limited to staff with inventory.receive. | P2 | FRS-BB-077 |
| URS-BB-048 | Returning a unit to the supplier is limited to staff with inventory.receive. | P3 | FRS-BB-081 |
| URS-BB-049 | Staff can receive instrument/LIS results by inbound ORU without those values becoming verified or overwriting a released result. | P0 | FRS-BB-082 |
| URS-BB-050 | Locating a missing unit or inspecting a damaged unit into quality quarantine is limited to staff with inventory.release. | P3 | FRS-BB-083 |
| URS-BB-051 | Recording or cancelling an expected inbound packing-list unit is limited to staff with inventory.receive. | P3 | FRS-BB-084 |
| URS-BB-052 | Staff can filter the audit trail by named clinical event (specimen, order, assignment, crossmatch, emergency release, transfusion, user/role), not only generic Create/Update. | P4 | FRS-BB-085 |
| URS-BB-053 | Recording a lookback recipient-notification attempt is limited to staff with lookback.manage. | P4 | FRS-BB-086, FRS-BB-165 |
| URS-BB-054 | Staff can search the audit trail by named event type, user, entity, and time window, and can see the recorded old and new values. | P4 | FRS-BB-087 |
| URS-BB-055 | Printing a specimen, compatibility, or component label is limited to staff with print.label. Reprinting a stored job is limited to staff with print.reprint. | P1 | FRS-BB-088, FRS-BB-160 |
| URS-BB-056 | Staff can see when a result was calculated from panel or catalog interpretation logic, and can find test-catalog create/update/clone as TestChange rather than generic Create/Update. | P3 | FRS-BB-089, FRS-BB-158 |
| URS-BB-057 | Updating or cancelling an order, or linking a specimen to an order, is limited to staff with patient.write. | P1 | FRS-BB-091 |
| URS-BB-058 | Creating or updating a visit from the workspace is limited to staff with patient.write. | P1 | FRS-BB-092, FRS-BB-157 |
| URS-BB-059 | Staff can find manual ABO/Rh overrides and antibody add/deactivate as named Override and Antibody audit events, not only generic Update. | P0 | FRS-BB-093 |
| URS-BB-060 | Placing a unit in quarantine or on hold, or marking it missing or damaged, is limited to staff with inventory.release. | P3 | FRS-BB-094 |
| URS-BB-061 | Staff can find antigen-phenotype changes and result-triggered reflex order lines as named Antibody and OrderChange events, including the prior phenotype when a profile is updated. | P0 | FRS-BB-095 |
| URS-BB-062 | Running the inventory expiration sweep is limited to staff with inventory.discard. | P3 | FRS-BB-096 |
| URS-BB-063 | Staff can record antibody-identification panel reactions, review assistance, interpret, and obtain supervisor review before identified antibodies post to history. Assistance must not silently replace technologist judgment. | P0 | FRS-BB-097, FRS-BB-161 |
| URS-BB-064 | Merging a duplicate patient into a survivor from the workspace is limited to staff with patient.merge. | P1 | FRS-BB-098 |
| URS-BB-065 | Staff can see retained prior result versions (original value, status, source, reason, who, when) on the patient result panel, and an invalidated correction is not shown as the current result. | P0 | FRS-BB-099 |
| URS-BB-066 | Creating an order from the workspace is limited to staff with patient.write. | P1 | FRS-BB-100 |
| URS-BB-067 | Staff can see retained prior released result versions on the patient Test History tab, not only the current verified row. | P0 | FRS-BB-101, FRS-BB-619 |
| URS-BB-068 | Creating or updating a directory user, assigning roles, or creating or updating a role catalog entry is limited to staff with admin.users.manage or admin.roles.manage. | P6 | FRS-BB-102, FRS-BB-139 |
| URS-BB-069 | Documenting a transfusion through the interface service (not inbound BPAM) is limited to staff with transfusion.document. | P0 | FRS-BB-103 |
| URS-BB-070 | Staff can find create/update of subtest, blood-attribute, and reflex-rule catalogs as TestChange, because those definitions change calculated results, antibody/antigen history, and reflex-added tests. | P3 | FRS-BB-104 |
| URS-BB-071 | Starting an ISBT scan session or adding a scan line is limited to staff with inventory.receive. | P3 | FRS-BB-105 |
| URS-BB-072 | Staff can find unit ABO/Rh retype record and the resulting Available/Quarantine change as named Result, Verify, and ProductStatus events from the same action. | P0 | FRS-BB-106 |
| URS-BB-073 | Activating, deactivating, locking, unlocking, or requesting a password reset for a directory user is limited to staff with admin.users.manage. | P6 | FRS-BB-107 |
| URS-BB-074 | Creating, updating, activating, deactivating, or cloning a test definition is limited to staff with admin.tests.manage. | P2 | FRS-BB-108 |
| URS-BB-075 | Staff can find exception-definition create/update as Configure (override eligibility at result verify) and phase-definition create/update as TestChange (result-entry phases). | P3 | FRS-BB-109 |
| URS-BB-076 | Creating or updating a blood-attribute definition is limited to staff with admin.config.edit. Activating or deactivating one is limited to staff with admin.config.activate. | P2 | FRS-BB-110 |
| URS-BB-077 | Staff can find order/test rule-definition create/update as Configure and test-grouper create/update as TestChange. | P3 | FRS-BB-111 |
| URS-BB-078 | Creating or updating a reflex rule is limited to staff with admin.tests.manage. Activating or deactivating one is limited to staff with admin.config.activate. | P2 | FRS-BB-112 |
| URS-BB-079 | Creating or updating a subtest definition is limited to staff with admin.tests.manage. Activating or deactivating one is limited to staff with admin.config.activate. | P2 | FRS-BB-113 |
| URS-BB-080 | Staff can find specimen-type create/update as TestChange, because excluded tests change which results can be entered on that specimen. | P3 | FRS-BB-114 |
| URS-BB-081 | Creating or updating a test grouper is limited to staff with admin.tests.manage. Activating or deactivating one is limited to staff with admin.config.activate. | P2 | FRS-BB-115 |
| URS-BB-082 | Staff can find HL7 endpoint create/update as Interface, including the inbound results (ORU) endpoint that feeds result entry. | P3 | FRS-BB-116 |
| URS-BB-083 | Creating or updating an order or test rule is limited to staff with admin.tests.manage. Activating or deactivating one is limited to staff with admin.config.activate. | P2 | FRS-BB-117 |
| URS-BB-084 | Creating or updating a phase definition is limited to staff with admin.tests.manage. Activating or deactivating one is limited to staff with admin.config.activate. | P2 | FRS-BB-118 |
| URS-BB-085 | Staff can find compatibility-table version and rule create/update as Configure, because those rules use verified results at issue. | P3 | FRS-BB-119 |
| URS-BB-086 | Creating or updating an exception definition is limited to staff with admin.config.edit. Activating or deactivating one is limited to staff with admin.config.activate. | P2 | FRS-BB-120 |
| URS-BB-087 | Staff can find special-requirement add as Antibody (with entity id, old/new, reason) and deactivate as Deactivate. | P1 | FRS-BB-121 |
| URS-BB-088 | Creating or updating a specimen-type definition is limited to staff with admin.config.edit. Activating or deactivating one is limited to staff with admin.config.activate. | P2 | FRS-BB-122 |
| URS-BB-089 | Creating or updating a product definition is limited to staff with admin.products.manage. Activating or deactivating one is limited to staff with admin.config.activate. | P2 | FRS-BB-123 |
| URS-BB-090 | Staff can see the current result source on the test worklist and the patient Tests tab, including instrument values waiting for verification. | P3 | FRS-BB-124, FRS-BB-158, FRS-BB-159 |
| URS-BB-091 | Creating or updating a modification rule is limited to staff with admin.modification-rules.manage. Activating or deactivating one is limited to staff with admin.config.activate. | P2 | FRS-BB-125, FRS-BB-131 |
| URS-BB-092 | Staff can find product-definition create/update as Configure, because those flags decide whether a unit needs ABO/Rh retype or crossmatch before results release it. | P3 | FRS-BB-126 |
| URS-BB-093 | Creating or updating an expiration modification code is limited to staff with admin.modification-rules.manage. Activating or deactivating one is limited to staff with admin.config.activate. | P2 | FRS-BB-127, FRS-BB-129 |
| URS-BB-094 | Creating, updating, enabling, or disabling an HL7 endpoint is limited to staff with admin.hl7.manage. | P3 | FRS-BB-128 |
| URS-BB-095 | Staff can find expiration-modification-code create/update as Configure, because those offsets decide how long a modified unit remains usable. | P3 | FRS-BB-129 |
| URS-BB-096 | Replacing HL7 value translations is limited to staff with admin.hl7.manage. | P3 | FRS-BB-130, FRS-BB-155 |
| URS-BB-097 | Staff can find modification-rule create/update as Configure, because those paths decide which source product, modification type, target product, and expiration offset are allowed. | P3 | FRS-BB-131 |
| URS-BB-098 | Creating or updating a charge code is limited to staff with admin.config.edit. Activating or deactivating one is limited to staff with admin.config.activate. | P7 | FRS-BB-132, FRS-BB-146 |
| URS-BB-099 | Creating or updating a charge rule is limited to staff with admin.config.edit. Activating or deactivating one is limited to staff with admin.config.activate. | P7 | FRS-BB-133, FRS-BB-148 |
| URS-BB-100 | Staff can find ward receipt of an issued unit as Transfusion, because that acknowledgment unblocks transfusion documentation. | P1 | FRS-BB-134 |
| URS-BB-101 | Creating or updating a product billing row is limited to staff with admin.config.edit. Activating or deactivating one is limited to staff with admin.config.activate. | P7 | FRS-BB-135, FRS-BB-149 |
| URS-BB-102 | Staff can find directed-to-allogeneic conversion as ProductStatus, because that change clears the reserved patient so the unit can be issued to someone else. | P1 | FRS-BB-136 |
| URS-BB-103 | Creating or updating a test/service billing row is limited to staff with admin.config.edit. Activating or deactivating one is limited to staff with admin.config.activate. | P7 | FRS-BB-137, FRS-BB-150 |
| URS-BB-104 | Creating or updating an ordering provider is limited to staff with admin.config.edit. Activating or deactivating one is limited to staff with admin.config.activate. | P7 | FRS-BB-138, FRS-BB-151 |
| URS-BB-105 | Staff can find directory user create/update and role create as UserRole, because those changes decide who can enter, verify, or issue. | P3 | FRS-BB-139 |
| URS-BB-106 | Creating or updating an ordering location is limited to staff with admin.config.edit. Activating or deactivating one is limited to staff with admin.config.activate. | P7 | FRS-BB-140, FRS-BB-152 |
| URS-BB-107 | Staff can find antibody panel-lot create as TestChange, because those cells and antigens decide what an identification workup can result. | P3 | FRS-BB-141 |
| URS-BB-108 | Reviewing a captured charge is limited to staff with billing.review. Cancelling is limited to staff with billing.cancel. Exporting is limited to staff with billing.export. | P7 | FRS-BB-142, FRS-BB-154 |
| URS-BB-109 | Creating or updating an inventory location is limited to staff with admin.config.edit. Activating or deactivating one is limited to staff with admin.config.activate. | P7 | FRS-BB-143, FRS-BB-144 |
| URS-BB-110 | Staff can find inventory-location create/update as Configure, because those flags decide where a unit can be stored or issued. | P3 | FRS-BB-144 |
| URS-BB-111 | Updating a facility policy is limited to staff with admin.config.edit. | P2 | FRS-BB-145 |
| URS-BB-112 | Staff can find charge-code create/update as Configure, because those codes bill after a verified result or issue. | P3 | FRS-BB-146 |
| URS-BB-113 | Finding units by DIN or tracing a recipient on lookback is limited to staff with lookback.manage. | P1 | FRS-BB-147 |
| URS-BB-114 | Staff can find charge-rule create/update as Configure, because those triggers decide which codes bill after a verified result or issue. | P3 | FRS-BB-148 |
| URS-BB-115 | Staff can find product-billing create/update as Configure, because those rows decide which ISBT product bills after issue. | P3 | FRS-BB-149 |
| URS-BB-116 | Staff can find test/service-billing create/update as Configure, because those rows decide which verified test bills after release. | P3 | FRS-BB-150 |
| URS-BB-117 | Staff can find ordering-provider create/update as Configure, because those names appear on orders that later have results. | P3 | FRS-BB-151 |
| URS-BB-118 | Staff can find ordering-location create/update as Configure, because those wards can be named on an order. | P3 | FRS-BB-152 |
| URS-BB-119 | Staff can find patient demographic update as PatientAccess, because name, date of birth, sex, status, and pregnancy change who results attach to and which specimen window applies. Chart-open stays PatientAccess with a different reason. | P1 | FRS-BB-153 |
| URS-BB-120 | Staff can find charge review and cancel as Billing, and charge export as Export, because those actions follow a verified result or issue. Capture stays interceptor Create. | P3 | FRS-BB-154 |
| URS-BB-121 | Staff can find HL7 value-translation replace as Interface, because those maps decide how inbound result values become internal codes. | P3 | FRS-BB-155 |
| URS-BB-122 | Staff can find patient create as PatientAccess, because that identity is what later results attach to. Chart-open and demographic update stay PatientAccess with different reasons. ADT inbound still bypasses PatientService. | P1 | FRS-BB-156 |
| URS-BB-123 | Staff can find workspace visit create/update as PatientAccess, because those visits are the context for orders and specimens that later have results. ADT visit upsert stays ungated and interceptor-only. | P1 | FRS-BB-157 |
| URS-BB-124 | Staff can see on the worklist and specimen result forms when panel entry will be stored as Calculated rather than a typed Manual ABO/Rh. | P3 | FRS-BB-158 |
| URS-BB-125 | Staff can see on the specimen typed-entry form that a test-code and value without a panel are stored as Manual. | P3 | FRS-BB-159 |
| URS-BB-126 | Staff can find first specimen, compatibility, and component label prints as Print, because those labels identify the specimen or unit used at result entry and issue. Reprint stays Reprint. | P3 | FRS-BB-160 |
| URS-BB-127 | Staff can find antibody-identification workup open, link, lot-attach, assist, interpret, void, and stale-panel as Antibody, not mixed with test Result entry. Supervisor accept and complete stay Verify. Posted Identified findings stay Antibody on history. | P0 | FRS-BB-161 |
| URS-BB-128 | Staff can find deviation create and status update as Deviation with the row id, because a result-context deviation must be findable apart from interceptor Create/Update. | P4 | FRS-BB-162 |
| URS-BB-129 | Staff can find reaction-investigation open, workup update (repeat ABO/Rh, DAT, elution), CBER notification, and written-report timestamps as ReactionInvestigation with the row id and old/new. Opening from a suspected transfusion stays automatic. | P0 | FRS-BB-163 |
| URS-BB-130 | Staff can see the stored result source after verify, ABO/Rh-override verify, correct, submit-for-verification, and invalidate on the specimen card, not only after enter/save. | P3 | FRS-BB-164 |
| URS-BB-131 | Staff can find DIN lookback recall as Lookback on a unit id, and recipient-notification attempts as Lookback on the notification row with old/new, because those actions follow issued/transfused units that had results. Search and traceback stay Lookback. | P1 | FRS-BB-165 |
| URS-BB-132 | Staff can see on `/audit` whether a submitted-for-verification or invalidated result was Manual, Instrument, Interface, or Calculated. Verify and correct already stored source. | P0 | FRS-BB-166 |
| URS-BB-133 | Staff can see on `/audit` the stored source on verify old/new and on re-entry after invalidation old/new, including when the replacement arrives from Interface. | P0 | FRS-BB-167 |
| URS-BB-134 | Staff can see on `/audit` the interpreted ABO/Rh of a unit retype on record (Result and Verify), because that type is used at later compatibility and issue. | P0 | FRS-BB-168 |
| URS-BB-135 | Staff can see the interpreted ABO/Rh after recording a unit retype, not only a generic saved message. | P3 | FRS-BB-169 |
| URS-BB-136 | Staff can see the crossmatch method and Compatible or Incompatible result after recording a crossmatch, not only the row id. | P3 | FRS-BB-170 |
| URS-BB-137 | Staff can see the crossmatch method and Compatible or Incompatible result after saving a worklist XM, not only Manual/Calculated source. | P3 | FRS-BB-171 |
| URS-BB-138 | Staff can see on `/audit` the identity-correction row id on a unit DIN, product-code, or ABO/Rh identity Correct event, not only the field old/new. | P1 | FRS-BB-172 |
| URS-BB-139 | Staff can see on `/audit` the antibody-history row id when a verified ABID result posts Identified antibodies, not the patient id as the AntibodyHistory entity id. | P0 | FRS-BB-173 |
| URS-BB-140 | Staff can see on `/audit` the antibody-history row id when a completed reviewed workup posts Identified antibodies, not the patient id as the AntibodyHistory entity id. | P0 | FRS-BB-174 |
| URS-BB-141 | Staff can find a verified-result test-rule match (add/cancel/warn) as OrderChange on the order, not as catalog Configure. | P3 | FRS-BB-175 |
| URS-BB-142 | Staff can find an order-level rule match at create/update as OrderChange on the order, not only the execution log. | P3 | FRS-BB-176 |
| URS-BB-143 | Staff can see on `/audit` the added order-line id when a catalog reflex fires from a verified result, not the order id as the OrderLine entity id. | P0 | FRS-BB-177 |
| URS-BB-144 | Staff can see on `/audit` the unit number and DIN on an allocation Assignment event, not only allocation id and status. | P1 | FRS-BB-178 |
| URS-BB-145 | Staff can see on `/audit` the unit number and DIN on a ward-receipt Transfusion event, not only the issue id and receiver. | P1 | FRS-BB-179 |
| URS-BB-146 | Staff can see on `/audit` the unit number and DIN on a standard or emergency Issue event, not only the unit id and issue type. | P1 | FRS-BB-180 |
| URS-BB-147 | Privileged actions (emergency release, override, patient merge, result correction) cannot be performed by sending another user's name in a request header. Interactive callers must present a server-issued session. | P0 | FRS-BB-181 |
| URS-BB-148 | After a directory role or role-permission change, the operator must sign in again before the UI treats the old privilege set as current. | P6 | FRS-BB-182 |
| URS-BB-149 | An electronic crossmatch cannot be recorded after another operator posts antibody history, even if the eligibility board was still green when the first operator opened the form. | P0 | FRS-BB-183 |
| URS-BB-150 | An investigator can detect that an audit row was altered or removed after it was written. The system does not purge audit or clinical records. | P4 | FRS-BB-184 |
| URS-BB-151 | Documenting a transfusion requires the same two independent patient identifiers as issue. A checkbox or self-asserted "positive patient identification" is not accepted. | P1 | FRS-BB-185 |
| URS-BB-152 | An administrator can replace placeholder ISBT product and ABO/RhD lookup rows with a facility-supplied licensed extract. The system does not invent ICCBBA codes. | P1 | FRS-BB-186 |
| URS-BB-153 | Interactive HTTP HL7 inbound is limited to signed-in staff with hl7.manage. MLLP and file-drop inbound trust the network or drop-folder ACLs; the system does not invent an interface secret. | P6 | FRS-BB-187 |
| URS-BB-154 | Browser clients cannot frame the application, sniff MIME types, or use a Production wildcard CORS policy. Session tokens stay off cookies. | P6 | FRS-BB-188 |
| URS-BB-155 | Validation evidence for recent safety slices can be cited by a stable TEST-BB-* identifier. Living design docs are not labeled as an unimplemented Phase 0 draft. | P5 | FRS-BB-189 |
| URS-BB-156 | After downtime, authorized staff can see a read-only snapshot of unresolved interface errors, pending outbound HL7, open issues, pending retrospective crossmatches, and audit-chain status. The system does not invent paper OCR or multi-site failover. | P5 | FRS-BB-190 |
| URS-BB-157 | Core issue-gate, merged-patient, electronic-XM, and lookback evidence can be cited by a stable TEST-BB-* identifier, and those catalog rows still point at source files. | P5 | FRS-BB-191 |
| URS-BB-158 | Uniqueness, merge, unit-retype, emergency-issue privilege, and immuno-privilege evidence can be cited by a stable TEST-BB-* identifier. | P5 | FRS-BB-192 |
| URS-BB-159 | When a facility has exported ICCBBA extract files, an administrator can import them from a drop folder or by upload. The system does not invent ICCBBA codes and does not parse licensed Access or Excel databases. | P1 | FRS-BB-193 |
| URS-BB-160 | Administrators can define default crossmatch tests for negative and positive antibody history, and the minimum negative-screen visits, specimens, and tests required for electronic XM. Those tests attach to product orders after the current antibody screen; electronic XM is auto-added and resulted when an eligible patient with a current type and screen has units selected. Downgrading complex to simple XM requires a permanent exception. | P1 | FRS-BB-194 |
| URS-BB-161 | Technologists can see current ABO/Rh, antibody history, and specimen expiration on the pending test worklist and identify the compatibility-testing patient by MRN and name rather than an internal id. | P1 | FRS-BB-195 |
| URS-BB-162 | Technologists can confirm expected inbound arrival from the packing-list worklist using the same visual, temperature, and second-verifier checks as walk-in receive, without opening the unit Manage drawer first. | P1 | FRS-BB-196 |
| URS-BB-163 | Technologists can identify in-transit and retrospective-crossmatch units by unit number, see current ABO/Rh, antibody history, and specimen expiration on those boards, receive a cooler unit from the in-transit row, and select the issue recipient by MRN and name rather than an internal id. | P1 | FRS-BB-197 |
| URS-BB-164 | Technologists can identify a transfusion-reaction investigation by patient name, MRN, and unit number, see current ABO/Rh, antibody history, workup completeness, and remainder-hold status on the board, and open the workup from a suspected-transfusion document or the patient product history without searching raw ids. | P1 | FRS-BB-198 |
| URS-BB-165 | Interface staff can identify an unresolved HL7 mapping error by message control id and type, replay that message from the error queue, and see the work item clear when replay is accepted. | P1 | FRS-BB-199 |
| URS-BB-166 | After a good inbound ORU posts to an accepted specimen, technologists can verify the interface value from the test worklist without re-keying it. | P1 | FRS-BB-200 |
| URS-BB-167 | After a verified test, issued unit, or completed transfusion, billing staff can identify the pending charge by patient name, MRN, test or unit, and queued DFT control id without a second manual capture. | P1 | FRS-BB-201 |
| URS-BB-168 | Technologists can see electronic-crossmatch eligibility and an open antibody-identification workup on the pending test worklist without opening the patient chart. | P2 | FRS-BB-202 |
| URS-BB-169 | Technologists can identify a quality-quarantine unit by product and see a labeled-versus-interpreted ABO/Rh retype mismatch on the quarantine board, then release from that row with the existing second-verifier gate. | P1 | FRS-BB-203 |
| URS-BB-170 | Technologists can identify an outstanding issued unit by unit number and patient after ward receipt, then return or document transfusion from that row instead of a raw issue id. | P1 | FRS-BB-204 |
| URS-BB-171 | When a transfusion reaction is suspected, technologists can see the labeled unit ABO/Rh for the clerical check and the remainder is held in quality quarantine even if the transfusion completed. | P1 | FRS-BB-205 |
| URS-BB-172 | Interface staff can identify an HL7 mapping error or message-log row by patient MRN and name without opening the raw payload. | P1 | FRS-BB-206 |
| URS-BB-173 | After a good inbound RAS documents an issued unit, technologists can see that transfusion on the patient product history without re-keying it on Issuing. | P1 | FRS-BB-207 |
| URS-BB-174 | After a charge is captured, billing staff can review it and then export it from the same queue, including a transfusion documented by inbound RAS, without a second capture. | P1 | FRS-BB-208 |
| URS-BB-175 | Technologists can see a posted interface or instrument value on the pending test worklist and the patient Tests tab, and Verify that row without re-keying. The ABO enterer is not offered self-verify. | P1 | FRS-BB-209 |
| URS-BB-176 | Technologists can identify a missing, damaged, or operational-hold unit by product and ABO/Rh on the inventory boards, then locate, inspect, or release hold from that row without opening Manage. | P1 | FRS-BB-210 |
| URS-BB-177 | After an emergency or MTP issue, technologists can open Record crossmatch from the retrospective board with the patient, released unit, and specimen already identified. | P2 | FRS-BB-211 |
| URS-BB-178 | Investigators can see when labeled unit ABO/Rh is incompatible with the current patient type on the reaction board, along with whether the issue was emergency or uncrossmatched. | P0 | FRS-BB-212 |
| URS-BB-179 | Interface staff can identify an HL7 error by direction and placer/test/unit when present, and recover from that row with Replay (inbound) or Send (outbound). | P1 | FRS-BB-213 |
| URS-BB-180 | After a good inbound ORU, technologists can see the posted interface value on the patient Orders tab and Verify it without re-keying. | P1 | FRS-BB-214 |
| URS-BB-181 | After verify, issue, or completed transfusion, billing staff see exactly one pending charge for that clinical event when a catalog mapping exists. | P1 | FRS-BB-215 |
| URS-BB-182 | Technologists can see on the pending test worklist when an entered ABO/Rh disagrees with the current historical type before they attempt verify. | P1 | FRS-BB-216 |
| URS-BB-183 | After receive, technologists can record the front-type ABO/Rh retype from the inventory page without opening the test worklist or the unit Manage drawer. | P1 | FRS-BB-217 |
| URS-BB-184 | After a unit is reserved, technologists can identify it on the issuing page by patient and unit number and open Issue with those identities already set. | P1 | FRS-BB-218 |
| URS-BB-185 | Investigators can see when a recorded reaction-workup repeat ABO/Rh disagrees with the current patient type or the labeled unit type without that mismatch blocking close. | P1 | FRS-BB-219 |
| URS-BB-186 | Interface staff can identify a logged HL7 message by placer order, test, or unit number when those fields are present, without opening the raw payload. | P1 | FRS-BB-220 |
| URS-BB-187 | After a good inbound RAS, staff can see the loaded transfusion volume, location, and transfusionist on the patient product-history chart without opening Issuing or the raw message. | P1 | FRS-BB-221 |
| URS-BB-188 | An administrator can open a licensed ICCBBA extract import dialog from ISBT Product Codes without replacing placeholders until a real extract is imported. | P1 | FRS-BB-222 |
| URS-BB-189 | Electronic (computer) XM stays off until an administrator enables it in Facility Policy. | P0 | FRS-BB-223 |
| URS-BB-190 | A blood attribute posted from a verified result stays on the patient chart unless a user with override privilege changes it. | P0 | FRS-BB-224 |
| URS-BB-191 | Small labs can leave second-verifier policies off in Facility Policy. | P1 | FRS-BB-225 |
| URS-BB-192 | Staff can attach a modification action (irradiate, wash, thaw, volume reduce, leukoreduce) to a normal product order instead of writing the request as a comment. | P0 | FRS-BB-226 |
| URS-BB-193 | After the reserved unit is modified for that action, staff can issue the modified unit from the same order without a separate quarantine-release step. | P0 | FRS-BB-227, FRS-BB-229 |
| URS-BB-194 | Completing a modification action captures the matching action charge and queues a DFT without a second product-issue charge for the action itself. | P0 | FRS-BB-228 |
| URS-BB-195 | Staff can run prebuilt operational reports and export them to PDF or Excel, and designers can add a visual or SQL report. The starter list is for facility review and is not claimed as a regulatory submission. | P7 | FRS-BB-230 |
| URS-BB-196 | Staff can see an untested or not-antigen-negative red cell on the allocate list, and only a user who meets the exception security level can reserve it after recording a reason. | P0 | FRS-BB-231 |
| URS-BB-197 | When an unused unit is returned, its unexported issue charge comes off the review queue with the return. An already exported issue charge stays, and the return says so. | P3 | FRS-BB-232 |
| URS-BB-198 | Saving a reaction workup still records clerical and other findings when the unit cannot be moved into remainder quarantine, and the board says the remainder cannot be held. | P2 | FRS-BB-233 |
| URS-BB-199 | Recalling a DIN puts each issued or transfused component on the notification worklist once, including a unit that left the bank before transfusion was recorded. | P1 | FRS-BB-234 |
| URS-BB-200 | When an interface has replay turned off, staff cannot reapply that interface's stored messages from the HL7 log or error queue. | P1 | FRS-BB-235 |
| URS-BB-201 | An inbound result that names an accepted specimen accession can post on that order without a separate link step. A specimen for another patient is not linked. | P1 | FRS-BB-236 |
| URS-BB-202 | When a verified result is invalidated, its unexported test charge comes off the review queue with the invalidation. An already exported test charge stays, and the invalidation says so. | P3 | FRS-BB-237 |
| URS-BB-203 | Staff who verify a posted ABO/Rh that disagrees with history can record the existing discrepancy override from the worklist or the order, without re-keying the result. | P0 | FRS-BB-238 |
| URS-BB-204 | Staff who refuse a packing-list unit at arrival can return it to the supplier from the expected-inbound row, without opening the unit. | P1 | FRS-BB-239 |
| URS-BB-205 | Staff see which reserved red cells cannot be issued routinely because a second ABO/Rh is missing, and can enter that type or start an emergency release. | P0 | FRS-BB-240 |
| URS-BB-206 | Staff still see a fatality investigation after it is closed until CBER notification and the written report are both recorded. | P1 | FRS-BB-241 |
| URS-BB-207 | Staff see recipient lookback calls that are still due without searching the DIN again. | P1 | FRS-BB-242 |
| URS-BB-208 | Staff can clear an HL7 error after handling it by hand, including when replay is turned off. | P1 | FRS-BB-243 |
| URS-BB-209 | Staff see a STAT, ASAP, timed, or pre-op order from the interface at that priority, so the chart and worklist do not treat it as routine. | P1 | FRS-BB-244 |
| URS-BB-210 | Staff reviewing a completed-action charge can see which action and unit it is for, and open that patient's orders. | P1 | FRS-BB-245 |
| URS-BB-211 | Staff see a Stat, Urgent, emergency-release, or massive-transfusion test above newer routine work on the pending worklist and the patient Tests tab. | P1 | FRS-BB-246 |
| URS-BB-212 | Staff can discard a unit that is about to expire from the near-expiry row, without opening the unit. | P1 | FRS-BB-247 |
| URS-BB-213 | Staff returning an issued unit from the issue desk record temperature, seal, and appearance, and cannot put a failed inspection back into available stock. | P0 | FRS-BB-248 |
| URS-BB-214 | Staff cannot choose Close on a reaction investigation until the clerical check, visual inspection, and DAT are recorded. | P0 | FRS-BB-249 |
| URS-BB-215 | Staff cannot complete a lookback call without the physician of record, or mark it not applicable without a note. | P1 | FRS-BB-250 |
| URS-BB-216 | Staff cannot send an outbound HL7 message again after it has used the interface retry limit. | P1 | FRS-BB-251 |
| URS-BB-217 | A later ADT that omits name, date of birth, or sex does not clear those values on the chart. | P1 | FRS-BB-252 |
| URS-BB-218 | Cancelling a charge before its DFT is sent does not leave that message available to send. | P1 | FRS-BB-253 |
| URS-BB-219 | Staff are not offered Verify on a posted result when the specimen cannot be used. | P1 | FRS-BB-254 |
| URS-BB-220 | A matching retype on an outdated unit does not put that unit into available stock. | P1 | FRS-BB-255 |
| URS-BB-221 | Staff are not offered issue of a reserved unit when the current specimen is missing or expired. | P1 | FRS-BB-256 |
| URS-BB-222 | Staff record a fatality's CBER notification and written report once, and a later CBER record does not clear the written report. | P1 | FRS-BB-257 |
| URS-BB-223 | A lookback call names the patient on the current issue, not an earlier return of the same unit. | P1 | FRS-BB-258 |
| URS-BB-224 | Staff are not offered replay of an HL7 message that already applied. | P1 | FRS-BB-259 |
| URS-BB-225 | An interface result for a cancelled or discontinued order is not filed where the bench no longer shows it. | P1 | FRS-BB-260 |
| URS-BB-226 | Staff are not offered export of a reviewed charge until its DFT is accepted. | P1 | FRS-BB-261 |
| URS-BB-227 | Staff are not offered result entry or verify on an order that is on hold. | P1 | FRS-BB-262 |
| URS-BB-228 | Staff are not offered receipt of an expected unit that is already outdated. | P1 | FRS-BB-263 |
| URS-BB-229 | Staff are not offered issue of a reserved unit that is already outdated. | P1 | FRS-BB-264 |
| URS-BB-230 | Staff who record a fatal reaction severity start the same fatality follow-up as the fatality checkbox. | P1 | FRS-BB-265 |
| URS-BB-231 | Staff are not offered another attempt on a lookback call that is already finished. | P1 | FRS-BB-266 |
| URS-BB-232 | Staff are not offered replay of an errored inbound copy once that control id has already applied. | P1 | FRS-BB-267 |
| URS-BB-233 | Staff selecting a unit see this patient's autologous and directed units first, then ABO/Rh-identical stock, and are not offered another patient's restricted unit. | P1 | FRS-BB-268 |
| URS-BB-234 | Staff selecting a unit are not offered a unit that is already outdated. | P1 | FRS-BB-269 |
| URS-BB-235 | Staff selecting a unit can see when that unit is inside the facility near-expiry window. | P1 | FRS-BB-270 |
| URS-BB-236 | Staff selecting a unit are not offered a unit that fails an active irradiated, CMV-negative, leukoreduced, washed, or antigen-negative requirement. | P1 | FRS-BB-271 |
| URS-BB-237 | Staff opening a patient chart can see the specimen the issue gate will read, and whether that specimen already blocks issue. | P1 | FRS-BB-272 |
| URS-BB-238 | Staff selecting a unit see a unit that already has a compatible crossmatch for this patient ahead of an unmatched unit in the same group. | P1 | FRS-BB-273 |
| URS-BB-239 | Staff opening a patient chart can see when red-cell issue still needs a second concordant ABO/Rh. | P1 | FRS-BB-274 |
| URS-BB-240 | Staff selecting a unit can see when that unit already crossmatched incompatible for this patient, and see it after unmatched stock in the same group. | P1 | FRS-BB-275 |
| URS-BB-241 | Staff opening a patient chart can see why electronic crossmatch is not eligible, on every tab. | P1 | FRS-BB-276 |
| URS-BB-242 | Staff on the issue desk can see when a reserved unit belongs to a patient with an open antibody-identification workup. | P1 | FRS-BB-277 |
| URS-BB-243 | Staff on the issue desk can see when a reserved unit is inside the same near-expiry window the issue gate will warn on. | P1 | FRS-BB-278 |
| URS-BB-244 | Staff on the issue desk can see why electronic crossmatch is not eligible for a reserved unit. | P1 | FRS-BB-279 |
| URS-BB-245 | Staff on the issue desk can see when a reserved unit still needs a compatible crossmatch, or already has an incompatible one, before they start issue. | P0 | FRS-BB-280 |
| URS-BB-246 | Staff on the issue desk can see when a reserved unit fails an active irradiated, CMV-negative, leukoreduced, washed, or antigen-negative requirement before they start issue. | P0 | FRS-BB-281 |
| URS-BB-247 | Staff on the issue desk can see when a reserved unit is not antigen-negative for a clinically significant antibody before they start issue. | P0 | FRS-BB-282 |
| URS-BB-248 | Staff on the issue desk can see an unresolved ABO/Rh discrepancy on a reserved unit before they start issue. | P0 | FRS-BB-283 |
| URS-BB-249 | Staff can see on every patient-chart tab when the current ABO/Rh disagrees with the historical record. | P0 | FRS-BB-284 |
| URS-BB-250 | Staff can see on every patient-chart tab when this patient has a recorded transfusion reaction. | P1 | FRS-BB-285 |
| URS-BB-251 | Staff on the issue desk can see when a reserved unit belongs to a patient with a recorded transfusion reaction. | P1 | FRS-BB-286 |
| URS-BB-252 | Staff who start issue from a reserved unit can still see that unit's Ready to issue marks on the issue form. | P1 | FRS-BB-287 |
| URS-BB-253 | Staff on the issue desk can see when a reserved unit is this patient's autologous or directed unit. | P1 | FRS-BB-288 |
| URS-BB-254 | Staff on the issue desk can see the product name of a reserved unit before they issue it. | P1 | FRS-BB-289 |
| URS-BB-255 | Staff on the issue desk can see the product name of a unit that has already been issued, including while it is in transit or waiting for a retrospective crossmatch. | P1 | FRS-BB-290 |
| URS-BB-256 | Staff on the issue desk can see when a reserved unit expires before they issue it. | P1 | FRS-BB-291 |
| URS-BB-257 | Staff on the issue desk can see when an issued unit expires, including while it is in transit or waiting for a retrospective crossmatch. | P1 | FRS-BB-292 |
| URS-BB-258 | Staff choosing or reviewing a unit for a patient can see the product name and the expiration time, not only the date. | P1 | FRS-BB-293 |
| URS-BB-259 | Staff on the issue desk can see the ABO/Rh of a reserved unit next to the patient's type before they issue it. | P0 | FRS-BB-294 |
| URS-BB-260 | Staff on the issue desk can see the ABO/Rh of a unit that has already been issued, including while it is in transit or waiting for a retrospective crossmatch. | P0 | FRS-BB-295 |
| URS-BB-261 | Staff reviewing a patient's allocated products can see the ABO/Rh of each unit. | P0 | FRS-BB-296 |
| URS-BB-262 | Staff on the issue desk can see when a current compatible crossmatch expires before they issue the unit. | P0 | FRS-BB-297 |
| URS-BB-263 | Staff on the issue desk can see which storage location holds a reserved unit before they issue it. | P1 | FRS-BB-298 |
| URS-BB-264 | Staff choosing or reviewing a unit for a patient can see which storage location holds it. | P1 | FRS-BB-299 |
| URS-BB-265 | Staff on the issue desk can see the accession of the current specimen before they issue a reserved unit. | P0 | FRS-BB-300 |
| URS-BB-266 | Staff on the issue desk can see the specimen accession of a unit that has already been issued, including while it is in transit. | P0 | FRS-BB-301 |
| URS-BB-267 | Staff on the issue desk can see when a current compatible crossmatch expires for a unit that has already been issued, including while it is in transit or waiting for a retrospective crossmatch. A unit with no current compatible crossmatch shows none. | P2 | FRS-BB-302 |
| URS-BB-268 | Staff reviewing a patient's allocated products can see when a current compatible crossmatch for that unit expires. A unit with no current compatible crossmatch shows none. | P2 | FRS-BB-303 |
| URS-BB-269 | Staff choosing a unit for a patient can see when a current compatible crossmatch for that unit expires. A unit with no current compatible crossmatch shows none. | P2 | FRS-BB-304 |
| URS-BB-270 | Staff on the issue desk can see the latest crossmatch result for a unit that has already been issued, including while it is in transit or waiting for a retrospective crossmatch. A unit with no crossmatch result shows none. | P2 | FRS-BB-305 |
| URS-BB-271 | Staff reviewing a patient's allocated products can see the latest crossmatch result for each unit. A unit with no crossmatch result shows none. | P2 | FRS-BB-306 |
| URS-BB-272 | Staff on the issue desk can see the latest crossmatch result for a reserved unit, and the issue form repeats that result. A unit with no crossmatch result shows none. | P2 | FRS-BB-307 |
| URS-BB-273 | Staff choosing a unit for a patient can see the latest crossmatch result for that unit. A unit with no crossmatch result shows none. | P2 | FRS-BB-308 |
| URS-BB-274 | Staff reviewing a patient's product history can see the latest crossmatch result on each assigned, issued, returned, or transfused unit. A unit with no crossmatch result shows none. | P2 | FRS-BB-309 |
| URS-BB-275 | Staff reviewing a patient's product history can see the specimen accession linked to an issued, returned, or transfused unit. A row with no linked specimen shows none. | P0 | FRS-BB-310 |
| URS-BB-276 | Staff reviewing a patient's product history can see when each unit expires. A row with no unit expiration shows none. | P0 | FRS-BB-311 |
| URS-BB-277 | Staff reviewing a patient's product history can see who performed each event. A row with no performer shows none. | P1 | FRS-BB-312 |
| URS-BB-278 | Staff reviewing a patient's product history can see why a unit was returned and whether it was marked eligible to reissue. A row that is not a return shows none for those facts. | P0 | FRS-BB-313 |
| URS-BB-279 | Staff reviewing a patient's product history can see the person an issued, returned, or transfused unit was issued to. A row with no issued-to person shows none. | P1 | FRS-BB-314 |
| URS-BB-280 | Staff reviewing in-transit and issued units can see the person each unit was issued to. A unit with no issued-to person shows none. | P1 | FRS-BB-315 |
| URS-BB-281 | Staff receiving, returning, or documenting an issued unit can see the person it was issued to. A unit with no issued-to person shows none. | P1 | FRS-BB-316 |
| URS-BB-282 | Staff reviewing a pending retrospective crossmatch can see the person the unit was issued to. A unit with no issued-to person shows none. | P1 | FRS-BB-317 |
| URS-BB-283 | Staff reviewing a patient's product history can see the cooler or transport id for an issued, returned, or transfused unit. A row with no cooler shows none. | P1 | FRS-BB-318 |
| URS-BB-284 | Staff receiving, returning, or documenting an issued unit can see the cooler or transport id. A unit with no cooler shows none. | P1 | FRS-BB-319 |
| URS-BB-285 | Staff reviewing outstanding issued units can see the cooler or transport id. A unit with no cooler shows none. | P1 | FRS-BB-320 |
| URS-BB-286 | Staff following an uncrossmatched emergency or MTP issue can see the cooler or transport id. A unit with no cooler shows none. | P1 | FRS-BB-321 |
| URS-BB-287 | Staff opening a retrospective crossmatch can see who received the unit and which cooler carried it. A unit with neither shows none. | P1 | FRS-BB-322 |
| URS-BB-288 | Staff reviewing outstanding issued units can see the location the unit was issued to. A unit with no location shows none. | P1 | FRS-BB-323 |
| URS-BB-289 | Staff receiving, returning, or documenting an issued unit can see the location it was issued to. A unit with no location shows none. | P1 | FRS-BB-324 |
| URS-BB-290 | Staff following an uncrossmatched emergency or MTP issue can see the location the unit was issued to. A unit with no location shows none. | P1 | FRS-BB-325 |
| URS-BB-291 | Staff reviewing a patient's product history can see whether an issued, returned, or transfused unit was a routine, emergency, or other recorded issue type. A row that is not one of those events shows none. | P1 | FRS-BB-326 |
| URS-BB-292 | Staff reviewing units still issued can see the recorded issue type on the in-transit and outstanding issued queues. | P1 | FRS-BB-327 |
| URS-BB-293 | Staff reviewing units still issued can see who released each unit on the in-transit and outstanding issued queues. | P1 | FRS-BB-328 |
| URS-BB-294 | Staff receiving, returning, or documenting a unit still issued can see who released it on that form. | P1 | FRS-BB-329 |
| URS-BB-295 | Staff completing a retrospective crossmatch can see who released the unit on that queue. | P1 | FRS-BB-330 |
| URS-BB-296 | Staff recording a retrospective crossmatch can see who released the unit on the follow-up screen. | P1 | FRS-BB-331 |
| URS-BB-297 | Staff completing a retrospective crossmatch can see the recorded reason the unit was released. | P1 | FRS-BB-332 |
| URS-BB-298 | Staff recording a retrospective crossmatch can see the recorded release reason on the follow-up screen. | P1 | FRS-BB-333 |
| URS-BB-299 | Staff reviewing a patient's product history can see the recorded reason an issued, returned, or transfused unit was released. | P1 | FRS-BB-334 |
| URS-BB-300 | Staff reviewing units still issued can see the recorded reason each unit was released on the in-transit and outstanding issued queues. | P1 | FRS-BB-335 |
| URS-BB-301 | Staff receiving, returning, or documenting a unit still issued can see the recorded reason it was released. | P1 | FRS-BB-336 |
| URS-BB-302 | Staff reviewing units still issued can see the second verifier recorded at issue on the in-transit and outstanding issued queues. | P1 | FRS-BB-337 |
| URS-BB-303 | Staff receiving, returning, or documenting a unit still issued can see the second verifier recorded at issue. | P1 | FRS-BB-338 |
| URS-BB-304 | Staff completing a retrospective crossmatch can see the second verifier recorded at issue on that queue. | P1 | FRS-BB-339 |
| URS-BB-305 | Staff recording a retrospective crossmatch can see the second verifier recorded at issue on the follow-up screen. | P1 | FRS-BB-340 |
| URS-BB-306 | Staff reviewing a patient's product history can see the second verifier recorded at issue for an issued, returned, or transfused unit. | P1 | FRS-BB-341 |
| URS-BB-307 | Staff completing a retrospective crossmatch can see who authorized the emergency or massive-transfusion release. | P1 | FRS-BB-342 |
| URS-BB-308 | Staff recording a retrospective crossmatch can see who authorized the release on the follow-up screen. | P1 | FRS-BB-343 |
| URS-BB-309 | Staff reviewing units still issued can see who authorized an emergency or massive-transfusion release on the in-transit and outstanding issued queues. | P1 | FRS-BB-344 |
| URS-BB-310 | Staff receiving, returning, or documenting a unit can see who authorized an emergency or massive-transfusion release on that form. | P1 | FRS-BB-345 |
| URS-BB-311 | Staff reviewing a patient's product history can see who authorized an emergency or massive-transfusion release on issued, returned, and transfused rows. | P1 | FRS-BB-346 |
| URS-BB-312 | Staff reviewing units still issued can see the appearance recorded at issue on the in-transit and outstanding issued queues. | P1 | FRS-BB-347 |
| URS-BB-313 | Staff receiving, returning, or documenting a unit can see the appearance recorded at issue on that form. | P1 | FRS-BB-348 |
| URS-BB-314 | Staff completing a retrospective crossmatch can see the appearance recorded at issue on that queue. | P1 | FRS-BB-349 |
| URS-BB-315 | Staff recording a retrospective crossmatch can see the appearance recorded at issue on the follow-up screen. | P1 | FRS-BB-350 |
| URS-BB-316 | Staff reviewing a patient's product history can see the appearance recorded at issue on issued, returned, and transfused rows. | P1 | FRS-BB-351 |
| URS-BB-317 | Staff reviewing units still issued can see the appearance recorded at ward receipt on the outstanding issued queue. | P1 | FRS-BB-352 |
| URS-BB-318 | Staff returning or documenting a unit can see the appearance recorded at ward receipt on that form. | P1 | FRS-BB-353 |
| URS-BB-319 | Staff reviewing a patient's product history can see the appearance recorded at ward receipt on issued, returned, and transfused rows. | P1 | FRS-BB-354 |
| URS-BB-320 | Staff reviewing units still issued can see the pickup tag scanned at issue on the in-transit and outstanding issued queues. | P1 | FRS-BB-355 |
| URS-BB-321 | Staff receiving, returning, or documenting a unit can see the pickup tag scanned at issue on that form. | P1 | FRS-BB-356 |
| URS-BB-322 | Staff completing a retrospective crossmatch can see the pickup tag scanned at issue on that queue. | P1 | FRS-BB-357 |
| URS-BB-323 | Staff recording a retrospective crossmatch can see the pickup tag scanned at issue on the follow-up screen. | P1 | FRS-BB-358 |
| URS-BB-324 | Staff reviewing a patient's product history can see the pickup tag scanned at issue on issued, returned, and transfused rows. | P1 | FRS-BB-359 |
| URS-BB-325 | Staff reviewing units still issued can see the crossmatch status recorded at issue on the in-transit and outstanding issued queues. | P1 | FRS-BB-360 |
| URS-BB-326 | Staff receiving, returning, or documenting a unit can see the crossmatch status recorded at issue on that form. | P1 | FRS-BB-361 |
| URS-BB-327 | Staff completing a retrospective crossmatch can see the crossmatch status recorded at issue on that queue. | P1 | FRS-BB-362 |
| URS-BB-328 | Staff recording a retrospective crossmatch can see the crossmatch status recorded at issue on the follow-up screen. | P1 | FRS-BB-363 |
| URS-BB-329 | Staff reviewing a patient's product history can see the crossmatch status recorded at issue on issued, returned, and transfused rows. | P1 | FRS-BB-364 |
| URS-BB-330 | A historically identified antibody that is currently undetectable still precludes electronic crossmatch. | P0 | FRS-BB-365 |
| URS-BB-331 | Staff opening the dashboard can see the bench queues they are allowed to work. | P1 | FRS-BB-366 |
| URS-BB-332 | Staff opening the dashboard can see units still in transit, including how many are past the arrival window. | P1 | FRS-BB-367 |
| URS-BB-333 | Staff opening the dashboard can see which retrospective crossmatches are overdue and which reaction cases still need fatality follow-up. | P1 | FRS-BB-368 |
| URS-BB-334 | Staff can receive a collected specimen into the blood bank and accept a received specimen before testing, from a pending-specimens worklist. | P0 | FRS-BB-369 |
| URS-BB-335 | Staff ending a shift can record a handoff packet with a required note and a snapshot of the current bench queues, and the incoming technologist can acknowledge it. | P1 | FRS-BB-370 |
| URS-BB-336 | Staff can change a specimen barcode only through a controlled relabel that requires a reason; collection metadata edit does not change the barcode. | P0 | FRS-BB-371 |
| URS-BB-337 | Supervisors can open one worklist of antibody-identification reviews, posted results awaiting verification, and quarantined units awaiting release for the permissions they already have. | P1 | FRS-BB-372, FRS-BB-599, FRS-BB-618, FRS-BB-634 |
| URS-BB-338 | Staff changing a patient's name must give a reason, and the previous name remains searchable as a historical alias. | P0 | FRS-BB-373 |
| URS-BB-339 | When an inbound ADT changes a patient's stated name, the previous name remains as a searchable historical alias. | P0 | FRS-BB-374 |
| URS-BB-340 | Staff who merged the wrong patient records can undo that merge, and the history returns to the duplicate, when nothing new has been done on the survivor since the merge. | P0 | FRS-BB-375 |
| URS-BB-341 | When a unit is divided, pooled, or otherwise modified, recorded antigen and antibody typing stays on the result, and a pool of units that disagree on a typing cannot be made. | P0 | FRS-BB-376 |
| URS-BB-342 | When a unit is divided, pooled, or otherwise modified, an autologous or directed reservation stays on the result, and units reserved for different people cannot be pooled. | P0 | FRS-BB-377 |
| URS-BB-343 | Staff can remove an aliquot from a unit and leave the parent available at the reduced volume. | P0 | FRS-BB-378 |
| URS-BB-344 | Staff dividing a unit, or recording a result volume on another modification, cannot create or discard volume that the source record does not support. | P0 | FRS-BB-379 |
| URS-BB-345 | Staff pooling units cannot lose a recorded source volume because another unit in the pool has none. | P0 | FRS-BB-380 |
| URS-BB-346 | Staff cannot pool units that are still recorded in different storage locations. | P0 | FRS-BB-381 |
| URS-BB-347 | Staff reading modification history can see where each result unit was made, even if that unit has since been moved. | P1 | FRS-BB-382 |
| URS-BB-348 | Staff reading modification history can see when a result unit is no longer where it was made. | P1 | FRS-BB-383 |
| URS-BB-349 | Staff reading modification history can see when a result was moved and why, when that was recorded. | P1 | FRS-BB-384 |
| URS-BB-350 | Staff reading modification history can see who recorded a result's move, when that person was recorded. | P1 | FRS-BB-385 |
| URS-BB-351 | Staff preparing a pool can see each source unit's storage location by name. | P1 | FRS-BB-386 |
| URS-BB-352 | Staff who just modified a unit can see where the new unit is and how to release it from quarantine. | P1 | FRS-BB-387 |
| URS-BB-353 | Staff who just made an aliquot can see that the parent stayed in place and how much volume remains. | P1 | FRS-BB-388 |
| URS-BB-354 | Staff who just retired a unit by modification can see that the source is no longer available. | P1 | FRS-BB-389 |
| URS-BB-355 | Staff cannot start another modification on a unit that modification just retired. | P1 | FRS-BB-390 |
| URS-BB-356 | Staff releasing a quarantined unit can see the storage location by name. | P1 | FRS-BB-391 |
| URS-BB-357 | Staff releasing a quarantined unit can see its recorded volume. | P1 | FRS-BB-392 |
| URS-BB-358 | Staff looking for a missing or damaged unit can see the storage location by name. | P1 | FRS-BB-393 |
| URS-BB-359 | Staff releasing a unit from operational hold can see the storage location by name. | P1 | FRS-BB-394 |
| URS-BB-360 | Staff searching inventory can see each unit's storage location by name. | P1 | FRS-BB-395 |
| URS-BB-361 | Staff discarding a unit that is near expiry can see the storage location by name. | P1 | FRS-BB-396 |
| URS-BB-362 | Staff opening a unit can see its storage location by name. | P1 | FRS-BB-397 |
| URS-BB-363 | Staff reading a unit timeline can see the storage locations when a status row records a move. | P1 | FRS-BB-398 |
| URS-BB-364 | Staff reading a unit timeline can see who a unit was allocated to by name. | P1 | FRS-BB-399 |
| URS-BB-365 | Staff reading a unit timeline can see who a crossmatch was for by name. | P1 | FRS-BB-400 |
| URS-BB-366 | Staff reading a unit timeline can see who received a transfusion by name. | P1 | FRS-BB-401 |
| URS-BB-367 | Staff reading a unit timeline can see who a returned unit was issued to by name. | P1 | FRS-BB-402 |
| URS-BB-368 | Staff reading a unit timeline can see who an order-linked modification was for by name. | P1 | FRS-BB-403 |
| URS-BB-369 | Staff reading a unit timeline can see that a bench modification had no patient order. | P1 | FRS-BB-404 |
| URS-BB-370 | Staff reading a unit timeline can see who a bench modification was for when a product order points at it. | P1 | FRS-BB-405 |
| URS-BB-371 | Staff reading modification history can see who an order-linked modification was for. | P1 | FRS-BB-406 |
| URS-BB-372 | Staff reading a unit status row can see who a modification was for when it is linked to that modification. | P1 | FRS-BB-407 |
| URS-BB-373 | Staff reading an issue on the unit timeline can see the storage location name when the issued-to place is a location code. | P1 | FRS-BB-408 |
| URS-BB-374 | Staff reading the issuing board or patient product history can see the storage location name when the issued-to place is a location code. | P1 | FRS-BB-409 |
| URS-BB-375 | Staff reading lookback can see the storage location name when the issued-to place is a location code. | P1 | FRS-BB-410 |
| URS-BB-376 | Staff receiving, returning, or documenting a unit can read a blank storage location as Location {id} without a second Location prefix. | P1 | FRS-BB-411 |
| URS-BB-377 | Staff choosing a reserved unit can read a blank storage location as the location id. | P1 | FRS-BB-412 |
| URS-BB-378 | Staff transferring a unit or receiving a delivery can select a location by its code and still read a blank name as the location id. | P1 | FRS-BB-413 |
| URS-BB-379 | Staff reading the inventory-location catalog can see a blank name as the location id while the code stays in the catalog. | P1 | FRS-BB-414 |
| URS-BB-380 | Staff saving an ordering location can leave the name blank without the code being stored as the name. | P1 | FRS-BB-415 |
| URS-BB-381 | Staff choosing a blood supplier for a delivery can select it by code and still read a blank name as the supplier id. | P1 | FRS-BB-416 |
| URS-BB-382 | Staff reading the blood-supplier catalog can see a blank name as the supplier id while the code stays in the catalog. | P1 | FRS-BB-417 |
| URS-BB-383 | Staff reviewing an open delivery or entering units can read a blank supplier name as the supplier id. | P1 | FRS-BB-418 |
| URS-BB-384 | Staff reading a unit can see a blank supplier name as the supplier id when the delivery names that supplier. | P1 | FRS-BB-419 |
| URS-BB-385 | Staff reading the expected-inbound board can see a blank supplier name as the supplier id when the delivery names that supplier. | P1 | FRS-BB-420 |
| URS-BB-386 | Staff choosing a product for a modification rule or a charge rule can select it by code and still read a blank name as the product id. | P1 | FRS-BB-421 |
| URS-BB-387 | Staff reading the product catalog can see a blank name as the product id while the code stays in the catalog. | P1 | FRS-BB-422 |
| URS-BB-388 | Staff placing or editing an order can select a product by its code and still read a blank name as the product id. | P1 | FRS-BB-423 |
| URS-BB-389 | Staff returning a unit cannot declare time out of a governed storage device acceptable after the return-to-available window. An exempt device does not fail that window. | P1 | FRS-BB-424 |
| URS-BB-390 | Staff cannot release a modification result from quarantine until the scanned unit number matches that result. Other quarantine releases do not require that scan. | P1 | FRS-BB-425 |
| URS-BB-391 | Staff can record reagent lots and daily QC, and a different person reviews the row. Overdue, failed, and unreviewed rows stay visible. Patient resulting stays open unless facility policy is turned on. | P1 | FRS-BB-426, FRS-BB-628, FRS-BB-629, FRS-BB-630 |
| URS-BB-392 | Staff can see issued units past the final-disposition window that have no transfusion document, return, or discard. The board warns and does not block issue or documentation. | P1 | FRS-BB-427 |
| URS-BB-393 | Staff can record an optional supply description and lot on a modification and read them on modification history. A facility policy can require the lot and ships off. | P1 | FRS-BB-428 |
| URS-BB-394 | Staff can apply one modification rule and one reason to several units. If any unit is ineligible, none are modified. | P1 | FRS-BB-429 |
| URS-BB-395 | Staff can see available stock against a configurable minimum by product and optional ABO. The board does not place a blood-center order. | P1 | FRS-BB-430 |
| URS-BB-396 | After sign-in, staff see the bench queues they can already open, and each count opens that queue. A queue they cannot open is omitted. A queue that does not load is not shown as zero. | P1 | FRS-BB-431 |
| URS-BB-397 | Staff placing or editing an order can select a test by its code and still read a blank name as the test id. | P1 | FRS-BB-432 |
| URS-BB-398 | Staff reading the test catalog can see a blank name as the test id while the code stays in the catalog. | P1 | FRS-BB-433 |
| URS-BB-399 | Staff reading the subtest catalog can see a blank name as the subtest id while the code stays in the catalog. | P1 | FRS-BB-434 |
| URS-BB-400 | Staff reading the test-grouper catalog can see a blank name as the grouper id while the code stays in the catalog. | P1 | FRS-BB-435 |
| URS-BB-401 | Staff reading the phase catalog can see a blank name as the phase id while the code stays in the catalog. | P1 | FRS-BB-436 |
| URS-BB-402 | Staff reading the blood-attribute catalog can see a blank antigen name as the attribute id and a blank antibody name as that same id, while the code stays in the catalog. | P1 | FRS-BB-437 |
| URS-BB-403 | Staff reading the special-requirement catalog can see a blank name as the requirement id while the code stays in the catalog. | P1 | FRS-BB-438 |
| URS-BB-404 | Staff reading the reflex-rule catalog can see a blank name as the reflex id while the code stays in the catalog. | P1 | FRS-BB-439 |
| URS-BB-405 | Inventory staff can rely on units that pass their expiration being moved to Expired on a schedule, without someone running the sweep by hand. | P3 | FRS-BB-440 |
| URS-BB-406 | Inventory staff can log storage temperatures per location, see when a reading is outside the range, and have the excursion investigated. | P3 | FRS-BB-441 |
| URS-BB-407 | Inventory and quality staff can report wastage by month, product, and a coded discard reason. | P4 | FRS-BB-442 |
| URS-BB-408 | Transfusion service leadership can review crossmatch-to-transfusion utilization by ordering location and provider. | P7 | FRS-BB-443 |
| URS-BB-409 | Staff are told in the app about temperature excursions, expired units, minimum stock shortfalls, near-expiry units, and reagent QC work without opening each worklist. | P7 | FRS-BB-444, FRS-BB-621 |
| URS-BB-410 | Staff can export report results and the audit trail as CSV for other systems, without opening the file executing a formula. | P8 | FRS-BB-445 |
| URS-BB-411 | Inventory staff can turn the minimum stock shortfall into a signed supplier order, send it as a file, and link the delivery that fills it. | P7 | FRS-BB-446, FRS-BB-603 |
| URS-BB-412 | The facility has verified database backups on a schedule and on demand, is told when a backup fails or is overdue, and can reconcile a restore against a manifest. | P3 | FRS-BB-447 |
| URS-BB-413 | Users with administrative or override-approval rights can be required to sign in with a second factor from an authenticator app. | P6 | FRS-BB-448 |
| URS-BB-414 | Units stored through a sustained temperature excursion are taken out of use automatically. | P0 | FRS-BB-449 |
| URS-BB-415 | The facility decides whether MFA is used and who must use it; required users cannot sign in without it. | P6 | FRS-BB-450 |
| URS-BB-416 | The transfusion service can compare product orders with facility-approved transfusion criteria and review orders outside them. | P7 | FRS-BB-451 |
| URS-BB-1255 | Staff can find, reopen, and lay out records quickly without gaining access they do not have. | P7 | FRS-BB-1374 |
| URS-BB-1256 | Staff can see one patient history, find and safely merge duplicate records, bring in earlier history, and protect transplant patients. | P7 | FRS-BB-1375 |
| URS-BB-1257 | Enter one test for many specimens and verify several results at once | P7 | FRS-BB-1376 |
| URS-BB-1258 | Track antibody titers and their change | P7 | FRS-BB-1377 |
| URS-BB-1259 | Track reference laboratory send-outs | P7 | FRS-BB-1378 |
| URS-BB-1260 | Record where specimens are stored and when they may be discarded | P7 | FRS-BB-1379 |
| URS-BB-1261 | Show when tests are due and report turnaround | P7 | FRS-BB-1380 |
| URS-BB-1262 | Record critical result calls with read-back | P7 | FRS-BB-1381 |
| URS-BB-1263 | Print bench worksheets and share out the worklist | P7 | FRS-BB-1382 |
| URS-BB-1264 | Fill in an order from a set | P7 | FRS-BB-1383 |
| URS-BB-1265 | Plan blood for scheduled surgery | P7 | FRS-BB-1384 |
| URS-BB-1266 | Follow a massive transfusion event | P7 | FRS-BB-1385 |
| URS-BB-1267 | Issue several units for one patient | P7 | FRS-BB-1386 |
| URS-BB-1268 | Queue blood pickup requests | P7 | FRS-BB-1387 |
| URS-BB-1269 | Track transport coolers | P7 | FRS-BB-1388 |
| URS-BB-1270 | Record transfusion vital signs | P7 | FRS-BB-1389 |
| URS-BB-1271 | Find units by antigen typing and list compatible units with reasons | P7 | FRS-BB-1390 |
| URS-BB-1272 | Count stock by scanning | P7 | FRS-BB-1391 |
| URS-BB-1273 | Act on several units and recall a supplier list | P7 | FRS-BB-1392 |
| URS-BB-1274 | Suggest par levels from use | P7 | FRS-BB-1393 |
| URS-BB-1275 | Keep derivatives by lot and quantity | P7 | FRS-BB-1394 |
| URS-BB-1276 | Manage corrective action on a deviation | P7 | FRS-BB-1395 |
| URS-BB-1277 | Keep equipment maintenance dates | P7 | FRS-BB-1396 |
| URS-BB-1278 | Track staff competency | P7 | FRS-BB-1397 |
| URS-BB-1279 | See reagent QC over time and compare lots | P7 | FRS-BB-1398 |
| URS-BB-1280 | See monthly quality indicators | P7 | FRS-BB-1399 |
| URS-BB-1281 | Summarize reactions for hemovigilance | P7 | FRS-BB-1400 |
| URS-BB-1282 | Run reports on a schedule | P7 | FRS-BB-1401 |
| URS-BB-1283 | Retry outbound HL7 and show connection health | P7 | FRS-BB-1402 |
| URS-BB-1284 | Build a downtime packet | P7 | FRS-BB-1403 |
| URS-BB-1285 | Check the audit trail for tampering | P7 | FRS-BB-1404 |
| URS-BB-1286 | Manage passwords and sessions | P7 | FRS-BB-1405 |
| URS-BB-1287 | Read long lists one page at a time | P7 | FRS-BB-1406 |
| URS-BB-1288 | Monitor and test the running system | P7 | FRS-BB-1407 |
| URS-BB-1289 | Show and accept every time on the facility clock | P7 | FRS-BB-1408 |
| URS-BB-1290 | Sort any list and save what it shows | P7 | FRS-BB-1409 |
| URS-BB-1291 | Pin short notes on patients, units, and orders | P7 | FRS-BB-1410 |
| URS-BB-1292 | Post announcements that staff acknowledge | P7 | FRS-BB-1411 |
| URS-BB-1293 | Keep tasks with due dates | P7 | FRS-BB-1412 |
| URS-BB-1294 | Keep files with patients, send-outs, deviations, and equipment | P7 | FRS-BB-1413 |
| URS-BB-1295 | Show waiting work on a lab wall screen without patient names | P7 | FRS-BB-1414 |
| URS-BB-1296 | Record transfusion consent and refusal and show them when units are reserved and issued | P7 | FRS-BB-1415 |
| URS-BB-1297 | Link a newborn to the mother and keep cord blood tests | P7 | FRS-BB-1416 |
| URS-BB-1298 | Enter a red cell genotype report and add it to the antigen profile after review | P7 | FRS-BB-1417 |
| URS-BB-1299 | Calculate platelet response and show its trend | P7 | FRS-BB-1418 |
| URS-BB-1300 | Show laboratory values beside orders | P7 | FRS-BB-1419 |
| URS-BB-1301 | Keep standing transfusion plans and list who is due | P7 | FRS-BB-1420 |
| URS-BB-1302 | Record adsorptions beside DAT and elution work | P7 | FRS-BB-1421 |
| URS-BB-1303 | Follow rejected specimens until a new one arrives and report why they were rejected | P7 | FRS-BB-1422 |
| URS-BB-1304 | Warn about specimens expiring while units are held or orders are open | P7 | FRS-BB-1423 |
| URS-BB-1305 | Enter paper downtime forms in one guided pass and reconcile them | P7 | FRS-BB-1424 |
| URS-BB-1306 | Show units waiting to be prepared, with timers | P7 | FRS-BB-1425 |
| URS-BB-1307 | Show wards the state of specimen, testing, and blood | P7 | FRS-BB-1426 |
| URS-BB-1308 | List holds that end and let staff keep or release them | P7 | FRS-BB-1427 |
| URS-BB-1309 | Give supervisors every override and emergency release to sign off | P7 | FRS-BB-1428 |
| URS-BB-1310 | Print labels and tags for many specimens or units at once | P7 | FRS-BB-1429 |
| URS-BB-1311 | Record the shelf of each unit by scanning | P7 | FRS-BB-1430 |
| URS-BB-1312 | Offer short-dated units and record that they left | P7 | FRS-BB-1431 |
| URS-BB-1313 | Record delivery problems, credit claims, and supplier performance | P7 | FRS-BB-1432 |
| URS-BB-1314 | Draft regular supplier orders on their weekdays | P7 | FRS-BB-1433 |
| URS-BB-1315 | Report the value of stock and the cost of waste | P7 | FRS-BB-1434 |
| URS-BB-1316 | Count supplies by lot with reorder alerts | P7 | FRS-BB-1435 |
| URS-BB-1317 | Read temperature readings from a monitoring file | P7 | FRS-BB-1436 |
| URS-BB-1318 | Record a load through an irradiator, thaw bath, or washer | P7 | FRS-BB-1437 |
| URS-BB-1319 | Control procedures by version, with approval, review dates, and read-and-sign | P7 | FRS-BB-1438 |
| URS-BB-1320 | Track proficiency surveys, results, and follow-up | P7 | FRS-BB-1439 |
| URS-BB-1321 | Do self-inspections with facility checklists | P7 | FRS-BB-1440 |
| URS-BB-1322 | Alert when a quality target is missed | P7 | FRS-BB-1441 |
| URS-BB-1323 | Print transfusion use for each provider or location | P7 | FRS-BB-1442 |
| URS-BB-1324 | Show workload by hour, shift, weekday, and test | P7 | FRS-BB-1443 |
| URS-BB-1325 | Hold changes to clinical settings until a second person approves | P7 | FRS-BB-1444 |
| URS-BB-1326 | Move settings between systems with a comparison first | P7 | FRS-BB-1445 |
| URS-BB-1327 | Show what is left before go-live | P7 | FRS-BB-1446 |
| URS-BB-1328 | Mark training copies and refuse the demonstration password elsewhere | P7 | FRS-BB-1447 |
| URS-BB-1329 | Show who opened a patient chart | P7 | FRS-BB-1448 |
| URS-BB-1330 | Review accounts and roles on a schedule | P7 | FRS-BB-1449 |
| URS-BB-1331 | Lock the screen without losing unsaved work | P7 | FRS-BB-1450 |
| URS-BB-1332 | Give each connected system its own key that ends | P7 | FRS-BB-1451 |
| URS-BB-1333 | Prove on a schedule that backups can be restored | P7 | FRS-BB-1452 |
| URS-BB-1334 | Try an HL7 message without saving it | P7 | FRS-BB-1453 |
| URS-BB-1335 | Keep every page usable with a keyboard, a screen reader, or low vision | P7 | FRS-BB-1454 |
| URS-BB-1336 | Install and update a live system, with a trial before the database changes | P7 | FRS-BB-1455 |
| URS-BB-1337 | Every page has one compact frame: a one-row top bar, a menu that folds and can be searched, and starred screens. | P2 | FRS-BB-1456 |
| URS-BB-1338 | A reload or a new tab in the same browser stays signed in until the usual idle limit, sign-out, or the browser closes. A locked screen stays locked. | P2 | FRS-BB-1457 |
| URS-BB-1339 | Ctrl+K opens any screen, common action, or record; the menu shows how much waits; going back returns to the same rows; a saved step links to the next one. | P2 | FRS-BB-1458 |
| URS-BB-1340 | Entries typed and not saved can be put back for 24 hours by the person who typed them. Results, scans, signatures, and passwords are never kept. | P2 | FRS-BB-1459 |
| URS-BB-1341 | A form marks what it needs, points at the field an error names, ignores a second press, and asks before anything typed is lost. | P2 | FRS-BB-1460 |
| URS-BB-1342 | Each person can choose and order the columns of a list. A value always stays under its own heading, and columns with safety information stay on. | P2 | FRS-BB-1461 |
| URS-BB-1343 | A list shows its filters in use, its times relative to now, a preview of a patient or unit, and works on a phone. | P2 | FRS-BB-1462 |
| URS-BB-1344 | Alerts are grouped by severity and area. Several alerts or tasks can be handled together, each still recorded on its own. | P2 | FRS-BB-1463 |
| URS-BB-1345 | A date and time field shall offer the current facility time, quick choices, and typed short forms, and shall say how far away the entered time is. | P2 | FRS-BB-1464 |
| URS-BB-1346 | Where a form takes a patient, unit, or specimen number, it shall show whose or which record the number belongs to before the form is saved. Fields that check identity shall not be filled this way. | P2 | FRS-BB-1465 |
| URS-BB-1347 | Issuing one unit and receiving a delivery shall be able to go one step at a time, ending with a read-back or a count, and shall show the whole form for an emergency or massive transfusion issue. | P2 | FRS-BB-1466 |
| URS-BB-1348 | The system shall start a printer format or storage location choice with the person's last choice, and shall not do so for a clinical choice. | P2 | FRS-BB-1467 |
| URS-BB-1349 | Keep in view who the patient is and what matters about them, and show the patient and the unit side by side at the crossmatch. | P1 | FRS-BB-1468 |
| URS-BB-1350 | Show the test entry beside the list, stock at a glance, supervisor work by kind, and where a unit is in its life. | P2 | FRS-BB-1469 |
| URS-BB-1351 | Read and change one facility setting at a time in everyday words, without losing anything its description says. | P2 | FRS-BB-1470 |
| URS-BB-1352 | Arrange my own dashboard without being able to hide overdue or safety work. | P2 | FRS-BB-1471 |
| URS-BB-1353 | Tell every status by a mark and words as well as a color, and learn the screens from a short tour and a list of what changed. | P2 | FRS-BB-1472 |
| URS-BB-417 | Staff can scan or type any patient, unit, specimen, or order identifier from one place on every screen and reach that record without first choosing the right page. | P9 | FRS-BB-452 |
| URS-BB-418 | Staff can see a patient's visits, orders, specimens, results and corrections, antibodies, requirements, and product and transfusion events in one chronological view, with safety-relevant events marked. | P9 | FRS-BB-453 |
| URS-BB-419 | Staff can see the full history of one specimen (collection, receipt, acceptance or rejection, relabel, overrides, results, and the crossmatches and reservations that used it) with who did each step and where. | P4 | FRS-BB-454 |
| URS-BB-420 | The home screen leads with the signed-in user's desk and puts overdue and safety work first, without hiding any permitted queue. | P9 | FRS-BB-455 |
| URS-BB-421 | At issue and at the bedside, the two patient identifiers are read from the patient wristband or requisition rather than copied from the record, unless the facility chooses otherwise. | P1 | FRS-BB-456 |
| URS-BB-422 | A unit or patient chosen for staff on a form is shown by its real identifier (unit number, name and MRN), never by an internal record number, and is never swapped for a different record without the user choosing it. | P1 | FRS-BB-457 |
| URS-BB-423 | At issue, ward receipt, and the bedside, staff can scan or type each identifier and unit-label field in turn without the mouse, and a scanner's Enter never performs the issue, receipt, or documentation. | P9 | FRS-BB-458 |
| URS-BB-424 | A returned unit goes back to available stock only after a person records its temperature, seal, and visual inspection, and every override names who authorized it rather than defaulting to the user. | P0 | FRS-BB-459 |
| URS-BB-425 | A unit's appearance at issue, ward receipt, and receipt into inventory is what a person saw on the bag, not a default. | P0 | FRS-BB-460 |
| URS-BB-426 | Alloantibodies identified in an eluate become part of the patient's antibody history after a second person verifies them, so they protect later unit selection, while autoantibody and nonspecific eluate reactivity does not. | P2 | FRS-BB-461 |
| URS-BB-427 | Administrators can see how far the facility is from running on a licensed ICCBBA catalog, and exactly which products and units still rely on placeholder or unknown codes. | P5 | FRS-BB-462 |
| URS-BB-428 | The transfusion committee can start from an unverified draft set of transfusion indications, and no draft can take effect until the committee has reviewed it. | P7 | FRS-BB-463 |
| URS-BB-429 | The EHR can read a patient's current blood type, antibodies, transfusion requirements, orders, and blood product status from the LIS without being able to change them, and every such read is traceable. | P8 | FRS-BB-464 |
| URS-BB-430 | An emergency release can never send red cells that are ABO-incompatible with a patient's established blood group, whatever override is entered. | P1 | FRS-BB-465 |
| URS-BB-431 | When a screen or interface sends a request the system cannot read, the user or interface team is told in plain words which value was wrong, and nothing internal is revealed. | P6 | FRS-BB-466 |
| URS-BB-432 | A unit that still needs its ABO/Rh retype never reappears as available stock without that retype, and a unit whose retype proved its label wrong cannot be issued at all. | P1 | FRS-BB-467 |
| URS-BB-433 | When a massive transfusion protocol is called, the blood bank records who called it and why, sees every unit issued under it as it happens, and records when and why it ended. | P1 | FRS-BB-468 |
| URS-BB-434 | The facility can define its massive transfusion packs, and during a protocol the issue desk sees which round it is on and what each component still needs, without the system ever choosing or blocking a unit. | P7 | FRS-BB-469 |
| URS-BB-435 | Each container sent during a massive transfusion protocol is recorded (container, temperature, who packed it, when, which units) and a printed sheet travels with it that the receiving clinicians and ordering provider complete by hand. | P1 | FRS-BB-470 |
| URS-BB-436 | Once a reaction investigation is signed and closed, what was signed cannot change unless someone reopens it with a recorded reason and signs it again. | P4 | FRS-BB-471 |
| URS-BB-437 | A transfusion can only be recorded with the bedside checks performed at the time, never by a shortcut that assumes them, and its recorded times and volume make sense. | P1 | FRS-BB-473 |
| URS-BB-438 | Only bench staff can hand off or accept the open work of a shift, a handoff can only be addressed to a real active colleague, and an active massive transfusion is never missed at change of shift. | P5 | FRS-BB-474 |
| URS-BB-439 | An issue recorded after the fact (for example after downtime) says so, with a reason and both the stated and the actual entry time; an issue cannot be dated in the future. | P5 | FRS-BB-475 |
| URS-BB-440 | Every override (emergency release, warning override) is reviewed after the fact by a second person, and the review is recorded. | P4 | FRS-BB-476 |
| URS-BB-441 | A blood type that came from a result later found invalid (for example wrong blood in tube) never stays the patient's type or counts as evidence, and a specimen cannot be rejected while results from it are still in use. | P1 | FRS-BB-477 |
| URS-BB-442 | A specimen is rejected with a coded reason from a facility-maintained list, so rejections can be counted by cause; a free-text comment is added when the reason needs one. | P2 | FRS-BB-478 |
| URS-BB-443 | Supervisors can count specimen rejections by cause, month, draw location, and collector, and list each rejection with who rejected it and when. | P2 | FRS-BB-479 |
| URS-BB-444 | When a crossmatch done after an emergency or massive-transfusion release is incompatible, the blood bank is alerted at once with the patient, the unit, and whether the unit is issued, being transfused, or transfused, and the acknowledgement records who handled it. | P1 | FRS-BB-480 |
| URS-BB-445 | The person named as authorizing an override is suggested from, and checked against, the ordering-provider and user directory, and the reviewer sees whether the name was a known person, without ever blocking an emergency. | P2 | FRS-BB-481 |
| URS-BB-446 | An override made while issuing under a massive transfusion protocol is recorded and reviewed as a massive-transfusion release, distinct from an emergency release and from an ordinary warning override. | P2 | FRS-BB-482 |
| URS-BB-447 | Returning a unit never disposes of it; disposal always goes through the discard step with its permission, coded reason, and second verifier. | P1 | FRS-BB-483 |
| URS-BB-448 | After a unit is returned to stock, the user is told it is no longer reserved for the patient and can reserve it again for that patient in one step, with every reservation check still applied. | P3 | FRS-BB-484 |
| URS-BB-449 | A transfusion is judged against the unit at the time it started: one that started while the unit was in date can be documented after the unit expires, and a start time before the unit was issued is refused. | P1 | FRS-BB-485 |
| URS-BB-450 | A transfusion can be started at the bedside when the unit is spiked, with the identity checks done then, and completed later with stop time, volume, outcome, and any suspected reaction; while it runs the unit shows as transfusing. | P1 | FRS-BB-486 |
| URS-BB-451 | A transfusion started at the bedside and not completed within the facility reminder hours is flagged so the record gets finished. | P2 | FRS-BB-487, FRS-BB-617 |
| URS-BB-452 | The patient chart and timeline show a transfusion that is running as running, never as transfused, and offer to complete it. | P1 | FRS-BB-488 |
| URS-BB-453 | Reports, lookback, unit activity, and utilization never report a running transfusion with an outcome it has not had. | P2 | FRS-BB-489 |
| URS-BB-454 | At accession the two patient identifiers are the ones read from the tube label and are checked against the record; who drew the specimen and where are recorded. | P1 | FRS-BB-490 |
| URS-BB-455 | A tube arriving in the blood bank can be received by scanning its accession or label barcode, so the tube in hand is the one received, without picking a row. | P2 | FRS-BB-491 |
| URS-BB-456 | A received tube can be accepted by scanning it, as a deliberate mode, and the pending list shows how long each tube took from draw to receipt or has been waiting since draw. | P3 | FRS-BB-492 |
| URS-BB-457 | Correcting a verified ABO/Rh result takes the blood type recorded from it out of use at once; the corrected type applies only once the correction is verified. | P1 | FRS-BB-493 |
| URS-BB-458 | The second ABO/Rh determination required before red-cell issue and for electronic crossmatch comes from a separate specimen; a repeat test of the same tube does not count. | P1 | FRS-BB-494 |
| URS-BB-459 | The shift handoff tells the incoming shift how many transfusions are running, how many are overdue for completion, and how many emergency releases came back incompatible on the retrospective crossmatch. | P2 | FRS-BB-495 |
| URS-BB-460 | A hand-recorded ABO/Rh counts as an ABO/Rh determination only when it is documented from a previous blood bank system or a documented outside source, and the record it came from is named. | P1 | FRS-BB-496 |
| URS-BB-461 | The chart's blood type history says where each type came from, marks retired types with the reason, and says which types do not count as an ABO/Rh determination. | P2 | FRS-BB-497 |
| URS-BB-462 | A result sent to the EHR says whether it is final, a correction, or withdrawn as wrong, so the EHR does not keep showing a corrected or invalidated value as final. | P1 | FRS-BB-498 |
| URS-BB-463 | When a verified result is corrected or invalidated, the EHR is updated automatically, without anyone having to remember to send it. | P1 | FRS-BB-499 |
| URS-BB-464 | When a reserved unit expires, its reservation ends and the alert says how many expired units were reserved for patients, so a replacement is reserved instead of the team believing blood is still held. | P1 | FRS-BB-500 |
| URS-BB-465 | A reserved unit whose only compatible crossmatch has expired is not shown as ready for issue on the patient chart or the issue desk. | P1 | FRS-BB-501 |
| URS-BB-466 | The dashboard says how many reserved units need a new crossmatch, so they are repeated before the ward asks for the blood. | P2 | FRS-BB-502 |
| URS-BB-467 | On the Ready to issue board, the units that can be issued now are listed first, with a line saying how many can be issued and how many need attention. | P2 | FRS-BB-503 |
| URS-BB-468 | A crossmatch cannot be recorded on an expired specimen, and when a reserved unit's crossmatch has expired the chart tells the user to repeat it on a current specimen and offers the crossmatch. | P1 | FRS-BB-504 |
| URS-BB-469 | After emergency release, the retrospective crossmatch can be recorded on the pre-transfusion specimen after it expires, as an exception with a reason and an authorizer that goes to supervisor review. | P1 | FRS-BB-505 |
| URS-BB-470 | A result arriving from an instrument or the HL7 interface is refused on a specimen that manual entry would refuse, including when it re-sends or replaces an earlier result. | P1 | FRS-BB-506 |
| URS-BB-471 | A verified result can be corrected, and the correction verified, after its specimen has expired, so a wrong value on the record can always be fixed. | P1 | FRS-BB-507 |
| URS-BB-472 | A result waiting for verification whose specimen expires soon says by when it must be verified and is listed ahead of other routine work, so it is not lost when the specimen expires. A pending correction can be worked from the worklist after the specimen expires. | P1 | FRS-BB-508 |
| URS-BB-473 | The dashboard says how many pending results must be verified before their specimen expires. | P2 | FRS-BB-509 |
| URS-BB-474 | The shift handoff records how many pending results must be verified before their specimen expires, so the next shift verifies them in time. | P2 | FRS-BB-510 |
| URS-BB-475 | The patient chart's Tests tab shows the same verify-before deadline as the worklist. | P3 | FRS-BB-511 |
| URS-BB-476 | The patient chart says a second ABO/Rh is on file only when issue would accept it, so staff are not told a second specimen is unnecessary when it is needed. | P1 | FRS-BB-512 |
| URS-BB-477 | On the unit chart, an issued unit is offered back to Available only when the facility return window and the storage location allow it, exactly as the return itself decides. | P2 | FRS-BB-514 |
| URS-BB-478 | When a specimen is edited on the chart, the expiration it proposes, and whether an override is needed, follow the same policy as the save, including the shorter window for a patient recently transfused or pregnant. An override's authorizer is always named by the user. | P1 | FRS-BB-515 |
| URS-BB-479 | A unit near expiry that is reserved for a patient says so, names the patient, and says to issue it first or reserve a replacement, before it expires. | P1 | FRS-BB-518 |
| URS-BB-480 | Changing an override exception (who may override a safety rule, whether it can be overridden, or switching it on or off) records why. | P1 | FRS-BB-520 |
| URS-BB-481 | Adding, changing, or switching a rule in the compatibility table in use records why; a draft table can be built freely. | P2 | FRS-BB-521 |
| URS-BB-482 | The issue gate follows the active compatibility table: a medical director can make a rule stricter for a component class there (for example platelet ABO mismatch a hard stop), and the table can never make a rule weaker than the built-in one. | P1 | FRS-BB-522 |
| URS-BB-483 | Changing who may do what (a user's roles, a role's permissions or security level) and letting someone act again (activating or unlocking an account) records why and what was there before. | P1 | FRS-BB-524 |
| URS-BB-484 | Emergency or massive-transfusion release can go ahead before a specimen is drawn, limited to group O red cells and group AB or A plasma, as an authorized override, and staff are prompted to collect a pre-transfusion specimen. | P1 | FRS-BB-525 |
| URS-BB-485 | An override authorizer who is not in the directory is never refused, and can be added to the directory as an outside provider so later overrides they authorize are recognized. | P2 | FRS-BB-528 |
| URS-BB-486 | An issue made on paper during downtime can be entered afterwards by a role that allows it, judged as of the time on the paper record, even if the unit or specimen has expired since. | P1 | FRS-BB-529 |
| URS-BB-487 | A facility can require that specimens are received only by scanning the tube in hand. | P2 | FRS-BB-530 |
| URS-BB-488 | Every facility setting the system reads is listed on Facility Policies, and the default it uses when the setting has never been saved is the default the page shows. | P1 | FRS-BB-534 |
| URS-BB-489 | For every closed interface error, staff can see who closed it, when, and why, whether it was closed by hand, by a replay, or by a later send. | P2 | FRS-BB-536 |
| URS-BB-490 | A transfusion reaction noticed after the transfusion was documented without one can be reported and investigated like one reported at the bedside. | P1 | FRS-BB-539 |
| URS-BB-491 | A quarantined unit goes back to stock only when the reason it is held allows it, and the quarantine board says what to do with each unit. | P1 | FRS-BB-543 |
| URS-BB-492 | When a reaction investigation closes, the provider records the reaction concluded and the treatment for future transfusions, each chosen from an admin list that always offers No reaction and No treatment. | P1 | FRS-BB-546 |
| URS-BB-493 | Staff can put special requirements on a patient chart, chosen from admin tables of unit typings, unit modifications, informational notes, and issue procedures. Typings and modifications apply to one unit category and are enforced at selection and issue; informational ones show as a banner. Each has a start date and an optional end date, on and after which it no longer applies. | P1 | FRS-BB-549, FRS-BB-550 |
| URS-BB-494 | Issuing several units to one patient (a cooler, an MTP round, a multi-unit order) does not require choosing the patient and destination again for each unit, and the desk offers the next unit; receiving them at the ward offers the rest of the cooler, and the bedside offers the next unit to start or complete. | P2 | FRS-BB-553, FRS-BB-554, FRS-BB-556, FRS-BB-557, FRS-BB-558, FRS-BB-559, FRS-BB-560, FRS-BB-565 |
| URS-BB-495 | When a unit is issued to or returned from a patient, the EHR is told, so bedside administration can match the unit it scans to the issue. | P2 | FRS-BB-555 |
| URS-BB-496 | Units nearing expiry are on the home screen of whoever handles inventory or issue, with the ones reserved for a patient called out. | P2 | FRS-BB-561, FRS-BB-562 |
| URS-BB-497 | Units still held for a patient after their reservation has ended are visible and can be released back to stock from the issue desk, with a reason. | P2 | FRS-BB-563 |
| URS-BB-498 | Minimum stock shows, beside each product's stock, how many open product orders are waiting for a unit, so staff see when demand outruns what is on the shelf. | P2 | FRS-BB-564 |
| URS-BB-499 | On the test worklist and the chart Tests tab, a result already entered and waiting for verification is shown as Verify, whoever or whatever entered it, so the second technologist finds it without opening each row. | P2 | FRS-BB-566, FRS-BB-567 |
| URS-BB-500 | The shift handoff tells the next shift how many results wait for verification, how many reservations are past their end time, and how many units are near expiry (and reserved). | P2 | FRS-BB-568 |
| URS-BB-501 | Before or at the start of an outage, the issue bench can print one sheet listing every patient the blood bank is working for, with what it needs to issue safely on paper: blood type and whether a second determination is on file, antibodies, special requirements, current specimens, and reserved and issued units. The print is audited. | P1 | FRS-BB-569, FRS-BB-573 |
| URS-BB-502 | After an outage, the downtime snapshot shows the results entered from paper that still wait for verification (and how many must be verified before their specimen expires), and reservations past their end time, with a link to each queue. | P2 | FRS-BB-570 |
| URS-BB-503 | The bench can scan a tube to see only that tube's pending tests, with the first one opened for entry, and after accepting a tube is offered its tests as the next step. | P2 | FRS-BB-571, FRS-BB-572 |
| URS-BB-504 | A user who verifies results sees on the home screen how many results wait for them to verify, and how many of those are due before their specimen expires, with one click to that list. | P2 | FRS-BB-574 |
| URS-BB-505 | The patient list shows each patient's current ABO/Rh, active antibodies, and how many special requirements are in effect, so the right patient and their risks are seen before the chart is opened. | P2 | FRS-BB-575, FRS-BB-576, FRS-BB-577, FRS-BB-578 |
| URS-BB-506 | Wherever a unit is reserved for a patient, the patient's special requirements are shown and checked, so a unit that cannot be issued to them is not reserved for them. | P1 | FRS-BB-579, FRS-BB-580, FRS-BB-605 |
| URS-BB-507 | A transfusion reaction workup tests a pre-transfusion specimen and a post-transfusion specimen. A setting maps each specimen to a Test Group; the investigator chooses or accessions each specimen on the investigation, its group is ordered on it, the tests are resulted and verified on the bench, and the investigation closes only when all of them are verified. | P1 | FRS-BB-581, FRS-BB-582, FRS-BB-583, FRS-BB-584, FRS-BB-586, FRS-BB-598 |
| URS-BB-508 | A transfusion reaction investigation can be printed on one sheet for review by the medical director and for the record, with the bedside transfusion record, the workup and its results, and the conclusion; the print is audited. | P2 | FRS-BB-585 |
| URS-BB-509 | When a tube is rejected, the bench is told which open orders now need a new specimen, and their lines say Recollect with the reason and offer accessioning a new tube. | P2 | FRS-BB-587, FRS-BB-588, FRS-BB-600, FRS-BB-632 |
| URS-BB-510 | Inventory staff can move a batch of units to one location by scanning each unit, without opening each unit, with the same checks and audit as a single transfer. | P2 | FRS-BB-589 |
| URS-BB-511 | Inventory staff can count a storage location by scanning its units and see what is missing, misplaced, or on a shelf against its record; the finished count is audited. | P2 | FRS-BB-590, FRS-BB-591, FRS-BB-595 |
| URS-BB-512 | Issuing staff can check a cooler before it leaves by scanning the units packed in it, and are shown any unit issued under another cooler or not issued at all; the finished check is audited. | P1 | FRS-BB-592, FRS-BB-593, FRS-BB-596, FRS-BB-597 |
| URS-BB-513 | Issuing staff can return the units of a cooler that comes back without re-finding each unit or retyping the reason, while every unit is still inspected on its own. | P2 | FRS-BB-594 |
| URS-BB-514 | When a patient is registered, staff are shown any active patient who may be the same person under another MRN, can open that chart instead, and must confirm a different person before a second chart is made; the confirmation is recorded. | P1 | FRS-BB-601, FRS-BB-602 |
| URS-BB-515 | A technologist can move from test to test on the worklist from the keyboard, with the cursor in the result entry, without any key saving or verifying a result. | P2 | FRS-BB-604 |
| URS-BB-516 | Inventory staff can see the expired units still recorded on a shelf and discard each by scanning it, with the expired reason and the usual discard checks, without opening each unit. | P2 | FRS-BB-606, FRS-BB-607, FRS-BB-608 |
| URS-BB-517 | Inventory staff can pack a return shipment to the supplier by giving the reason once and scanning each unit, with each return audited, and print the list of units returned. A unit's recorded return or missing reason is never replaced by a repeat action. | P2 | FRS-BB-609, FRS-BB-610 |
| URS-BB-518 | Supervisors can report test turnaround (minutes from order, and from tube receipt, to verification) per result and by month, priority, and test, with the average and longest, to see whether STAT work meets the facility's targets. | P3 | FRS-BB-611 |
| URS-BB-519 | A technologist can print, from the chart, a wallet card for a patient with clinically significant antibodies or special requirements, showing their blood type, antibodies, and requirements, so another hospital knows before transfusing; the print is audited. | P2 | FRS-BB-612 |
| URS-BB-520 | Administrators can review user access periodically: see when each person last signed in, find active accounts not used for a chosen number of days, and record the review (what was checked and decided) with the accounts and roles it covered. | P2 | FRS-BB-613 |
| URS-BB-521 | Ward staff can ask the blood bank to issue a reserved unit now, saying where it should go; the issue desk sees requested units first with the destination filled in, and the request and any cancellation (with a reason) are audited. | P1 | FRS-BB-614, FRS-BB-615, FRS-BB-616, FRS-BB-633 |
| URS-BB-522 | Staff placing an order in the chart start from the visit: its ordering location is filled in when the visit names one, and its attending provider is offered, so the order is not attributed to an arbitrary location or provider. | P1 | FRS-BB-620 |
| URS-BB-523 | Links between chart tabs and from the worklist land on what they name (the tube, the order, the visit's orders), so staff do not search for it again. | P1 | FRS-BB-622 |
| URS-BB-524 | A deviation is closed only with its corrective action recorded, a recorded corrective action is never blanked, and the deviation list shows what happened, who reported it, how long it has been open, and the most severe open items first. | P1 | FRS-BB-623, FRS-BB-624, FRS-BB-625, FRS-BB-626, FRS-BB-627 |
| URS-BB-525 | When the medical director allows it, a person other than the one who entered them can verify several routine results at once (plain negative antibody screens and DATs, ABO/Rh matching history), while every other result is verified one at a time and each verified result stays individually audited. | P1 | FRS-BB-631 |
| URS-BB-526 | Staff reviewing the audit trail can find a record's trail by scanning or typing its identifier (DIN, MRN, accession, order number) instead of an internal id, and open a unit's trail from the unit page. | P2 | FRS-BB-635 |
| URS-BB-527 | Staff placing an order are warned when a test on it is already ordered and still open for the patient, naming that order, so duplicate testing and extra draws are avoided without blocking a repeat that is intended. | P1 | FRS-BB-636 |
| URS-BB-528 | Staff opening a patient chart see the current visit (number, patient type, location, attending) in the header, and are told when more than one visit is open or none is. | P2 | FRS-BB-637 |
| URS-BB-529 | Staff can scan or type a visit or account number (from a requisition or wristband), or another recorded patient identifier, in the top-bar find box to open that patient, landing on that visit's orders and seeing whether the visit is still open. | P2 | FRS-BB-638 |
| URS-BB-530 | Staff finding a patient on the patient list or in the find box see where the patient is now (patient type and location of the current open visit), whether another visit is open, or that none is, so similar names can be told apart and blood goes to the right place. | P2 | FRS-BB-639 |
| URS-BB-531 | Staff choosing a patient at issue, crossmatch, or unit receipt see where the patient is (current open visit) in the patient picker, after the name and MRN, so the right patient is chosen and the destination is confirmed. | P2 | FRS-BB-640 |
| URS-BB-532 | Staff who keep or issue stock see on the home screen which products are below their minimum stock level, and by how much, without opening the Minimum stock page. | P2 | FRS-BB-641 |
| URS-BB-533 | The shift handoff tells the incoming shift how many products are below their minimum stock level, recorded with the handoff. | P2 | FRS-BB-642 |
| URS-BB-534 | Staff managing stock see how much of a shortage is already on submitted supplier orders that have not arrived, and a new supplier order drafts only what is still to order, so blood is not ordered twice. | P2 | FRS-BB-643 |
| URS-BB-535 | Staff managing stock see when a submitted supplier order has not arrived in the expected window, on the order, on Minimum stock, and on the home card, so a late delivery is chased before the shortage bites. | P2 | FRS-BB-644 |
| URS-BB-536 | An open alert says what is true now: a condition that still holds but changes (a shortage now on order, an order now late) updates the same alert rather than leaving its first wording or raising a second one, and a shortage covered by orders on time is information, not a warning. | P2 | FRS-BB-645 |
| URS-BB-537 | An alert someone acknowledged is shown again, open, when its condition becomes more severe (a covered shortage whose order is now late), so the change is not hidden behind the earlier acknowledgement, and that acknowledgement stays on record. | P2 | FRS-BB-646 |
| URS-BB-538 | A facility can require that a blood bank tube is accepted for testing only when who collected it is recorded, without blocking collection or receipt, and the accession form says so. | P2 | FRS-BB-647 |
| URS-BB-539 | A tube accessioned for a patient is linked to the visit it was drawn on (the order's visit, or the patient's only open visit), so visit-based checks and views count it, and it is never linked to another patient's visit. | P2 | FRS-BB-648 |
| URS-BB-540 | Staff accessioning a tube in the chart choose the visit it was drawn on, starting on the patient's only open visit and asked to choose when several are open, and see each tube's visit on the Specimens list. | P2 | FRS-BB-649 |
| URS-BB-541 | An administrator can define a numeric blood bank test with units, decimal places, a reportable range, a reference range, and critical limits, all optional and the facility's own. | P2 | FRS-BB-650 |
| URS-BB-542 | Staff entering a numeric result are refused a value outside the reportable range or with too many decimals, see it flagged L, H, LL, or HH against the reference range and critical limits, and are warned of a critical value; the flag is stored and sent to the EHR. | P1 | FRS-BB-651 |
| URS-BB-543 | An administrator can define a titer test (doubling dilution series, the phase read, the weakest grade counting toward the endpoint, and whether a score is calculated), and staff enter a reaction per dilution and get the endpoint and score worked out, with a warning when a reaction follows a negative dilution. | P1 | FRS-BB-652 |
| URS-BB-544 | Staff see a titer as 1:n and, on Test History, how it changed from the previous titer of the same test, in dilution steps; the EHR receives the titer as 1:n. | P2 | FRS-BB-653 |
| URS-BB-545 | The catalog ships example tests that show these result types and other common workups (antibody and ABO titers, fetal bleed quantitation, DAT with IgG and C3, elution, weak D panel, Rh/Kell phenotype) as inactive drafts for the medical director to review and activate. | P2 | FRS-BB-654 |
| URS-BB-546 | The EHR receives a numeric result's reference range with the value, units, and flag, so the result reads the same there as in the laboratory. | P2 | FRS-BB-655 |
| URS-BB-547 | An administrator can record the LOINC code of each test, chosen by the interface team, so the EHR receives a standard code with each result beside the local test code. | P2 | FRS-BB-656 |
| URS-BB-548 | An interface administrator can translate coded values (test and grouper procedure codes, race, ethnicity, patient class, sex, result flags and interpretations, and other LIS fields) between the LIS and the EHR, inbound, outbound, or both, for all interfaces or as one interface's overrides, with a reason for each change. | P1 | FRS-BB-657, FRS-BB-658 |
| URS-BB-549 | An order code from the EHR resolves to a test or a test grouper (the grouper winning when both match), its results go back under the grouper's procedure code, and an order code with no translation is held as an interface error instead of being filed. | P1 | FRS-BB-659 |
| URS-BB-550 | The patient's race and ethnicity and the visit's patient class are received from and sent to the EHR through the translations, shown and edited on the chart; values no translation covers are listed for the interface team to translate or dismiss. | P2 | FRS-BB-660, FRS-BB-661 |
| URS-BB-551 | An interface administrator can load translation rows from a spreadsheet or CSV file supplied by the EHR team, see which lines could not be read, and export a field's rows, without bypassing the review, reason, and audit of a save. | P2 | FRS-BB-662 |
| URS-BB-552 | An instrument administrator can translate, for each instrument, the order and result test codes, subtest codes, result values, interpretations, and error codes between the instrument and the LIS, with a reason, history, import, and export. | P1 | FRS-BB-663, FRS-BB-664 |
| URS-BB-553 | An instrument result whose test or subtest code has no translation, or whose test is not ordered on the specimen, is not filed (and never filed against another test); it waits in instrument failures and the code is listed for the interface team. | P1 | FRS-BB-665 |
| URS-BB-554 | An instrument error or flag code holds the result for review, posts it with the flag shown to the verifier, or is ignored, as each instrument's error code table sets for that code, with the code's meaning recorded and shown. | P1 | FRS-BB-666, FRS-BB-668 |
| URS-BB-555 | A result an instrument error code held can be posted after review, by someone who may verify results, with the reason recorded, so it is not retyped by hand; it still needs verification. | P1 | FRS-BB-667 |
| URS-BB-556 | Staff see from the home screen how many instrument results are held for an instrument error code, and can list just the open failures or just the held results, so a held result is reviewed without opening every failed message. | P2 | FRS-BB-669 |
| URS-BB-557 | Each manual result records the reagent lots in use for its test without extra steps, and staff can list every result tested with a lot (for a lot that fails QC or is recalled). | P1 | FRS-BB-670 |
| URS-BB-558 | The chart and the test worklist show the reagent lots recorded with each result, and the person entering a manual result is told when a reagent used for the test has no open lot or a recorded lot has no passed QC today, without being stopped. | P2 | FRS-BB-671, FRS-BB-672 |
| URS-BB-559 | When a reagent lot fails QC, staff are told how many results were tested with it since it last passed and can open exactly those results from the alert or the QC worklist. | P1 | FRS-BB-673 |
| URS-BB-560 | A verifier can record, result by result, that a result tested with a lot that failed QC was reviewed and what was found or done, so the remaining work is visible and the review is on record. | P1 | FRS-BB-674 |
| URS-BB-561 | The EHR can read verified blood bank test results through the FHIR API, coded with the test's LOINC code where the laboratory has recorded one, with numeric values, units, reference range, and flag, and with corrections and withdrawals marked. | P2 | FRS-BB-675 |
| URS-BB-562 | An administrator can let a test accept more than one specimen type, with one preferred type that prefills accession, so a specimen of any accepted type can be resulted without an override; order entry shows which types the selected tests accept and whether one tube suits them all. | P2 | FRS-BB-676, FRS-BB-677 |
| URS-BB-563 | The EHR can read each blood bank order's verified results as one report, marked partial until every test on the order is verified, then final, or corrected after a verified correction. | P2 | FRS-BB-678 |
| URS-BB-564 | The EHR can see which tube each blood bank result and report came from, and the tube's state (usable, rejected with its reason, expired, cancelled) and the time it stops being valid for testing. | P2 | FRS-BB-679 |
| URS-BB-565 | The shift handoff tells the next shift about open instrument failures (and results held for review), reagent lots whose QC failed (and results still to review), open HL7 errors, and unmapped interface values. | P2 | FRS-BB-680, FRS-BB-681 |
| URS-BB-566 | The person handing over sees what the handoff will carry while writing the note, before recording it. | P2 | FRS-BB-682 |
| URS-BB-567 | Each queue in a shift handoff opens the board where it is worked, safety items first, so the incoming technologist goes straight from the handoff to the work; the home screen names the open handoff's urgent items. | P2 | FRS-BB-683, FRS-BB-684 |
| URS-BB-568 | The reagent QC worklist reflects each lot's current state: a failure stays only until the lot passes again or is closed, and an expired lot still open is flagged to close and replace, including at result entry. | P1 | FRS-BB-685 |
| URS-BB-569 | A reagent lot cannot be received already expired or under a lot number still in use for that reagent, cannot be opened or tested once expired, and opening and closing a lot are audited; the lot list shows how many days each lot has left. | P1 | FRS-BB-686 |
| URS-BB-570 | When a reagent lot in use is within a week of expiry and no later lot of that reagent has been received, the bench is told to receive the next lot before testing must stop. | P2 | FRS-BB-687 |
| URS-BB-571 | Accessioning a specimen from the patient's Specimens tab names the open test orders still waiting for a specimen and the tube types they accept, starts on a type that suits them, and warns when the chosen type does not. | P2 | FRS-BB-688 |
| URS-BB-572 | A tube accessioned and accepted from the Specimens tab can be linked in the same step to the waiting test orders it suits, so their tests reach the worklist without a separate link for each order. | P2 | FRS-BB-689 |
| URS-BB-573 | When a collected tube is accepted later (pending-specimens worklist or the chart), the application offers to link it to the waiting test orders it suits in one click. | P2 | FRS-BB-690 |
| URS-BB-574 | A modification records the device it was performed on (irradiator, cell washer, thawer); an irradiation records whether the dose indicator confirmed it, never records a unit as irradiated when the indicator did not, and can be required by facility policy to name the irradiator and confirm the indicator. | P1 | FRS-BB-691 |
| URS-BB-575 | A product thawed in place expires after the thawed shelf life configured for its product code (not one fixed period for every product), never later than its frozen expiration, and the thaw prompt states that shelf life. | P1 | FRS-BB-692 |
| URS-BB-576 | A test added by a reflex rule records the verified result that added it, is marked on the worklist with that result, and the bench is told when a verify adds one. | P2 | FRS-BB-693 |
| URS-BB-577 | When the result that added a reflex test is later invalidated, or corrected to a value that no longer matches, the reflex test on the worklist says so and asks the bench to check whether it is still needed; it is not cancelled automatically. | P2 | FRS-BB-694 |
| URS-BB-578 | When the EHR sends several patient identifiers, the LIS files the patient under the one typed as the medical record number, not simply the first, and keeps the others (enterprise id, account, other facilities' numbers) so the patient can be found by them. | P1 | FRS-BB-695 |
| URS-BB-579 | A chart that arrives from the EHR with an identifier already on another chart is accepted, marked as a possible duplicate of that chart (on the chart, in the acknowledgment, in the audit), and paired on the Possible duplicates report with the reason; charts show their identifiers from other systems. | P1 | FRS-BB-696 |
| URS-BB-580 | An identifier marked as also on another chart opens that chart in one click, and merging the two charts leaves one copy of the identifier on the surviving chart. | P2 | FRS-BB-697 |
| URS-BB-581 | Whoever merges charts sees on the home screen how many charts may be duplicates, with pairs that share an identifier from another system called out, so a duplicate registered by the EHR is reviewed rather than found by chance. | P2 | FRS-BB-698 |
| URS-BB-582 | A reviewer can record, with a reason, that two charts on the Possible duplicates list are different people; the pair leaves the list (and the home count) until something new links the two charts. | P2 | FRS-BB-699 |
| URS-BB-583 | The blood bank can record an Rh immune globulin evaluation for a pregnancy event on the patient's chart (infant Rh, fetal bleed screen and quantitation, candidacy, vials recommended), see the facts on file beside it, and have a supervisor complete it; candidacy and dosing follow the facility procedure. | P2 | FRS-BB-700 |
| URS-BB-584 | Open RhIG evaluations across all patients are listed in one place and counted on the home screen, with those ready to complete called out, so none is left unfinished on a chart. | P2 | FRS-BB-701 |
| URS-BB-585 | The RhIG actually given (lot, vials, time, by whom) is recorded on the completed evaluation, so an RhIG lot can be traced to the patients who received it; a dose that differs from the recommendation is noted; a candidate not yet given RhIG stays on the RhIG list. | P2 | FRS-BB-702 |
| URS-BB-586 | For a recall, the blood bank can find every patient given an RhIG lot, and the patient timeline shows RhIG evaluations and doses with the other blood bank events. | P2 | FRS-BB-703 |
| URS-BB-587 | The shift handoff carries the RhIG evaluations still needing work, and how many are waiting to be given, linked to the RhIG list. | P2 | FRS-BB-704 |
| URS-BB-588 | Scanning an RhIG lot into the top-bar lookup opens who received it, as scanning any other identifier opens its record. | P3 | FRS-BB-705 |
| URS-BB-589 | The downtime patient sheet includes patients with an RhIG evaluation still needing work and says what is outstanding, so a dose due during an outage is not missed. | P2 | FRS-BB-706 |
| URS-BB-590 | The blood bank records by scan where each tube is stored (rack, shelf, position), sees it on the chart, and keeps every earlier place when a tube is moved, so a tube can be found again for repeat testing or a reaction workup. | P2 | FRS-BB-707 |
| URS-BB-591 | Where a tube is stored is shown where it is being looked for: on the top-bar lookup and on a transfusion reaction investigation's workup tubes. | P3 | FRS-BB-708 |
| URS-BB-592 | Scanning a rack or shelf shows every tube recorded there now, so the place can be checked against the system and a tube found in it. | P3 | FRS-BB-709 |
| URS-BB-593 | One storage place is one place however it is typed or scanned ("Rack 3", "rack3", "RACK-3"), and the places already in use are offered, so tubes are not split across misspelled places. | P3 | FRS-BB-710 |
| URS-BB-594 | RhIG evaluations ready for a verifier appear on the Supervisor queue with the other work a technologist cannot finish alone. | P3 | FRS-BB-711 |
| URS-BB-595 | When the last test on a tube is done and the tube has not been put away, the bench is offered to store it, with the tube carried to Store tubes. | P3 | FRS-BB-712 |
| URS-BB-596 | Stored tubes are discarded by scan, with a list of tubes past the facility's retention period; a tube still needed for an unfinished order or an open reaction investigation is kept, and an early discard needs a reason. | P2 | FRS-BB-713 |
| URS-BB-597 | Whoever stores tubes sees on the home screen how many stored tubes are due for discard, one click from the list. | P3 | FRS-BB-714 |
| URS-BB-598 | An unidentified emergency patient is registered in one step with a temporary identity, so testing and emergency release can start, and is merged into the identified patient's chart once known, with everything recorded on it. | P1 | FRS-BB-715 |
| URS-BB-599 | During emergency release, an unidentified patient is registered from the issue form and chosen there, without leaving the issue. | P1 | FRS-BB-716 |
| URS-BB-600 | Reserved units no longer needed (reservation ended, or crossmatch and specimen expired) are offered for release to stock together, reviewed and released with one reason, each audited. | P2 | FRS-BB-717 |
| URS-BB-601 | Units are shipped to another facility by scan, with the receiving facility kept on each unit, so a recall or lookback names who to notify. | P2 | FRS-BB-718 |
| URS-BB-602 | Recent shipments to other facilities are listed with their units, so what was sent where can be answered and the packing list printed again; facilities already shipped to are offered. | P3 | FRS-BB-719 |
| URS-BB-603 | An antibody reported by another facility is recorded with that facility and the date identified there, and the chart and antibody card show it as an outside report. | P2 | FRS-BB-720 |
| URS-BB-604 | An infant's chart is linked to the mother's chart, so each shows the other's ABO/Rh and antibodies, with maternal antibodies noted on the infant's chart. | P2 | FRS-BB-721 |
| URS-BB-605 | A delivery RhIG evaluation is offered the linked newborn's Rh from the chart, confirmed with one click; Link mother is offered on infants' charts. | P3 | FRS-BB-722 |
| URS-BB-606 | A newborn registered by the EHR with the mother's identifier is linked to the mother's chart automatically, without replacing a link made by staff. | P2 | FRS-BB-723 |
| URS-BB-607 | A shipment reference scanned or typed into the top-bar lookup opens that shipment; a shipped unit's lookup line and an outside antibody's timeline entry say where they went or came from. | P3 | FRS-BB-724 |
| URS-BB-608 | The top-bar lookup offers the user's recently opened charts as soon as it is focused, so returning to a patient needs no search. | P3 | FRS-BB-725 |
| URS-BB-609 | The shift handoff names unidentified patients still to be merged (as urgent) and stored tubes due for discard. | P2 | FRS-BB-726 |
| URS-BB-610 | When units issued under an earlier identity (an unidentified patient's temporary MRN) are still out after a merge, the chart and the identify step warn that the wristband may differ from the chart. | P1 | FRS-BB-727 |
| URS-BB-611 | A unit issued under an earlier MRN is marked on the In transit and Issued units boards and on the transfusion form, where the wristband is checked. | P1 | FRS-BB-728 |
| URS-BB-612 | The bench sees, across patients, every open blood order whose units are not all reserved, rush first, with what is still needed and the next step (collect a specimen or reserve units). | P1 | FRS-BB-729 |
| URS-BB-613 | Reserve N units from Blood orders to prepare opens the patient's reserve form with the order and a usable specimen already chosen. | P2 | FRS-BB-730 |
| URS-BB-614 | An order records when it is needed (surgery start, scheduled transfusion), entered on the chart or received from the EHR, and blood orders are prepared by it, with a passed time flagged. | P2 | FRS-BB-731 |
| URS-BB-615 | An open order's needed-by time is changed or cleared from the chart when a surgery moves, with the earlier time kept in the audit trail. | P3 | FRS-BB-732 |
| URS-BB-616 | The shift handoff names the blood orders still to prepare, urgent when a needed-by time has passed. | P2 | FRS-BB-733 |
| URS-BB-617 | The downtime patient sheet lists each patient's blood orders still to prepare, with what is needed and by when, and includes patients whose only open work is such an order. | P2 | FRS-BB-734 |
| URS-BB-618 | The reserve form says how many more units the chosen order needs, updated after each reservation, and when it is covered (with the way back to the worklist when it came from there). | P3 | FRS-BB-735 |
| URS-BB-619 | Supervisors can report blood order turnaround: minutes from order to the first unit reserved and issued, whether a unit was ready by the needed-by time, and averages by month and priority. | P3 | FRS-BB-736 |
| URS-BB-620 | From an order on the chart, staff can open the order's history: placed, each audited change with who and where, a passed needed-by time while open, its specimens, results, and its units from reservation to transfusion. | P2 | FRS-BB-737 |
| URS-BB-621 | An order number found in the find box, or chosen on Blood orders to prepare, opens that order's history on the chart without a further click. | P3 | FRS-BB-738 |
| URS-BB-622 | Blood orders to prepare shows each patient's active special transfusion requirements, so the technologist knows what the units must be before opening the chart. | P2 | FRS-BB-739 |
| URS-BB-623 | A patient's special transfusion requirement reads the same on every screen and printout, in plain words, with the antigen named. | P3 | FRS-BB-740 |
| URS-BB-624 | No button, field, or table runs past the edge of its card at a normal window width; a table too wide for its card scrolls inside it. | P3 | FRS-BB-741 |
| URS-BB-625 | When the facility sets a warning window, blood orders whose needed-by time is that close are marked as needed soon, with the minutes left, before the time passes. | P2 | FRS-BB-742 |
| URS-BB-626 | The shift handoff names the blood orders needed soon (within the facility's warning window), so the incoming shift sees them before their time passes. | P2 | FRS-BB-743 |
| URS-BB-627 | The issue desk shows when the order a reserved unit is for is needed, marks it passed or needed soon, and lists the most pressing first among units in the same state. | P2 | FRS-BB-744 |
| URS-BB-628 | When a blood order's specimen, or the crossmatch on a reserved unit, stops being valid before the order's needed-by time, the worklist and the issue desk say so, so a new specimen is drawn in time. | P2 | FRS-BB-745 |
| URS-BB-629 | When no usable specimen lasts until a blood order's needed-by time, the worklist's next step is to collect a new specimen rather than reserve units that could not be issued then. | P2 | FRS-BB-746 |
| URS-BB-630 | Scanning a transport cooler's label in the find box finds the cooler while its units are in transit and opens the cooler check with it. | P3 | FRS-BB-747 |
| URS-BB-631 | Every page opens and says there is nothing to show, rather than failing, when the server has no data for it or cannot answer. | P2 | FRS-BB-748 |
| URS-BB-632 | On the patient's Orders tab an open order's needed-by time reads as on the worklists: marked once it has passed, and needed soon with the minutes left inside the facility's warning window. | P3 | FRS-BB-749 |
| URS-BB-633 | The chart's antibody warning says which antibodies are known only from another facility's report, as the downtime sheet does. | P2 | FRS-BB-750 |
| URS-BB-634 | Wherever a patient's antibodies are listed in brief (patient list, find box, Blood orders to prepare, downtime sheet), one known only from another facility's report names that facility. | P3 | FRS-BB-751 |
| URS-BB-635 | The issue desk, the bench worklist, and the reaction investigation word a patient's antibodies as the chart does, naming an antibody known only from another facility's report. | P2 | FRS-BB-752 |
| URS-BB-636 | When a special requirement stops a reservation or an issue, the message names the requirement as the chart does, not by its catalog code. | P2 | FRS-BB-753 |
| URS-BB-637 | On the chart's reserve form, each order is offered once per product, and once an order is chosen only compatible units of that order's product are offered, with how many are in stock. | P2 | FRS-BB-754 |
| URS-BB-638 | A notice that applies to every unit on the issue desk's board (a facility setting) is said once, not repeated on each row. | P3 | FRS-BB-755 |
| URS-BB-639 | Dropdown choices, status badges, and status columns read as words ("Emergency release", "In process", "On hold"), never as code names. | P3 | FRS-BB-756 |
| URS-BB-640 | At result entry, a required reaction starts blank, and a result cannot be saved until every required reaction has been entered; no reaction is recorded as negative unless the technologist chose it. | P1 | FRS-BB-757 |
| URS-BB-641 | A crossmatch result starts unchosen on every entry screen, and a crossmatch with a positive reaction cannot be recorded as Compatible. | P1 | FRS-BB-758 |
| URS-BB-642 | No ABO/Rh interpretation or reaction is pre-filled on a typing form: bench result entry, the chart's ABO/Rh panel, and a unit retype (which must never take its interpretation from the label it confirms) start unchosen and refuse to save until entered. A check-cells reading is never counted toward a crossmatch suggestion. | P1 | FRS-BB-759 |
| URS-BB-643 | A blood type recorded by hand on the chart, and a unit's ABO/Rh entered at delivery receipt, start unchosen; a unit's type is never carried from the previous unit. | P1 | FRS-BB-760 |
| URS-BB-644 | Antibody identification panel reactions: a changed grade is audited with the grade it replaced; saving unchanged grades changes nothing, and does not clear an interpretation or supervisor review. | P2 | FRS-BB-761 |
| URS-BB-645 | An electronic crossmatch is recorded only against a specimen that is accepted, in date, and has its own verified negative antibody screen; eligibility shown on screens requires such a current specimen. The screen is read from results, never attested on a pre-ticked box. | P1 | FRS-BB-762 |
| URS-BB-646 | Finishing a transfusion (complete or document) requires an explicit answer to whether a reaction is suspected; "no reaction" is never recorded by default. | P1 | FRS-BB-763 |
| URS-BB-647 | Finishing a transfusion requires choosing how it ended (completed, stopped, or wasted); Completed is never recorded by default. | P2 | FRS-BB-764 |
| URS-BB-648 | When units expire while reserved for patients, the alert names each unit and patient and opens the blood orders to prepare, so replacements are reserved without searching. | P2 | FRS-BB-765 |
| URS-BB-649 | An order that needs units again because its reserved unit expired says so on Blood orders to prepare, naming the unit. | P3 | FRS-BB-766 |
| URS-BB-650 | Patient, order, and specimen timelines say in words what became of each reservation, including the reason when it was released or ended by the unit's expiry. | P3 | FRS-BB-767 |
| URS-BB-651 | An open massive transfusion protocol with no unit issued under it for the facility reminder time prompts staff to close it (banner and alert), without closing it or stopping issue. | P2 | FRS-BB-768 |
| URS-BB-652 | Every time shown on a screen is in the workstation's local time (a specimen's expiry above all); a date that is a date, not a moment, keeps its day. | P1 | FRS-BB-769 |
| URS-BB-653 | The Inventory search lists units still in stock by default, and a scanned or typed unit number finds any unit whatever its status. | P3 | FRS-BB-770 |
| URS-BB-654 | Discarding from the Near expiry board uses the same coded reason, comment, and second verifier as the unit page, after the actions that use the unit. | P2 | FRS-BB-771 |
| URS-BB-655 | On the Retype board, scanning a unit label opens that unit's retype entry. | P3 | FRS-BB-772 |
| URS-BB-656 | Each overdue final-disposition row offers the next step for that unit (document, complete, return, receive) without looking it up again. | P3 | FRS-BB-773 |
| URS-BB-657 | The final-disposition home card and board say how long the oldest unit, and each unit, has been past its window. | P3 | FRS-BB-774 |
| URS-BB-658 | The second ABO/Rh board says for each patient whether an ABO/Rh is already ordered, or orders one, and the home card names patients with nothing ordered. | P2 | FRS-BB-775 |
| URS-BB-659 | Unidentified patient charts left open past a facility reminder are named on the home screen with the oldest age, and each chart on Patients shows how long it has been open. | P3 | FRS-BB-776 |
| URS-BB-660 | Tubes due for discard are listed by place, so each rack or shelf is visited once, with how long each tube is past its date. | P3 | FRS-BB-777 |
| URS-BB-661 | The HL7 error queue and its home card say how long each error, and the oldest, has waited. | P2 | FRS-BB-778 |
| URS-BB-662 | Instrument messages show their date when not from today, and open failures (and the home card) say how long they have waited. | P2 | FRS-BB-779 |
| URS-BB-663 | A short time shown on a badge or status line names its day when it is not today. | P2 | FRS-BB-780 |
| URS-BB-664 | Every "collect a specimen" next step opens the patient's accession form, not only the Specimens tab. | P3 | FRS-BB-781 |
| URS-BB-665 | Release to stock never pre-selects a unit reserved for an order that is still open. | P2 | FRS-BB-782 |
| URS-BB-666 | Ward receipt, Return, and Transfusion take a scan as soon as they open. | P3 | FRS-BB-783 |
| URS-BB-667 | After a ward receipt or return is recorded, the form is ready for the next unit's scan and cannot resend the last one. | P2 | FRS-BB-784 |
| URS-BB-668 | The bedside reaction question takes the answer chosen, and after a transfusion is finished the form is ready for the patient's next unit. | P1 | FRS-BB-785 |
| URS-BB-669 | The bedside is warned before starting another unit for a patient whose transfusion reaction is under investigation. | P1 | FRS-BB-786 |
| URS-BB-670 | The issuing desk is warned, before a unit leaves the bank, that the patient has a transfusion reaction under investigation. | P1 | FRS-BB-787 |
| URS-BB-671 | Moving the cursor to a field that a click has just revealed never fails the click. | P2 | FRS-BB-788 |
| URS-BB-672 | The shift handoff tells the next shift about reactions under investigation for patients with units out or reserved. | P2 | FRS-BB-789 |
| URS-BB-673 | The reactions list and home card say when an open case's patient still has units issued or reserved. | P2 | FRS-BB-790 |
| URS-BB-674 | The patient chart says, on every tab, when a transfusion reaction is under investigation for the patient. | P1 | FRS-BB-791 |
| URS-BB-675 | A unit's expiration, and every other stored time, is shown in the workstation's local time unless labelled UTC; every yes/no choice takes the answer chosen. | P1 | FRS-BB-792 |
| URS-BB-676 | An issue records whether the patient's transfusion reaction was under investigation at the time, and the patient's product history shows it. | P2 | FRS-BB-793 |
| URS-BB-677 | A reaction investigation lists the units issued to the patient while it was open. | P2 | FRS-BB-794 |
| URS-BB-678 | The reaction report states the units issued while the investigation was open, or that there were none. | P3 | FRS-BB-795 |
| URS-BB-679 | Pending specimens takes a tube scan as soon as it opens and after the scan mode changes. | P3 | FRS-BB-796 |
| URS-BB-680 | Rejecting a tube offers the step to collect a new one for the patient. | P2 | FRS-BB-797 |
| URS-BB-681 | Choosing to reject a tube puts the cursor on the rejection reason. | P3 | FRS-BB-798 |
| URS-BB-682 | Opening an antibody workup does not ask for a panel lot when only one is in date, and says why it cannot open one when none is. | P3 | FRS-BB-799 |
| URS-BB-683 | A technologist reading a panel phase can set the cells left negative in one step, and sees which were set that way before saving. | P3 | FRS-BB-800 |
| URS-BB-684 | The development data has an antibody identification in progress, so the workup can be walked without opening one. | P3 | FRS-BB-801 |
| URS-BB-685 | A specificity typed into the interpretation is shown as it will post: the catalog antibody when the text names one, or plainly marked as outside the catalog. | P2 | FRS-BB-802 |
| URS-BB-686 | Supervisor review of an antibody workup is offered only when there is an interpretation to review, and tells the technologist who recorded it that another supervisor must accept it. | P2 | FRS-BB-803 |
| URS-BB-687 | Completing an antibody workup is offered only when it can complete; otherwise the card says whether it waits for the interpretation, for supervisor review, or for a new interpretation after a rejection. | P2 | FRS-BB-804 |
| URS-BB-688 | The shift handoff tells the next shift how many antibody workups are still open and how many wait for supervisor review. | P2 | FRS-BB-805 |
| URS-BB-689 | The home screen shows open antibody workups to those who record or review them, and names the workups that need more than their next routine step. | P2 | FRS-BB-806 |
| URS-BB-690 | Opening Modify Products from the menu puts the cursor in the source unit field so the first scan lands, without covering the page with the unit list. | P3 | FRS-BB-807 |
| URS-BB-691 | Opening Compatibility for a patient puts the cursor in the crossmatch unit field so the unit can be scanned straight away. | P3 | FRS-BB-808 |
| URS-BB-692 | Blood orders to prepare do not ask for a new draw while a tube for the patient is already drawn and on its way; they ask for it to be received. | P2 | FRS-BB-809 |
| URS-BB-693 | The chart header's no-current-specimen warning names a tube already drawn or received for the patient, so staff receive or accept it rather than drawing again. | P2 | FRS-BB-810 |
| URS-BB-694 | Linking a specimen to an order, with nothing yet linkable, names a tube already drawn or received for the patient instead of only saying to accession one. | P3 | FRS-BB-811 |
| URS-BB-695 | The chart header warns about electronic crossmatch only when it concerns this patient; a facility-wide switch-off is shown quietly, not as a warning on every chart. | P3 | FRS-BB-812 |
| URS-BB-696 | A test ordered from the EHR that repeats one the patient already has open is brought to the blood bank's attention, as it is for orders entered at the bench. | P2 | FRS-BB-813 |
| URS-BB-697 | Specimen and crossmatch expiry, ward receipt, reaction reporting, alert, and deviation times read in local time everywhere they are shown, as every other time does. | P1 | FRS-BB-814 |
| URS-BB-698 | Many alerts of one kind raised together read as one item in the inbox and can be acknowledged together, without hiding the alerts that stand alone. | P3 | FRS-BB-815 |
| URS-BB-699 | An administrator can design specimen labels for tubes and for aliquots, each its own label size, placing the barcode and patient and specimen data on a canvas that represents the label, and keep several designs with one default per purpose. | P2 | FRS-BB-816, FRS-BB-817 |
| URS-BB-700 | The print desk can print a specimen label on any active design, and print one label per aliquot on an aliquot design. | P2 | FRS-BB-818 |
| URS-BB-701 | An administrator can test print a specimen label design as it stands, saved or not, on screen or on a printer, without a real specimen and without a label that could pass for a patient. | P2 | FRS-BB-819 |
| URS-BB-702 | The label designer says when elements would overlap or text would run off the label when printed, and shows which ones. | P3 | FRS-BB-820 |
| URS-BB-703 | Results and charges that have not gone out to the EHR or billing are visible with why, and the home screen says when any have waited too long. | P2 | FRS-BB-821 |
| URS-BB-704 | The shift handoff tells the next shift how many outbound results and charges have not gone out. | P3 | FRS-BB-822 |
| URS-BB-705 | The blood bank records each outage worked on paper (start, end, what was down), so back-entry after recovery does not depend on anyone remembering the window, and paper times outside it are questioned. | P2 | FRS-BB-823 |
| URS-BB-706 | An outage left open after the system returns is surfaced on the home screen and the shift handoff until someone ends it. | P2 | FRS-BB-824 |
| URS-BB-707 | A specimen tube label always carries at least two patient identifiers; a design that does not cannot be saved or print new tube labels (OCD-080). | P1 | FRS-BB-825 |
| URS-BB-708 | A downtime back-entry dated outside every recorded outage is entered only with a reason, kept with the issue (OCD-081). | P2 | FRS-BB-826 |
| URS-BB-709 | Issuing or starting another unit while the patient's transfusion reaction is under investigation needs an override with the reason and who authorized it, reviewed later (OCD-078). | P1 | FRS-BB-827 |
| URS-BB-710 | A product thawed in an open system, or a pooled product, expires by its own thawed shelf life, and is not thawed until that shelf life is set (OCD-068). | P1 | FRS-BB-828 |
| URS-BB-711 | A shipment of units to another facility records the container, the packing temperature, who packed it and who receives it (OCD-072). | P2 | FRS-BB-829 |
| URS-BB-712 | An antibody reported by another facility is recorded with how the report was documented, is used for selection at once, and is shown as not yet confirmed until this laboratory confirms it (OCD-073). | P1 | FRS-BB-830 |
| URS-BB-713 | The bench sees which outside antibody reports are waiting for this laboratory to confirm them, from the home screen (OCD-073). | P2 | FRS-BB-831 |
| URS-BB-714 | An RhIG evaluation suggests the candidacy from the facts on file and calculates the vials from the fetal bleed quantitation with the facility's settings; the reviewer confirms both (OCD-069). | P2 | FRS-BB-832 |
| URS-BB-715 | When the facility turns on the neonatal rules, an infant's specimen collected during a visit is valid for the admission (OCD-074). | P2 | FRS-BB-833 |
| URS-BB-716 | During an infant's admission under the neonatal rules, the ABO/Rh tested on the admission specimen is not repeated for routine red-cell issue (OCD-074). | P2 | FRS-BB-834 |
| URS-BB-717 | During an infant's admission under the neonatal rules, group O red cells are issued without a crossmatch when the infant's antibody screen is negative (OCD-074). | P2 | FRS-BB-835 |
| URS-BB-718 | A weak D or partial D can be recorded for a patient and is treated as Rh negative when RhIG candidacy is suggested (OCD-069). | P2 | FRS-BB-836 |
| URS-BB-719 | The patient's product history says how each issue was entered: late, from a downtime paper record, outside every recorded outage, or to an infant without a crossmatch. | P3 | FRS-BB-837 |
| URS-BB-720 | Settings decided as policy but not yet entered are visible to administrators until entered. | P3 | FRS-BB-838 |
| URS-BB-721 | An outside antibody report is confirmed without retyping when this laboratory's reviewed antibody identification identifies the same antibody (OCD-073). | P3 | FRS-BB-839 |
| URS-BB-722 | The shift handoff tells the next shift how many units are overdue for a final disposition and how many outside antibody reports wait to be confirmed. | P3 | FRS-BB-840 |
| URS-BB-723 | The patient timeline shows an outside antibody's confirmation here, an infant's admission specimen, and how each issue was entered. | P3 | FRS-BB-841 |
| URS-BB-724 | The open RhIG list shows each evaluation's suggested decision and calculated dose beside what was recorded. | P3 | FRS-BB-842 |
| URS-BB-725 | A shipped unit's page shows how it was packed and the receiving contact, and a recall notification for a shipped unit names that contact. | P3 | FRS-BB-843 |
| URS-BB-726 | Print packing list gives a sheet for the one shipment (its facility, reference, packing details, receiving contact and units, with spaces for the receiver), not a print of the Ship units page. | P2 | FRS-BB-844 |
| URS-BB-727 | Active auto-thaw codes without an open-system or pooled thawed shelf life are named on the settings-to-enter home card, on Facility Policies and on Auto thaw products, before a thaw is refused for them. | P2 | FRS-BB-845 |
| URS-BB-728 | The thaw prompt states the shelf life that will apply for an open-system thaw and a pool, and refuses before confirming when that time is not set. | P2 | FRS-BB-846 |
| URS-BB-729 | Return to supplier lists recent returns and prints a return list for one return (reason, who and when, suppliers, units, spaces for the courier or supplier), not a print of the page. | P2 | FRS-BB-847 |
| URS-BB-730 | A recall by DIN recalls every component still here even when another component of the donation cannot be recalled (returned to the supplier, modified, expired), and names those with why. | P1 | FRS-BB-848 |
| URS-BB-731 | Recalled units not yet pulled are listed on an Inventory board and counted on a home card, with the recall reason, when and by whom, and whether the unit was issued. | P1 | FRS-BB-849 |
| URS-BB-732 | The shift handoff counts recalled units not yet pulled, urgent, opening the Recalled board, and keeps the count. | P2 | FRS-BB-850 |
| URS-BB-733 | A recalled unit found is scanned on the Recalled board to quarantine it for the recall, without opening its unit page. | P2 | FRS-BB-851 |
| URS-BB-734 | A unit recalled after it was issued is flagged on the issued list, refused at the bedside with the recall named, and returns to quarantine for the recall, never to stock. | P1 | FRS-BB-852 |
| URS-BB-735 | A unit recalled on its way to the ward is flagged on In transit and its ward receipt is refused with the recall named. | P1 | FRS-BB-853 |
| URS-BB-736 | A recalled unit on the ward is returned through Issue & Transfuse, not quarantined behind its open issue, and a unit quarantined while out stays in quarantine when its issue is returned. | P1 | FRS-BB-854 |
| URS-BB-737 | A unit reported damaged or missing while issued does not return to stock; no issuing step writes a status change the status rules do not allow. | P1 | FRS-BB-855 |
| URS-BB-738 | An EHR transfusion message for a unit no longer issued in the blood bank is held for review, not recorded over its status. | P1 | FRS-BB-856 |
| URS-BB-739 | A unit found by the top-bar lookup says why it is out of routine use (the recorded reason or where it was shipped). | P3 | FRS-BB-857 |
| URS-BB-740 | The issue gate's refusal for a unit status that cannot be issued says why and what to do next. | P3 | FRS-BB-858 |
| URS-BB-741 | The Recalled units to pull card says how long the oldest recall has waited and how many units are on the ward. | P3 | FRS-BB-859 |
| URS-BB-742 | The patient chart says when the patient received a unit from a recalled donation whose recipient notification is still open (for those who work lookback). | P2 | FRS-BB-860 |
| URS-BB-743 | OCD-083 option B: an EHR transfusion for a unit recalled, quarantined, damaged or missing is recorded, the unit keeps its status, and a supervisor reviews it from the supervisor queue. | P1 | FRS-BB-861 |
| URS-BB-744 | A transfusion reported over a unit's status says so on the patient's product history and timeline (with its review), and the supervisor card counts those waiting. | P2 | FRS-BB-862 |
| URS-BB-745 | A recall notifies the recipient of a component the EHR reported transfused over its status, and does not recall that component. | P1 | FRS-BB-863 |
| URS-BB-746 | A unit the EHR reported transfused over its status cannot be released, located, inspected, discarded or expired back into another status, and is not on the Quarantine or Discrepancy boards. | P1 | FRS-BB-864 |
| URS-BB-747 | The unit's Status history says when its transfusion was reported over its status, and the review. | P3 | FRS-BB-865 |
| URS-BB-748 | An antibody panel lot's antigram can be imported from a CSV or Excel file in a documented layout (filling the New lot form, nothing saved until Create), entered by hand, and downloaded as CSV with a blank template. | P2 | FRS-BB-866 |
| URS-BB-749 | An antibody panel lot's antigram can be corrected, with a reason, only before any workup uses the lot; the replaced cells are kept and the change audited before and after. Once a workup uses the lot the correction is refused and the lot is withdrawn and recreated instead. | P2 | FRS-BB-867 |
| URS-BB-750 | Panel lots expiring within the reagent warning window with no later lot of their kind, and no current primary panel lot (or no current selected-cell lot once one was used), are shown on the panel lots page, the antibody worklist and a home card, so the next lot is entered in time. | P3 | FRS-BB-868 |
| URS-BB-751 | Bench equipment is registered with the checks the facility schedules for each (interval set by the facility), each check is recorded passed or failed by the signed-in user, the checks due now are listed, and equipment is taken out of service and returned with a reason; all audited. | P2 | FRS-BB-869 |
| URS-BB-752 | Equipment checks to do are counted on a home card, and a modification whose device is registered equipment out of service or retired is refused. | P2 | FRS-BB-870 |
| URS-BB-753 | The shift handoff records the equipment checks to do (failed or overdue counted apart) and the equipment out of service, each linking to Equipment. | P3 | FRS-BB-871 |
| URS-BB-754 | Each piece of equipment's check history (every check performed, including checks no longer scheduled) is shown and downloaded as a CSV log for inspection. | P3 | FRS-BB-872 |
| URS-BB-755 | Equipment details and a scheduled check's name, interval and instructions can be changed with a reason, audited, keeping the check's records; the code does not change. | P3 | FRS-BB-873 |
| URS-BB-756 | A reagent code is used once in the register; a reagent is renamed with a reason, retired with a reason once no lot is received or open, and restored; all audited. | P3 | FRS-BB-874 |
| URS-BB-757 | A received or open reagent lot's number or expiry entered wrongly is corrected with a reason, audited before and after; a closed lot is not corrected. | P3 | FRS-BB-875 |
| URS-BB-758 | On the Equipment page a check is stopped, and equipment retired and restored, each with a reason; retired equipment is listed on request. | P3 | FRS-BB-876 |
| URS-BB-759 | The Equipment page lists checks on equipment in service falling due within 7, 30 or 90 days, soonest first. | P3 | FRS-BB-877 |
| URS-BB-760 | From the bench worklist, a tube is accessioned for an order waiting for one and linked to it in one step (no second order); stored panel results read as types and reactions, not stored data; an ABO/Rh saved for a second person's verification is labelled so. | P2 | FRS-BB-878 |
| URS-BB-761 | A blood order whose accepted tube has no type and screen ordered says to order one on that tube and opens the order prefilled; a unit whose crossmatch expired is crossmatched again on a current linked specimen from the issue desk, and a specimen not linked to the order is refused by name. | P1 | FRS-BB-879 |
| URS-BB-762 | Bedside vital signs (temperature, pulse, blood pressure, respiratory rate) are optionally recorded before and after a transfusion, mistyped values refused, kept on the transfusion record, and shown in the reaction case and report with the temperature change. | P2 | FRS-BB-880 |
| URS-BB-763 | Instrument reaction grades post as the analyzer sent them; a rule comparing a value with a number never matches text that is not a number; two instrument readings for one panel subtest that differ are both shown to the verifier. | P1 | FRS-BB-881 |
| URS-BB-764 | RhIG lots are registered as received (lot, product, expiry, vials) and retired with a reason; once any is registered, RhIG given must name a registered, active lot in date when given, and vials given are counted. | P1 | FRS-BB-882 |
| URS-BB-765 | An inbound HL7 message from a sender with no interface endpoint set up uses the translations for all interfaces. | P2 | FRS-BB-883 |
| URS-BB-766 | Daily reagent QC for all open lots is entered on one table and recorded in one step, with the last expected value offered on request and failures named. | P2 | FRS-BB-884 |
| URS-BB-767 | A unit received with a scanned ISBT 128 DIN is stored under its 13-character DIN. | P1 | FRS-BB-885 |
| URS-BB-768 | A divided unit is identified by scan in a stock count, a move, or a cooler check from its unit number followed by its product code label. | P1 | FRS-BB-886 |
| URS-BB-769 | A unit is not received into a storage location that does not take its component, and a stock count marks a unit recorded in such a location. | P1 | FRS-BB-887 |
| URS-BB-770 | The crossmatch status at issue is shown in words on the ward receipt, return, transfusion and retrospective crossmatch forms and the chart's product history. | P3 | FRS-BB-888 |
| URS-BB-771 | Antigen names on the antigram read as written: case kept (C and c) and Fya, Jkb for codes stored in capitals; DAT choices and workup status read in words. | P1 | FRS-BB-889 |
| URS-BB-772 | Antibody identification assistance states, for a possible specificity, the reactive antigen-positive and non-reactive antigen-negative cells and the probability of the pattern by chance. | P2 | FRS-BB-890 |
| URS-BB-773 | A DAT workup records the polyspecific, anti-IgG, anti-C3 and control reactions with grades, refusing grades that do not match the DAT result. | P1 | FRS-BB-891 |
| URS-BB-774 | The chart's DAT / Elution tab opens for a patient with workups on file. | P1 | FRS-BB-892 |
| URS-BB-775 | Coolers in transit show their ward receipt due time and are marked overdue once it passes. | P2 | FRS-BB-893 |
| URS-BB-776 | An instrument result whose patient ID is not the specimen's patient is not posted and waits for review. | P1 | FRS-BB-894 |
| URS-BB-777 | The instrument simulator sends the message it previewed. | P3 | FRS-BB-895 |
| URS-BB-778 | A verified result is sent to the EHR automatically when an outbound results interface is enabled, unless the facility turns this off. | P1 | FRS-BB-896 |
| URS-BB-779 | The crossmatch and transfusion counts for the C:T ratio are reported by month and product. | P2 | FRS-BB-897 |
| URS-BB-780 | Billing trigger, result status and result source read in words. | P3 | FRS-BB-898 |
| URS-BB-781 | The downtime patient summary and antibody card state the antigen-negative red cells the issue check requires for the patient's clinically significant antibodies. | P1 | FRS-BB-899 |
| URS-BB-782 | A successful patient merge is confirmed on the chart. | P3 | FRS-BB-900 |
| URS-BB-783 | A modification records where its result goes; a thawed unit is never left in or sent to a freezer. | P1 | FRS-BB-901 |
| URS-BB-784 | Units offered for a patient show their product, and the compatible count is given by product. | P2 | FRS-BB-902 |
| URS-BB-785 | A supplier order can be started for a patient and carry lines with Rh, special requirements and the patient they are for, exported for the supplier. | P1 | FRS-BB-903 |
| URS-BB-786 | Seeded products carry the attributes their names state, so special requirements can be met. | P1 | FRS-BB-904 |
| URS-BB-787 | A unit reserved without a blood order can be crossmatched against the patient's one open blood order; otherwise the user is told how to proceed. | P2 | FRS-BB-905 |
| URS-BB-788 | A blood order placed on the chart can ask for more than one unit of a product. | P1 | FRS-BB-906 |
| URS-BB-789 | A reaction investigation records the bag culture and the blood supplier notification, and lists the other units from the implicated donation. | P1 | FRS-BB-907 |
| URS-BB-790 | A DIN lookback names each component's product and current location. | P2 | FRS-BB-908 |
| URS-BB-791 | The shift handoff hands over units a ward has asked to be sent, as urgent. | P2 | FRS-BB-909 |
| URS-BB-792 | The RhIG queue shows when each open candidate's RhIG is to be given by, from a facility window, and marks one past it. | P1 | FRS-BB-910 |
| URS-BB-793 | After a storage temperature excursion the units stored at the location can be listed from the excursion; inventory can be searched by location. | P1 | FRS-BB-911 |
| URS-BB-794 | Deviations name their related record (unit number, patient, accession, location and reading), not an internal id. | P3 | FRS-BB-912 |
| URS-BB-795 | A storage excursion warns when the units stored there will be quarantined automatically. | P1 | FRS-BB-913 |
| URS-BB-796 | Units quarantined by one storage temperature excursion can be released together after review, with one second verifier, each audited; the quarantine board names reasons in words. | P2 | FRS-BB-914 |
| URS-BB-797 | Results tested with a reagent lot while its QC was failing stay to review after a repeat QC passes, until each is reviewed; stored ABO/Rh values read as the type. | P1 | FRS-BB-915 |
| URS-BB-798 | An order cancelled or discontinued by the EHR is refused while units are reserved for it; otherwise it keeps the EHR's reason and cancels only test lines without a verified result. | P1 | FRS-BB-916 |
| URS-BB-799 | A quarantined unit is not released while its storage location is still out of range. | P1 | FRS-BB-917 |
| URS-BB-800 | A unit reserved on the Compatibility page is linked to the patient's open order for the product; time columns are labelled as what they show. | P2 | FRS-BB-918 |
| URS-BB-801 | A reserved unit released from quarantine stays reserved; only a quarantined unit can be released. | P1 | FRS-BB-919 |
| URS-BB-802 | A phased antibody screen reads as cell and phase ("Cell1 AHG:1+"), not its stored key. | P3 | FRS-BB-920 |
| URS-BB-803 | The instrument simulator's result records place the completion time and instrument where the instrument does (ASTM E1394 R.13, R.14). | P2 | FRS-BB-921 |
| URS-BB-804 | An instrument result keeps the analyzer and completion time, and the verifier sees them and any instrument flag on the Test worklist. | P1 | FRS-BB-922 |
| URS-BB-805 | The supervisor queue names quarantine reasons in words, offers release only where the quarantine board allows it, and names an override's unit and patient. | P2 | FRS-BB-923 |
| URS-BB-806 | The print job list names what each label was for and when it was printed, not internal ids. | P3 | FRS-BB-924 |
| URS-BB-807 | The downtime patient summary names an unverified ABO/Rh result that disagrees with the type on file, marks lapsed reservations, and gives order priority in words. | P1 | FRS-BB-925 |
| URS-BB-808 | The demo data links its crossmatches to their orders, so blood utilization shows ordering location and provider. | P3 | FRS-BB-926 |
| URS-BB-809 | Equipment check due dates and daily reagent QC count the facility's calendar days, not UTC days. | P1 | FRS-BB-927 |
| URS-BB-810 | A RhIG lot and an antibody panel lot are good through their expiry date on the facility's calendar. | P1 | FRS-BB-928 |
| URS-BB-811 | The top-bar lookup finds a reagent lot by its number and opens it on Reagent QC; order hits read in words. | P2 | FRS-BB-929 |
| URS-BB-812 | The post-transfusion tube of a reaction investigation can be accessioned from the investigation with the identifiers on its label. | P1 | FRS-BB-930 |
| URS-BB-813 | A transfusion reaction workup on an expired pre-transfusion tube is not cancelled by the specimen expiry sweep. | P1 | FRS-BB-931 |
| URS-BB-814 | After a result is saved, the worklist opens a test still open on the same tube or for the same patient before moving to another patient. | P3 | FRS-BB-932 |
| URS-BB-815 | A test comment is saved only when it changed; clearing it says so. | P3 | FRS-BB-933 |
| URS-BB-816 | The dashboard's temperature excursions count only those still out of range; an excursion back in range says so. | P2 | FRS-BB-934 |
| URS-BB-817 | Issue, receipt, return and transfusion forms give unit and crossmatch expiry in local time, as the lists do; issue type and appearance read in words. | P2 | FRS-BB-935 |
| URS-BB-818 | A date of birth or sex changed by the EHR on a patient the blood bank holds raises a warning naming the patient's current tubes. | P1 | FRS-BB-936 |
| URS-BB-819 | Changing a patient's date of birth or sex on the chart requires a reason and alerts the blood bank like an EHR change. | P1 | FRS-BB-937 |
| URS-BB-820 | A new order picks no ordering location by itself when the visit's place matches none; the second ABO/Rh order starts on a new specimen. | P2 | FRS-BB-938 |
| URS-BB-821 | A follow-up with the supplier on an overdue order is recorded, with a promised arrival that becomes its due time. | P2 | FRS-BB-939 |
| URS-BB-822 | The in-transit list leaves out units whose transfusion has been documented. | P3 | FRS-BB-940 |
| URS-BB-823 | A chart that may duplicate another says so, naming the other chart and its blood bank history. | P1 | FRS-BB-941 |
| URS-BB-824 | The audit trail's date filters count local days, and its rows name patients, units, specimens and orders. | P3 | FRS-BB-942 |
| URS-BB-825 | The temperature history report and the Utilization report take local dates. | P3 | FRS-BB-943 |
| URS-BB-826 | Report date filters include the whole of the To day in local time, and report results show local times under column names. | P2 | FRS-BB-944 |
| URS-BB-827 | Report month columns are the facility's local months, and seeded discards carry a discard date. | P3 | FRS-BB-945 |
| URS-BB-828 | The RhIG queue says when no give-by time is shown because the facility window is not set, and how long ago the event was. | P2 | FRS-BB-946 |
| URS-BB-829 | The instrument session log hides routine listener starts, shows a listener that could not start, and filters to warnings and errors or one instrument. | P3 | FRS-BB-947 |
| URS-BB-830 | Discard expired says whether a second verifier is required before the first scan, and holds a scan with none chosen. | P3 | FRS-BB-948 |
| URS-BB-831 | The Expired on shelf card says how long the oldest unit has been expired and where the units are. | P3 | FRS-BB-949 |
| URS-BB-832 | Ready to issue lets the desk cancel a ward request with a reason, and says when a lapsed unit is held only by a ward request. | P2 | FRS-BB-950 |
| URS-BB-833 | Dates and times are typed in local time on every form (specimen collection and expiry, RhIG event and given, reagent lot expiry, delivery order and unit expiry). | P1 | FRS-BB-951 |
| URS-BB-834 | A reaction investigation lists every step still due before close, not only the next one. | P2 | FRS-BB-952 |
| URS-BB-835 | An ADT message never moves another patient's visit to the patient it names; it is refused with nothing applied. | P1 | FRS-BB-953 |
| URS-BB-836 | An order message naming another patient's order number is refused with nothing applied: it neither cancels that order nor is skipped as already existing. | P1 | FRS-BB-954 |
| URS-BB-837 | HL7 message times are read with their stated UTC offset and seconds; a merged-away MRN on a transfusion message is followed to the surviving chart. | P1 | FRS-BB-955 |
| URS-BB-838 | The instrument simulator stamps results with the local clock, as an analyzer does. | P3 | FRS-BB-956 |
| URS-BB-839 | Reagent QC alerts name the kind of work in words. | P3 | FRS-BB-957 |
| URS-BB-840 | A transfusion charted afterwards takes its start and stop times from the record, not the time it is charted. | P1 | FRS-BB-958 |
| URS-BB-841 | Open lookback notifications show when they were opened and how long they have waited, and a notify-by date once the facility sets one. | P2 | FRS-BB-959 |
| URS-BB-842 | Recipient traceback names units with no DIN recorded and does not report "none found" for donations it could not search. | P1 | FRS-BB-960 |
| URS-BB-843 | Search results, timelines, the supervisor queue and refusal messages show times in local time. | P2 | FRS-BB-961 |
| URS-BB-844 | "Today" for a patient's age, a date of birth, an RhIG lot's expiry, an outside antibody report, and ISBT product-code retirement is the facility's day. | P2 | FRS-BB-962 |
| URS-BB-845 | The shift handoff carries the day's reagent QC still to do and QC to review. | P2 | FRS-BB-963 |
| URS-BB-846 | The shift handoff carries second ABO/Rh due and the supervisor queue. | P3 | FRS-BB-964 |
| URS-BB-847 | A cooler shows what its last finished check found, who did it and when, on its badge and on the cooler check. | P2 | FRS-BB-965 |
| URS-BB-848 | A deviation records its root cause and FDA reportability determination (BPDR), with the report date and number. | P2 | FRS-BB-966 |
| URS-BB-849 | Equipment names the tests it is used for, and the test worklist warns when such equipment is out of service or overdue for a check. | P2 | FRS-BB-967 |
| URS-BB-850 | A hand-entered result records the equipment used for its test and its condition, warning when it was out of service or due a check. | P2 | FRS-BB-968 |
| URS-BB-851 | Equipment lists the results tested on it, with patient, specimen and its condition then. | P2 | FRS-BB-969 |
| URS-BB-852 | No date default or check takes "today" from the UTC date. | P3 | FRS-BB-970 |
| URS-BB-853 | Month columns in the SQL reporting views are local months. | P3 | FRS-BB-971 |
| URS-BB-854 | A transfused-unit charge is dated when the transfusion happened, and a unit issue or transfusion is charged once per issue. | P2 | FRS-BB-972 |
| URS-BB-855 | The antibody card names the issuing blood bank and its telephone. | P2 | FRS-BB-973 |
| URS-BB-856 | Each HL7 interface states whether its times without a UTC offset are facility local or UTC, for inbound and outbound (OCD-088). | P1 | FRS-BB-974 |
| URS-BB-857 | The lookback physician notification is due within 84 days of opening, for every lookback type (OCD-089). | P2 | FRS-BB-975 |
| URS-BB-858 | A Major or Critical deviation cannot be closed without an FDA reportability determination (OCD-090). | P1 | FRS-BB-976 |
| URS-BB-859 | Naming a device for a modification says when one of its equipment checks needs action. | P2 | FRS-BB-977 |
| URS-BB-860 | A shipment's packing temperature outside the container's validated range is named and recorded with each unit shipped. Superseded 2026-12-18 by URS-BB-1172: such a shipment is refused and its units quarantined. | P2 | FRS-BB-978 |
| URS-BB-861 | A supplier delivery completed short of or over its packing list records why. | P2 | FRS-BB-979 |
| URS-BB-862 | An instrument's own QC sample results are recognised and filed as QC, not as failures and not to a patient. | P2 | FRS-BB-980 |
| URS-BB-863 | A hand-entered result tested earlier than it is entered keeps when it was tested. | P2 | FRS-BB-981 |
| URS-BB-864 | A transfusion reaction investigation records the imputability and the hemovigilance report. | P2 | FRS-BB-982 |
| URS-BB-865 | Results, crossmatches and issues done on paper while a specimen was acceptable can be entered after it expires, on the terms of OCD-091. | P1 | FRS-BB-983 |
| URS-BB-866 | A storage location whose temperature reading is overdue under the facility's interval is shown and counted. | P2 | FRS-BB-984 |
| URS-BB-867 | The supervisor queue says how long each quarantined unit has been held and when it expires, soonest to expire first. | P2 | FRS-BB-985 |
| URS-BB-868 | Inventory search marks units stored where their location does not take the component. | P2 | FRS-BB-986 |
| URS-BB-869 | The supervisor queue says since when each missing or damaged unit has been so, longest first. | P3 | FRS-BB-987 |
| URS-BB-870 | The unit picker does not count units not confirmed antigen-negative as compatible with the patient's antibodies. | P1 | FRS-BB-988 |
| URS-BB-871 | Inventory can be searched for units typed negative for chosen antigens. | P1 | FRS-BB-989 |
| URS-BB-872 | Daily reagent QC records each of the reagent's controls, and a lot is due until every control is read. | P1 | FRS-BB-990 |
| URS-BB-873 | An excursion quarantine alert says how many units are still held and closes when none is. | P2 | FRS-BB-991 |
| URS-BB-874 | The expired-units alert says how many of its units are still to remove and closes when none is. | P3 | FRS-BB-992 |
| URS-BB-875 | The HL7 message log can be searched by patient, order, unit or control id and filtered by type, direction and status. | P2 | FRS-BB-993 |
| URS-BB-876 | Instrument messages can be searched by specimen, patient id or message text, older ones included. | P2 | FRS-BB-994 |
| URS-BB-877 | A deviation records its owner and due date, and overdue deviations are shown and counted. | P2 | FRS-BB-995 |
| URS-BB-878 | The patient search takes a name as written (last, first) and a date of birth. | P2 | FRS-BB-996 |
| URS-BB-879 | The top-bar lookup finds a patient by name and date of birth. | P2 | FRS-BB-997 |
| URS-BB-880 | An issue charge for a unit returned unused is flagged in the billing review queue. | P2 | FRS-BB-998 |
| URS-BB-881 | A component label is not printed or reprinted for a unit that has expired or is no longer in stock. | P1 | FRS-BB-999 |
| URS-BB-882 | The shift handoff hands over storage temperature (out of range, back in range to close, readings due) and overdue deviations. | P1 | FRS-BB-1000 |
| URS-BB-883 | The downtime patient summary carries the patient's prior transfusion reactions and whether a workup is still open. | P1 | FRS-BB-1001 |
| URS-BB-884 | A minimum stock level can be set for one Rh(D) type as well as one ABO group (for example O negative), counted, alerted and ordered for that group. | P1 | FRS-BB-1002 |
| URS-BB-885 | The test worklist marks STAT and urgent tests not yet verified that are past the facility's turnaround target, lists them first, and the home card counts them. | P1 | FRS-BB-1003 |
| URS-BB-886 | A patient's death sent by the EHR (ADT PID-29/PID-30) is recorded on the chart and shown, and the blood bank is alerted with the units still reserved for the patient. | P1 | FRS-BB-1004 |
| URS-BB-887 | A patient recorded as deceased is marked in the patient list, in every patient picker, and on the issue form. | P1 | FRS-BB-1005 |
| URS-BB-888 | Reagent QC shows the QC samples the instruments reported in the last 24 hours with what they read, for the tech recording QC. | P1 | FRS-BB-1006 |
| URS-BB-889 | An infant's chart offers, in one step, the antigen-negative requirement for each of the mother's clinically significant antibodies the infant is not yet covered for. | P1 | FRS-BB-1007 |
| URS-BB-890 | Adding a maternal antigen-negative requirement from the infant's chart confirms it, and names reserved units that do not meet it. | P2 | FRS-BB-1008 |
| URS-BB-891 | The reaction board shows when each reaction was reported and how long an investigation still due has been open; the home card names the oldest. | P2 | FRS-BB-1009 |
| URS-BB-892 | A patient line on a supplier order shows what the patient's units must meet now, and an Unknown group or Rh cannot be ordered. | P1 | FRS-BB-1010 |
| URS-BB-893 | A unit cannot be received or expected with an unknown ABO group or Rh(D). | P1 | FRS-BB-1011 |
| URS-BB-894 | The bedside can confirm the patient's consent to transfusion when starting or documenting a transfusion; the facility can require it. | P1 | FRS-BB-1012 |
| URS-BB-895 | Lookback recipient notifications still due are a home card and a shift handoff item, naming those past notify-by. | P1 | FRS-BB-1013 |
| URS-BB-896 | Each release before testing was complete is listed until the physician's signed statement of urgency is recorded (who signed, when received). | P1 | FRS-BB-1014 |
| URS-BB-897 | A product order line can ask for a volume in mL (an aliquot) instead of a whole unit, shown on the order and on Blood orders to prepare. | P1 | FRS-BB-1015 |
| URS-BB-898 | A blood product order from the EHR (ORM/OML with a product code) creates a blood order with the units or volume asked for. | P1 | FRS-BB-1016 |
| URS-BB-899 | The emergency releases report states whether each release's physician statement of urgency was received and from whom. | P2 | FRS-BB-1017 |
| URS-BB-900 | A report lists RhIG evaluations and doses given (lot, vials, who, hours from the event) for a period. | P2 | FRS-BB-1018 |
| URS-BB-901 | A verified neonatal type and screen (or any ABO/Rh test set to contribute to the type history) puts the type on the patient's chart. | P1 | FRS-BB-1019 |
| URS-BB-902 | A neonatal type is flagged when it disagrees with the type on file and cannot be verified by the person who entered it, as ABO/Rh is. | P1 | FRS-BB-1020 |
| URS-BB-903 | Merging charts moves lookback notifications, massive transfusion activations and special-order lines to the surviving chart, and undoing it moves them back. | P1 | FRS-BB-1021 |
| URS-BB-904 | A merge is refused while both charts have an active massive transfusion protocol. | P2 | FRS-BB-1022 |
| URS-BB-905 | A unit that has left the blood bank is not shown as being in its last storage location. | P2 | FRS-BB-1023 |
| URS-BB-906 | One alert per storage location says how many units are still quarantined after an excursion, not one per quarantine run. | P2 | FRS-BB-1024 |
| URS-BB-907 | Messages shown on screen and the printed downtime sheet give times in local time, as the pages do; text saved with a record keeps UTC and says so. | P2 | FRS-BB-1025 |
| URS-BB-908 | An outbound message is sent only to an interface of its kind (or one listing its message type), never to another system's interface. | P1 | FRS-BB-1026 |
| URS-BB-909 | Disabling an outbound interface stops sending on it; queued messages wait until it is enabled. | P1 | FRS-BB-1027 |
| URS-BB-910 | Equipment out of service is not recorded as used for a new result; when none of a kind named for the test is in service, the result says so. | P2 | FRS-BB-1028 |
| URS-BB-911 | The pending ABO/Rh retype board shows each unit's expiry and time waiting, and lists units soonest-expiring first with outdated units last. | P3 | FRS-BB-1029 |
| URS-BB-912 | A reagent QC worklist row to review shows the QC day, expected and observed reactions and pass/fail; an overdue lot shows its last QC day. | P2 | FRS-BB-1030 |
| URS-BB-913 | The overdue final-disposition board shows where each unit was sent, its cooler, to whom, and whether the ward received it. | P2 | FRS-BB-1031 |
| URS-BB-914 | Store tubes lists received tubes with no storage place that were not discarded, oldest first, so every tube is put away or discarded. | P2 | FRS-BB-1032 |
| URS-BB-915 | The operational hold board shows how long each unit has been on hold and who held it, longest held first. | P3 | FRS-BB-1033 |
| URS-BB-916 | Units on operational hold are on the supervisor queue (inventory release) with the reason and time held, and the home card names them. | P2 | FRS-BB-1034 |
| URS-BB-917 | A recent pregnancy is recorded with its actual date (not the day it is entered), can be cleared, and an impossible date is refused. | P2 | FRS-BB-1035 |
| URS-BB-918 | Reagent QC for any period can be listed, printed and exported (reagent, lot, control, expected/observed, pass/fail, performer, reviewer). | P2 | FRS-BB-1036 |
| URS-BB-919 | Equipment checks across all equipment for any period can be listed, printed and exported. | P3 | FRS-BB-1037 |
| URS-BB-920 | The instrument message list shows each open failure's reason and patient on the row and marks a failure repeated for the same specimen and reason. | P3 | FRS-BB-1038 |
| URS-BB-921 | The open deliveries board says how many units are still to enter or that a delivery is ready to complete, how long it has been open, and offers Review and complete. | P3 | FRS-BB-1039 |
| URS-BB-922 | Units waiting for their ABO/Rh confirmation retype are counted on the home dashboard (Bench) and the shift handoff, with the oldest wait and next expiry. | P2 | FRS-BB-1040 |
| URS-BB-923 | Open supplier deliveries are on the home dashboard (Issue desk), naming those ready to complete and the oldest, and the shift handoff counts deliveries to complete. | P3 | FRS-BB-1041 |
| URS-BB-924 | Received tubes with no storage place are counted on the home dashboard (Bench) and the shift handoff. | P3 | FRS-BB-1042 |
| URS-BB-925 | A mother's chart flags a linked newborn whose delivery is not recorded as a recent pregnancy and offers to record it on the infant's date of birth. | P2 | FRS-BB-1043 |
| URS-BB-926 | An inbound order code that is already an LIS test, grouper or product code is not listed as unmapped, and an earlier listing is cleared when it is next used. | P3 | FRS-BB-1044 |
| URS-BB-927 | An instrument interpretation already in the LIS's form is not listed as unmapped, and an earlier listing is cleared when it is next received. | P3 | FRS-BB-1045 |
| URS-BB-928 | Ready to issue marks a reserved unit whose ABO/Rh retype is not confirmed, links to the retype desk, and does not offer it for routine issue. | P2 | FRS-BB-1046 |
| URS-BB-929 | The retype board names the patient a waiting unit is reserved for and lists reserved units first. | P2 | FRS-BB-1047 |
| URS-BB-930 | The Test worklist's product retype tab shows the reserved patient, expiry and time waiting, in the same order as the Inventory retype board. | P3 | FRS-BB-1048 |
| URS-BB-931 | The Units to retype home card names how many waiting units are reserved for patients. | P3 | FRS-BB-1049 |
| URS-BB-932 | Supplier orders not yet sent, or sent and past their arrival time, are on the home dashboard, naming drafts for a patient. | P2 | FRS-BB-1050 |
| URS-BB-933 | For a patient with no current ABO/Rh, only group O red cells/whole blood and group AB or A plasma can be reserved. | P1 | FRS-BB-1051 |
| URS-BB-934 | For a patient with no ABO/Rh on file, the compatible-units list offers only units that suit any recipient, says why, and still applies special requirements and antibodies. | P2 | FRS-BB-1052 |
| URS-BB-935 | The compatible-units list does not offer a unit still reserved for another patient, whatever its status. | P2 | FRS-BB-1053 |
| URS-BB-936 | The Inventory search list names the patient each reserved unit is held for. | P3 | FRS-BB-1054 |
| URS-BB-937 | The downtime patient summary marks a reserved unit whose ABO/Rh retype is not confirmed. | P2 | FRS-BB-1055 |
| URS-BB-938 | The shift handoff names how many units to retype are reserved for patients. | P3 | FRS-BB-1056 |
| URS-BB-939 | An open reaction investigation read on its own gives the same count of the patient's units out or reserved as the list. | P3 | FRS-BB-1057 |
| URS-BB-940 | A scanned ISBT 128 expiration that resolves to an implausible year is refused with what to check. | P1 | FRS-BB-1058 |
| URS-BB-941 | ISBT 128 expiration codes use the ICCBBA century digit (0 = 2000s, 9 = 1900s) when read and written, and stored codes are brought into that form. | P1 | FRS-BB-1059 |
| URS-BB-942 | The Reactions board's Workup column shows which workup checklist steps are recorded and which remain. | P3 | FRS-BB-1060 |
| URS-BB-943 | A reaction investigation for a patient with no ABO/Rh on file before the transfusion checks the repeat patient ABO/Rh against the transfused unit and flags an incompatible unit. | P1 | FRS-BB-1061 |
| URS-BB-944 | The open RhIG evaluations queue says what each evaluation not ready to complete still needs. | P3 | FRS-BB-1062 |
| URS-BB-945 | Coolers in transit say how long an overdue cooler is past its ward receipt due time. | P3 | FRS-BB-1063 |
| URS-BB-946 | The instrument message list does not show a QC sample's instrument patient ID as a patient. | P3 | FRS-BB-1064 |
| URS-BB-947 | Blood orders to prepare say how long each order has waited since it was placed. | P3 | FRS-BB-1065 |
| URS-BB-948 | The Test Worklist says how long each pending test has waited since it was ordered. | P3 | FRS-BB-1066 |
| URS-BB-949 | Minimum stock says it is loading, or that loading failed, instead of saying no levels are configured. | P3 | FRS-BB-1067 |
| URS-BB-950 | The issue desk's work lists say they are loading, or that a list could not be read, instead of saying nothing is waiting. | P2 | FRS-BB-1068 |
| URS-BB-951 | The Reactions board and Deviations say they are loading, or that the list could not be read, instead of saying there are none. | P3 | FRS-BB-1069 |
| URS-BB-952 | The Inventory boards say they are loading, or that a board could not be read, instead of saying there are no such units. | P2 | FRS-BB-1070 |
| URS-BB-953 | The Reagent QC worklist, the equipment checks due, the storage temperature locations and the supplier orders say they are loading, or that the list could not be read, instead of saying there is nothing. | P2 | FRS-BB-1071 |
| URS-BB-954 | Record crossmatch does not offer the electronic method while the facility has electronic crossmatch turned off, and says why. | P3 | FRS-BB-1072 |
| URS-BB-955 | Every facility policy a bench page reads can be read from the bench, so a page never acts as if a policy were unset because its read was refused. | P2 | FRS-BB-1073 |
| URS-BB-956 | The billing queue says, under each charge whose DFT has not gone, how long it has been queued and why. | P3 | FRS-BB-1074 |
| URS-BB-957 | Failed and unreviewed reagent QC, and results tested with a failing lot, wait on the supervisor queue for a verifier. | P2 | FRS-BB-1075 |
| URS-BB-958 | The home Reagent QC and Supervisor queue cards name patient results tested with a lot since its last passed QC before a failed QC, and the Supervisor card names failed reagent QC. | P2 | FRS-BB-1076 |
| URS-BB-959 | The shift handoff keeps results to review after a lot's failed QC until they are reviewed, also after the lot passes QC again, and says the reagent QC to review is counted by lot. | P2 | FRS-BB-1077 |
| URS-BB-960 | Results to review after a failed reagent QC are described as tested since the lot's last passed QC before the failure, not as tested while it was failing. | P3 | FRS-BB-1078 |
| URS-BB-961 | The chart marks the blood type when the patient's ABO/Rh is still to review after a reagent lot it was tested with failed QC. | P2 | FRS-BB-1079 |
| URS-BB-962 | A reagent lot's result lookback shows how many units each patient was issued after the result was entered. | P2 | FRS-BB-1080 |
| URS-BB-963 | The downtime snapshot counts pending retrospective crossmatches as the Retrospective board lists them, leaving out returned units' issues. | P3 | FRS-BB-1081 |
| URS-BB-964 | The antibody identification worklist says outside reports are loading, or could not be read, instead of saying none is waiting. | P3 | FRS-BB-1082 |
| URS-BB-965 | Store tubes' not-yet-stored list shows when each tube was received and how long it has waited, the order it is listed in. | P3 | FRS-BB-1083 |
| URS-BB-966 | Report count and average columns are headed like the other columns (capital first letter, words spaced). | P3 | FRS-BB-1084 |
| URS-BB-967 | The patient list flags a patient with a transfusion reaction investigation open or under review. | P2 | FRS-BB-1085 |
| URS-BB-968 | The top-bar lookup's patient rows flag a transfusion reaction investigation open or under review. | P2 | FRS-BB-1086 |
| URS-BB-969 | Alert messages and the notes the system writes for staff give times in local time, as the rest of the screen does. | P3 | FRS-BB-1087 |
| URS-BB-970 | The unit page names the quarantine reason in words. | P3 | FRS-BB-1088 |
| URS-BB-971 | Status, kind and type columns show words, not joined codes. | P3 | FRS-BB-1089 |
| URS-BB-972 | A reserved unit that cannot be crossmatched from the chart says where to go: its order to link a specimen, or Compatibility prefilled when the reservation has no order. | P3 | FRS-BB-1090 |
| URS-BB-973 | Ready to issue's crossmatch link fills only the crossmatch form, and says Repeat only when a crossmatch was recorded. | P3 | FRS-BB-1091 |
| URS-BB-974 | How long a massive transfusion protocol has been open reads in minutes, hours or days as fits. | P3 | FRS-BB-1092 |
| URS-BB-975 | The MTP idle notice and alert say how long no unit was issued in days and hours beyond two days. | P3 | FRS-BB-1093 |
| URS-BB-976 | The chart's DAT / Elution tab lists DATs recorded in the patient's reaction investigations. | P3 | FRS-BB-1094 |
| URS-BB-977 | The antibody card page warns before printing when the ABO/Rh it carries is under QC review. | P2 | FRS-BB-1095 |
| URS-BB-978 | The downtime patient summary says beside the ABO/Rh when it is under QC review, naming the lot. | P2 | FRS-BB-1096 |
| URS-BB-979 | The chart's Test history marks a result still to review after a reagent lot it was tested with failed QC. | P2 | FRS-BB-1097 |
| URS-BB-980 | The audit trail names record types in words in its filter and Entity column. | P3 | FRS-BB-1098 |
| URS-BB-981 | The temperature excursion deviation, the expiry status note, a reaction's closed and reopened times and the last good backup give local time. | P3 | FRS-BB-1099 |
| URS-BB-982 | Raw HL7 and ASTM messages are shown one segment or record per line. | P3 | FRS-BB-1100 |
| URS-BB-983 | The unmapped values list marks an inbound order code that is now an LIS test, grouper or product code as needing no translation. | P3 | FRS-BB-1101 |
| URS-BB-984 | The home Unmapped interface values card says how many listed values are already LIS codes, to dismiss. | P3 | FRS-BB-1102 |
| URS-BB-985 | The chart's electronic crossmatch checklist is folded while electronic crossmatch is off at the facility. | P3 | FRS-BB-1103 |
| URS-BB-986 | An infant's chart with no mother linked says the mother's type and antibodies are not shown. | P2 | FRS-BB-1104 |
| URS-BB-987 | The downtime patient summary names an infant's mother's active antibodies. | P2 | FRS-BB-1105 |
| URS-BB-988 | The patient list shows an infant's mother's active antibodies on the infant's row. | P2 | FRS-BB-1106 |
| URS-BB-989 | The top-bar lookup's patient hit shows an infant's mother's active antibodies. | P2 | FRS-BB-1107 |
| URS-BB-990 | Blood orders to prepare shows an infant's mother's active antibodies on the infant's order. | P2 | FRS-BB-1108 |
| URS-BB-991 | The inventory list's wrong-storage note says to discard expired units rather than move them. | P3 | FRS-BB-1109 |
| URS-BB-992 | The reagent QC worklist does not offer Review on QC the signed-in user performed. | P3 | FRS-BB-1110 |
| URS-BB-993 | Ready to issue shows an infant's mother's active antibodies on units reserved for the infant. | P2 | FRS-BB-1111 |
| URS-BB-994 | An open instrument message failure says what to do next and links to the patient, specimen or unmapped values. | P3 | FRS-BB-1112 |
| URS-BB-995 | The DIN lookback names components of the donation still in stock and not held. | P2 | FRS-BB-1113 |
| URS-BB-996 | The retype lists flag a unit whose donation has an open lookback notification. | P2 | FRS-BB-1114 |
| URS-BB-997 | A unit's page says when its donation has a recipient lookback notification still open, and links to that DIN lookback. | P2 | FRS-BB-1115 |
| URS-BB-998 | The HL7 page does not offer Send for an outbound message no interface will take, and points to interface setup. | P3 | FRS-BB-1116 |
| URS-BB-999 | The antibody identification worklist says how long each open workup has been open. | P3 | FRS-BB-1117 |
| URS-BB-1000 | A submitted supplier order past its arrival time says how late it is. | P3 | FRS-BB-1118 |
| URS-BB-1001 | The chart's RhIG tab says how long ago the event was while RhIG is still to give. | P2 | FRS-BB-1119 |
| URS-BB-1002 | Storage temperatures shows the age of each location's last reading and flags a location holding units that has never been read. | P2 | FRS-BB-1120 |
| URS-BB-1003 | The supervisor queue does not offer Review on reagent QC the signed-in user performed. | P3 | FRS-BB-1121 |
| URS-BB-1004 | The Compatibility specimen pickers word an expired tube as expired, with when. | P3 | FRS-BB-1122 |
| URS-BB-1005 | The breadcrumb of a page opened by id names the page, not the bare id. | P3 | FRS-BB-1123 |
| URS-BB-1006 | A result entered while its specimen was in date is not lost when the specimen expires: its order stays open and the result can be verified (OCD-093). | P1 | FRS-BB-1124 |
| URS-BB-1007 | Each recorded outage counts the paper results entered for it and those still to verify. | P2 | FRS-BB-1125 |
| URS-BB-1008 | An expired-units alert opens the Discard expired desk. | P3 | FRS-BB-1126 |
| URS-BB-1009 | An issued unit not received by its due time says how long overdue it is. | P3 | FRS-BB-1127 |
| URS-BB-1010 | Minimum stock's open orders leave out lines already covered by a reserved or issued unit. | P2 | FRS-BB-1128 |
| URS-BB-1011 | The chart's Products tab marks a reserved unit whose reservation has ended. | P3 | FRS-BB-1129 |
| URS-BB-1012 | The patient timeline marks an ABO/Rh result that disagrees with the type on file. | P2 | FRS-BB-1130 |
| URS-BB-1013 | An order's and a specimen's history mark an ABO/Rh result that disagrees with the type on file, as the patient timeline does. | P2 | FRS-BB-1131 |
| URS-BB-1014 | Ward receipt says when the unit was issued and how late it is past its due time. | P2 | FRS-BB-1132 |
| URS-BB-1015 | Before a unit is started, the transfusion form says when it was issued and received on the ward. | P2 | FRS-BB-1133 |
| URS-BB-1016 | The chart does not offer to record a recent pregnancy for an infant under one year. | P3 | FRS-BB-1134 |
| URS-BB-1017 | An infant's RhIG tab points pregnancy events to the mother's chart and offers only other exposures. | P3 | FRS-BB-1135 |
| URS-BB-1018 | The instrument interface list names its field map and translation counts in separate columns. | P3 | FRS-BB-1136 |
| URS-BB-1019 | Interface Setup with no interface says what waits for one and how many outbound messages are waiting. | P3 | FRS-BB-1137 |
| URS-BB-1020 | An unmapped value that a translation now covers says what it translates to, to dismiss. | P3 | FRS-BB-1138 |
| URS-BB-1021 | A patient order does not offer tests that are done on a blood unit. | P3 | FRS-BB-1139 |
| URS-BB-1022 | Report status and type columns read in words, not as stored codes. | P3 | FRS-BB-1140 |
| URS-BB-1023 | Report unit status columns use the screens' wording. | P3 | FRS-BB-1141 |
| URS-BB-1024 | The overrides report names each override's unit and patient. | P2 | FRS-BB-1142 |
| URS-BB-1025 | The lookback report names the unit transfused and the date each notification was opened. | P2 | FRS-BB-1143 |
| URS-BB-1026 | The open deviations report names each deviation's related record, who it is assigned to, when it is due and its FDA reportability. | P2 | FRS-BB-1144 |
| URS-BB-1027 | The patient list says how many possible-duplicate pairs are waiting and marks each chart in a pair with the other chart's MRN. | P2 | FRS-BB-1145 |
| URS-BB-1028 | A tube received and not yet stored can be picked to discard from its row, as well as to store. | P3 | FRS-BB-1146 |
| URS-BB-1029 | A massive-transfusion issue with no override names the physician who called its protocol as its authorizer on the issue worklists and product history. | P2 | FRS-BB-1147 |
| URS-BB-1030 | The emergency releases and overrides report says who authorized each override and emergency issue. | P2 | FRS-BB-1148 |
| URS-BB-1031 | The home screen's equipment card counts and names equipment out of service, with how long it has been out. | P2 | FRS-BB-1149 |
| URS-BB-1032 | Blood orders to prepare names units already reserved for the patient that are not on the order. | P2 | FRS-BB-1150 |
| URS-BB-1033 | An instrument message shows the rules that ran on it as a readable table, not raw JSON. | P3 | FRS-BB-1151 |
| URS-BB-1034 | The test worklist says in words when a specimen has expired, and that a new specimen is needed when nothing has been entered on it. | P2 | FRS-BB-1152 |
| URS-BB-1035 | A subtest panel result (an antibody screen) reads as its readings on the reaction investigation, its report and the patient chart, not as stored JSON. | P2 | FRS-BB-1153 |
| URS-BB-1036 | The issued units board says in words where each unit stands against the return-to-stock window. | P3 | FRS-BB-1154 |
| URS-BB-1037 | The inventory quarantine board says how long each unit has been held. | P3 | FRS-BB-1155 |
| URS-BB-1038 | The inventory discrepancy board says how long each unit has been missing or damaged. | P3 | FRS-BB-1156 |
| URS-BB-1039 | The expected inbound board says how long an overdue unit is past its due time. | P3 | FRS-BB-1157 |
| URS-BB-1040 | Blood utilization shows, by product, units issued (with emergency and MTP issues), transfused, returned and discarded in the period. | P2 | FRS-BB-1158 |
| URS-BB-1041 | The top-bar lookup finds a deviation by the reference alerts and reports give it (DEV-3). | P3 | FRS-BB-1159 |
| URS-BB-1042 | The top-bar lookup finds an instrument's messages by a sample ID that matches no specimen. | P3 | FRS-BB-1160 |
| URS-BB-1043 | The top-bar lookup finds a delivery by its packing list and an inbound shipment with units still expected. | P3 | FRS-BB-1161 |
| URS-BB-1044 | The top-bar lookup finds an HL7 message by its control ID. | P3 | FRS-BB-1162 |
| URS-BB-1045 | The top-bar lookup finds equipment and storage locations by their codes. | P3 | FRS-BB-1163 |
| URS-BB-1046 | A reservation that has ended does not tell the user to issue a unit whose crossmatch has expired. | P2 | FRS-BB-1164 |
| URS-BB-1047 | The patient, order and specimen timelines show results as readings and statuses in words. | P2 | FRS-BB-1165 |
| URS-BB-1048 | The timelines show issue types, crossmatch status at issue, blood type sources and order sources in words. | P3 | FRS-BB-1166 |
| URS-BB-1049 | The DIN lookback names a storage location only for components still in storage. | P2 | FRS-BB-1167 |
| URS-BB-1050 | Recipient traceback shows each unit's issue type, issue status and transfusion outcome in words. | P3 | FRS-BB-1168 |
| URS-BB-1051 | Deviation, result, order, supplier order and instrument message statuses read in words wherever they are listed. | P3 | FRS-BB-1169 |
| URS-BB-1052 | Antigen results read in words (Not tested) on the unit page, the chart antigen profile and antibody identification. | P3 | FRS-BB-1170 |
| URS-BB-1053 | The supplier order list says how long an order's arrival is overdue. | P3 | FRS-BB-1171 |
| URS-BB-1054 | An unmapped value's last message opens where it came in: the HL7 log or Instrument Interfaces. | P3 | FRS-BB-1172 |
| URS-BB-1055 | The units issued and transfused report says whether each unit is still out, returned or transfused. | P2 | FRS-BB-1173 |
| URS-BB-1056 | Test turnaround from receipt does not count time a stored tube waited before the test was ordered. | P2 | FRS-BB-1174 |
| URS-BB-1057 | Blood order turnaround marks an order whose needed-by time has passed with no unit ready as not ready by then. | P2 | FRS-BB-1175 |
| URS-BB-1058 | A test line that cannot be resulted shows why in view, not only in hover text. | P3 | FRS-BB-1176 |
| URS-BB-1059 | A Ready to issue row says in words why it needs attention, not only in badge hover text. | P2 | FRS-BB-1177 |
| URS-BB-1060 | An ABO/Rh discrepancy on the worklist, the chart and the reaction board says how it disagrees in view. | P2 | FRS-BB-1178 |
| URS-BB-1061 | A type under QC review, a recalled unit out of the bank and a reaction remainder that cannot be held say why in view. | P2 | FRS-BB-1179 |
| URS-BB-1062 | An instrument failure for a test not ordered on a specimen that has since expired does not tell the bench to order and replay. | P2 | FRS-BB-1180 |
| URS-BB-1063 | The retype board names the retype test each waiting unit will be retyped with, even before a retype is started. | P3 | FRS-BB-1181 |
| URS-BB-1064 | An errored HL7 message whose control id another message already applied says which message applied it, in view. | P3 | FRS-BB-1182 |
| URS-BB-1065 | The crossmatch form says plainly what is still to choose, and when the patient has no current specimen, which one expired and where to get a new one. | P3 | FRS-BB-1183 |
| URS-BB-1066 | A failed reagent QC reading not yet reviewed stands out from passing ones on the Supervisor queue and the Reagent QC worklist, and the queue's first-to-do badge says why for each kind. | P2 | FRS-BB-1184 |
| URS-BB-1067 | The reaction investigation shows what the bedside reported with the suspected reaction while the case is worked, not only on the printed report. | P2 | FRS-BB-1185 |
| URS-BB-1068 | What a cooler check with differences found is written on the issue desk, not only in hover text. | P3 | FRS-BB-1186 |
| URS-BB-1069 | A cooler check or stock count summary names only the counts that are not zero. | P3 | FRS-BB-1187 |
| URS-BB-1070 | The downtime patient summary says when a patient's massive transfusion protocol is still active, and lists that patient. | P2 | FRS-BB-1188 |
| URS-BB-1071 | Store tubes says which listed tubes are kept and why, before anyone tries to discard them. | P3 | FRS-BB-1189 |
| URS-BB-1072 | Minimum stock compares the minimum with available units not reserved for a patient, and shows the reserved ones apart. | P2 | FRS-BB-1190 |
| URS-BB-1073 | The supplier order list says which drafts have not been sent, for how long, and for which patients. | P3 | FRS-BB-1191 |
| URS-BB-1074 | The home screen does not list as clear a card whose note names work still to do. | P2 | FRS-BB-1192 |
| URS-BB-1075 | The home screen's available units count says how many are reserved for patients. | P3 | FRS-BB-1193 |
| URS-BB-1076 | The reaction investigations report carries the reaction concluded, imputability, closing date and hemovigilance report for hemovigilance reporting. | P2 | FRS-BB-1194 |
| URS-BB-1077 | A unit reserved for a patient with special requirements says which of them it meets. | P3 | FRS-BB-1195 |
| URS-BB-1078 | Ready to issue says which of the patient's special requirements a reserved unit meets. | P2 | FRS-BB-1196 |
| URS-BB-1079 | Linking an infant's mother is done by choosing her chart by name or MRN, not by typing an MRN from memory. | P3 | FRS-BB-1197 |
| URS-BB-1080 | Deviations and alerts show the times in their saved text in local time, the same clock as the rest of the page. | P3 | FRS-BB-1198 |
| URS-BB-1081 | Worklist count buttons read correctly for one item. | P4 | FRS-BB-1199 |
| URS-BB-1082 | A possible antibody specificity says whether the patient has been typed for the antigen. | P3 | FRS-BB-1200 |
| URS-BB-1083 | Typing a patient's antigen updates the assistance on the patient's open antibody workups. | P3 | FRS-BB-1201 |
| URS-BB-1084 | An open antibody workup reflects a patient antigen type however it was recorded. | P3 | FRS-BB-1202 |
| URS-BB-1085 | The Modify page names the selected unit's product. | P3 | FRS-BB-1203 |
| URS-BB-1086 | The instrument status says when each instrument last sent a message. | P3 | FRS-BB-1204 |
| URS-BB-1087 | The chart header shows a recent pregnancy that shortens the patient's specimen window, to everyone who reads the chart. | P3 | FRS-BB-1205 |
| URS-BB-1088 | The chart header also names a recent transfusion that shortens the specimen window, and states the facility's window and look-back. | P3 | FRS-BB-1206 |
| URS-BB-1089 | Product History offers Document transfusion only for an issue still out. | P3 | FRS-BB-1207 |
| URS-BB-1090 | A unit a cooler check found missing says so on its own row on In transit and Final disposition. | P2 | FRS-BB-1208 |
| URS-BB-1091 | Issued units shows a unit's cooler check, and the missing unit, while the unit is still in its cooler. | P3 | FRS-BB-1209 |
| URS-BB-1092 | Labels and tags print times in the facility's local time, with the offset stated. | P2 | FRS-BB-1210 |
| URS-BB-1093 | The physician statements list names who authorized each issue, including the physician who called an MTP. | P3 | FRS-BB-1211 |
| URS-BB-1094 | The patient timeline shows a massive transfusion protocol's activation and closure. | P3 | FRS-BB-1212 |
| URS-BB-1095 | The patient chart says when the patient's massive transfusion protocol is open. | P2 | FRS-BB-1213 |
| URS-BB-1096 | Each chart of a possible duplicate pair says what history it holds, so the reviewer keeps the right chart. | P2 | FRS-BB-1214 |
| URS-BB-1097 | The shift handoff says when reagent QC to review includes a failed reading. | P2 | FRS-BB-1215 |
| URS-BB-1098 | Lookback notifications say why the lookback was opened, so the physician can be told. | P2 | FRS-BB-1216 |
| URS-BB-1099 | Screens show saved times in local time, not UTC. | P2 | FRS-BB-1217 |
| URS-BB-1100 | An alert for a failed QC reading still to review stands apart from passing QC to review. | P2 | FRS-BB-1218 |
| URS-BB-1101 | Storage temperatures says when readings are not being marked due because the reading interval is not set. | P2 | FRS-BB-1219 |
| URS-BB-1102 | The test worklist says when rush tests are not timed because the STAT turnaround target is not set. | P2 | FRS-BB-1220 |
| URS-BB-1103 | Decisions that belong to the medical director are facility settings, shipped at the decision already made, so each facility's medical director can set them. | P1 | FRS-BB-1221 |
| URS-BB-1104 | A Ready to issue row says when a second ABO/Rh is still due, whatever badge it shows. | P2 | FRS-BB-1222 |
| URS-BB-1105 | An issued unit that never reached the ward can be recorded missing, and then leaves the transit and disposition boards. | P2 | FRS-BB-1223 |
| URS-BB-1106 | A missing or damaged unit on the supervisor queue says how it is closed, including writing off a unit that cannot be found. | P2 | FRS-BB-1224 |
| URS-BB-1107 | The blood bank can list its patient antibody record as a report. | P2 | FRS-BB-1225 |
| URS-BB-1108 | The blood bank can list patients' special transfusion requirements as a report. | P2 | FRS-BB-1226 |
| URS-BB-1109 | Documenting a transfusion from the chart leads to ward receipt first when the unit has not been received and receipt is required. | P2 | FRS-BB-1227 |
| URS-BB-1110 | A blood order says when the patient has a transfusion reaction under investigation. | P2 | FRS-BB-1228 |
| URS-BB-1111 | A thawed unit cannot be moved into a freezer. | P1 | FRS-BB-1229 |
| URS-BB-1112 | Inventory marks a thawed unit recorded in a freezer as wrong storage. | P2 | FRS-BB-1230 |
| URS-BB-1113 | The home page does not list temperature readings as clear while they are not tracked. | P2 | FRS-BB-1231 |
| URS-BB-1114 | The home page does not list tubes due for discard as clear while retention is not set. | P2 | FRS-BB-1232 |
| URS-BB-1115 | The tube of an antibody identification still open cannot be discarded. | P1 | FRS-BB-1233 |
| URS-BB-1116 | The tube of a DAT/elution workup still open cannot be discarded. | P2 | FRS-BB-1234 |
| URS-BB-1117 | Tubes due for discard leave out tubes that are still kept. | P2 | FRS-BB-1235 |
| URS-BB-1118 | A reaction investigation asks for the post-transfusion specimen early, right after the clerical check. | P2 | FRS-BB-1236 |
| URS-BB-1119 | The patient list shows when a massive transfusion protocol is open for the patient. | P2 | FRS-BB-1237 |
| URS-BB-1120 | The RhIG queue says why no dose was calculated for a suggested candidate. | P2 | FRS-BB-1238 |
| URS-BB-1121 | Blood utilization compares each C:T ratio with the facility's target, when one is set. | P2 | FRS-BB-1239 |
| URS-BB-1122 | Reagent QC names active reagents not linked to any test, whose lots results do not record. | P2 | FRS-BB-1240 |
| URS-BB-1123 | The ISBT catalog loads the standard published ABO/RhD group codes, and manual ISBT receipt prefills no codes. | P1 | FRS-BB-1241 |
| URS-BB-1124 | Choices and catalog columns read ABO/Rh with its slash, and test value types read in words. | P3 | FRS-BB-1242 |
| URS-BB-1125 | Modification rules can be built for freezing, deglycerolizing, plasma reduction and rejuvenation. | P2 | FRS-BB-1243 |
| URS-BB-1126 | The Administration menu is grouped by task and reaches every admin page. | P2 | FRS-BB-1244 |
| URS-BB-1127 | The product list shows each product's ISBT code and reads its class and retype in words. | P3 | FRS-BB-1245 |
| URS-BB-1128 | Builder pages show billing triggers, rule severities, component classes and action types in words. | P3 | FRS-BB-1246 |
| URS-BB-1129 | The audit trail and reaction list show event types, issue types and crossmatch status in words. | P3 | FRS-BB-1247 |
| URS-BB-1130 | Dropdown choices written into pages read as words. | P3 | FRS-BB-1248 |
| URS-BB-1131 | A product or modification rule can be copied as the start of a new one. | P2 | FRS-BB-1249 |
| URS-BB-1132 | Frozen red cells take their frozen storage dating, not the liquid unit's. | P1 | FRS-BB-1250 |
| URS-BB-1133 | The reflex rule builder suggests the trigger test's results and warns about a value it never produces. | P2 | FRS-BB-1251 |
| URS-BB-1134 | The standard reaction grades include mixed field. | P2 | FRS-BB-1252 |
| URS-BB-1135 | Graded subtests lacking a standard grade say so and can add it without losing their own choices. | P2 | FRS-BB-1253 |
| URS-BB-1136 | One licensed ISBT product code can be added without building an extract. | P2 | FRS-BB-1254 |
| URS-BB-1137 | A pool records the ABO/Rh of each unit it was made from, shown on the unit page. | P2 | FRS-BB-1255 |
| URS-BB-1138 | The expiration code and modification rule builders describe freeze dating correctly. | P3 | FRS-BB-1256 |
| URS-BB-1139 | Builder pages link to the pages they are built from. | P3 | FRS-BB-1257 |
| URS-BB-1140 | A frozen unit is recorded in a freezer, and a deglycerolized unit is not. | P2 | FRS-BB-1258 |
| URS-BB-1141 | Reflex trigger suggestions for ABO/Rh tests are written the way results are matched. | P2 | FRS-BB-1259 |
| URS-BB-1142 | Retiring a test names the groupers, reflex rules and products that still use it. | P2 | FRS-BB-1260 |
| URS-BB-1143 | Retiring a product names the modification rules, stock and minimum levels that still use it. | P2 | FRS-BB-1261 |
| URS-BB-1144 | Retiring a subtest or phase names the active tests whose panels still use it. | P2 | FRS-BB-1262 |
| URS-BB-1145 | Retiring a specimen type names the active tests that still prefer it. | P3 | FRS-BB-1263 |
| URS-BB-1146 | Retiring a blood attribute names the typing tests and special requirements that still use it. | P2 | FRS-BB-1264 |
| URS-BB-1147 | Crossmatch Settings and Transfusion Criteria show test value types and component classes in words. | P3 | FRS-BB-1265 |
| URS-BB-1148 | Admin Home groups its cards by the same tasks as the Administration menu. | P3 | FRS-BB-1266 |
| URS-BB-1149 | The test grouper member picker names each test and can be used by keyboard. | P3 | FRS-BB-1267 |
| URS-BB-1150 | The product attribute picker names each attribute and can be used by keyboard; every clickable control is a button or link. | P3 | FRS-BB-1268 |
| URS-BB-1151 | Admin › Actions and the help name every modification a product order can request. | P3 | FRS-BB-1269 |
| URS-BB-1152 | Modify products and its help name every modification type and which can be applied to a batch. | P3 | FRS-BB-1270 |
| URS-BB-1153 | The Tests help explains each result value type and the blood bank tests it suits. | P3 | FRS-BB-1271 |
| URS-BB-1154 | Test groupers are called the same everywhere, so pages and messages point to the page by its menu name. | P3 | FRS-BB-1272 |
| URS-BB-1155 | A cryoprecipitate product may allow mixed-ABO pools, labelled Mixed ABO. | P1 | FRS-BB-1273 |
| URS-BB-1156 | A mixed-ABO pool is offered and issued only when every unit in it suits the patient; one without recorded components is refused. | P1 | FRS-BB-1274 |
| URS-BB-1157 | Before pooling, Modify products says when the units differ in ABO/Rh and how the pool will be labelled. | P2 | FRS-BB-1275 |
| URS-BB-1158 | Admin › Exceptions says which definitions the software uses for an override and which are listed for reference only, so marking an always-hard stop overridable is not mistaken for an override. | P2 | FRS-BB-1276 |
| URS-BB-1159 | The Modification Rules list names the source and target products, not only their codes. | P3 | FRS-BB-1277 |
| URS-BB-1160 | When a typed or scanned unit is not in a unit picker's list, the picker says so and which units it offers, instead of showing an empty list. | P2 | FRS-BB-1278 |
| URS-BB-1161 | Each modification choice on Modify products names the product it makes, not only its code. | P3 | FRS-BB-1279 |
| URS-BB-1162 | When irradiating, Modify products suggests only registered irradiators, and says when none is registered. | P2 | FRS-BB-1280 |
| URS-BB-1163 | A facility can make the reason for a product modification optional; it is required unless the facility turns it off. | P2 | FRS-BB-1281 |
| URS-BB-1164 | The test builder offers Allowed result values only for the result types that use them. | P3 | FRS-BB-1282 |
| URS-BB-1165 | The Subtests list summarizes graded subtests missing a standard grade once, and can add the missing grades to all of them in one step. | P3 | FRS-BB-1283 |
| URS-BB-1166 | A check-cell phase's validated phase is chosen from the existing reading phases, and a save naming no such phase is warned about. | P2 | FRS-BB-1284 |
| URS-BB-1167 | When defining a product, the ISBT 128 code is suggested from the loaded product codes, and the matched description, or the code's absence from the catalog, is shown. | P2 | FRS-BB-1285 |
| URS-BB-1168 | Product fields the software does not act on are presented as reference notes, not as rules. | P2 | FRS-BB-1286 |
| URS-BB-1169 | The facility sets how many days a tube is stored after it expires, whether tubes past that period are discarded automatically, and whether the medical director may extend a tube's expiration, including that of an expired tube still in storage. | P2 | FRS-BB-1287 |
| URS-BB-1170 | Each facility setting is described by its current wording, including on a database that already has the setting. | P3 | FRS-BB-1288 |
| URS-BB-1171 | Facility settings for one area appear under one heading. | P3 | FRS-BB-1289 |
| URS-BB-1172 | A transport container whose packing temperature is outside its validated range is not used: the MTP pack or shipment is refused and every unit in it is quarantined automatically (regulatory requirement). | P1 | FRS-BB-1290 |
| URS-BB-1173 | The order cancellation reason the system uses on its own (expired-specimen cancellations) is marked on the builder, so an administrator knows to keep its code. | P3 | FRS-BB-1291 |
| URS-BB-1174 | The Blood Suppliers builder explains itself in plain words: what is required, that the code is fixed once saved, and how to retire a supplier. | P3 | FRS-BB-1292 |
| URS-BB-1175 | The auto-thaw product builder offers only plasma codes that can be stored frozen, so a thawed or liquid product cannot be picked by mistake. | P3 | FRS-BB-1293 |
| URS-BB-1176 | A transport container cannot be packed (MTP pack or shipment) until the facility has entered its validated temperature range; a shipment cannot use a container that is not set up (regulatory requirement). | P1 | FRS-BB-1294 |
| URS-BB-1177 | The Reactions and Treatments builder says when a list has nothing set up beyond No reaction or No treatment, so the gap is seen before a provider meets it. | P3 | FRS-BB-1295 |
| URS-BB-1178 | The example charge codes the system supplies carry CPT codes that match their descriptions, so billing does not start from a mis-coded example. | P2 | FRS-BB-1296 |
| URS-BB-1179 | The Charge Rules builder explains correctly when a rule charges (only when no specific billing map covers the event) and links to every billing screen. | P3 | FRS-BB-1297 |
| URS-BB-1180 | A billing map that allows only one trigger does not ask for it or list it. | P3 | FRS-BB-1298 |
| URS-BB-1181 | Product Billing says in words that a row charges on a unit issued or transfused, as its trigger says. | P3 | FRS-BB-1299 |
| URS-BB-1182 | When editing a storage location, the reason for the change is asked beside Save, not only at the top of the page; a satellite refrigerator is not labelled satellite twice. | P3 | FRS-BB-1300 |
| URS-BB-1183 | When editing an MTP pack or a transport container, the reason for the change is asked beside Save, as on Inventory Locations. | P3 | FRS-BB-1301 |
| URS-BB-1184 | An inbound HL7 order does not rename an ordering location or change the HL7 mapping code set in Admin; the Ordering Locations page explains its fields in plain words. | P2 | FRS-BB-1302 |
| URS-BB-1185 | The in-page reference panels on Instrument Interfaces and Order & Test Rules are named apart from page help, and the instrument one comes into view when opened. | P3 | FRS-BB-1303 |
| URS-BB-1186 | The report designer's SQL reference is named apart from page help and comes into view when opened; Roles says what a security level is for. | P3 | FRS-BB-1304 |
| URS-BB-1187 | An exception that is always a hard stop does not offer a security level or an Overridable setting, since neither has any effect. | P3 | FRS-BB-1305 |
| URS-BB-1188 | On Users, the periodic access review does not push the user list down; it sits folded below the list and says when the last review was recorded. | P3 | FRS-BB-1306 |
| URS-BB-1189 | The seeded compatibility table describes its example red-cell ABO row in words, saying it has no effect and which rule does the check. | P3 | FRS-BB-1307 |
| URS-BB-1190 | Crossmatch Settings does not let the electronic crossmatch test also be a serologic default, and its lists offer only the choices that fit each role. | P2 | FRS-BB-1308, FRS-BB-1309 |
| URS-BB-1191 | The P-tag layout page carries the same name as the menu entry and Admin home card that open it. | P3 | FRS-BB-1310 |
| URS-BB-1192 | An antibody panel lot's panel name and expiry date can be corrected after it is created, even once workups have used it, with a reason, without re-entering the lot. | P2 | FRS-BB-1311 |
| URS-BB-1193 | An antibody panel manufacturer's name can be corrected with a reason without re-creating the manufacturer or its lots. | P3 | FRS-BB-1312 |
| URS-BB-1194 | A change-history panel opened from a configuration list names the item it shows and comes into view when opened. | P3 | FRS-BB-1313 |
| URS-BB-1195 | The Phases page explains how to set a phase up: adding readings, interpretation, check cells and retiring a phase. | P3 | FRS-BB-1314 |
| URS-BB-1196 | Builder pages and the order entry screen carry no notes about internal list labelling; their help explains what the user is building. | P3 | FRS-BB-1315 |
| URS-BB-1197 | The Subtests page says correctly where phases are assigned to subtests. | P3 | FRS-BB-1316 |
| URS-BB-1198 | Pathogen reduction can be set up as a modification rule and performed on a unit like any one-unit modification. | P2 | FRS-BB-1317 |
| URS-BB-1199 | A product's shelf life, entered in hours, is also shown in days so a mistyped value is easy to see. | P3 | FRS-BB-1318 |
| URS-BB-1200 | Modify Products shows a unit's ISBT product code the same way the inventory list does. | P3 | FRS-BB-1319 |
| URS-BB-1201 | Interface Setup names interface types plainly and gives its connection notes once. | P3 | FRS-BB-1320 |
| URS-BB-1202 | Configuration history names each kind of setting in words, and shows only buttons that do something. | P3 | FRS-BB-1321 |
| URS-BB-1203 | Minimum stock opens with one line on its purpose and keeps the counting rules in How it works. | P3 | FRS-BB-1322 |
| URS-BB-1204 | ISBT Receive explains itself in plain words and names each open delivery as the receiver knows it. | P3 | FRS-BB-1323 |
| URS-BB-1205 | Blood orders to prepare opens with one line on its purpose and keeps the ordering and next-step rules in How it works. | P3 | FRS-BB-1324 |
| URS-BB-1206 | A result on a specimen type the test does not accept can be saved with a reason and who authorized it, as the facility decides (OCD-095). | P1 | FRS-BB-1325 |
| URS-BB-1207 | A disabled recall button says what it still needs. | P3 | FRS-BB-1326 |
| URS-BB-1208 | The reaction board shows a report due date only when a written report is due. | P3 | FRS-BB-1327 |
| URS-BB-1209 | The deviation list shows the start of a long description, with the full text a click away. | P3 | FRS-BB-1328 |
| URS-BB-1210 | Names shown from code use the blood bank spelling of QC, RhIG, Rh and RhD. | P3 | FRS-BB-1329 |
| URS-BB-1211 | The downtime snapshot says in plain words whether the audit trail is intact and what outbound HL7 is still pending. | P3 | FRS-BB-1330 |
| URS-BB-1212 | The billing queue says once why charges are not sent when they all wait for the same reason. | P3 | FRS-BB-1331 |
| URS-BB-1213 | Each Print on the Printing page waits for what it prints and says what is missing. | P3 | FRS-BB-1332 |
| URS-BB-1214 | The HL7 page says once why outbound messages are waiting when they all wait for the same reason. | P3 | FRS-BB-1333 |
| URS-BB-1215 | An expired specimen does not offer crossmatch recording; to use it, the user extends its expiration first (medical director, 2026-12-20). | P1 | FRS-BB-1334 |
| URS-BB-1216 | A disabled Issue unit button says what it waits for. | P3 | FRS-BB-1335 |
| URS-BB-1217 | An open antibody workup can be opened from its row without scrolling sideways. | P3 | FRS-BB-1336 |
| URS-BB-1218 | The RhIG queue opens with a short intro, with the details a click away. | P3 | FRS-BB-1337 |
| URS-BB-1219 | The Reagent card keeps its field notes a click away, not as a paragraph above the form. | P3 | FRS-BB-1338 |
| URS-BB-1220 | Store tubes opens with a short intro, with the details a click away. | P3 | FRS-BB-1339 |
| URS-BB-1221 | The Test Worklist says once why lines are blocked when they share a reason. | P3 | FRS-BB-1340 |
| URS-BB-1222 | Patient list rows show only what differs between patients. | P3 | FRS-BB-1341 |
| URS-BB-1223 | Expired-unit alerts give counts in plain words. | P3 | FRS-BB-1342 |
| URS-BB-1224 | The Dashboard does not repeat its Start here item as a tile below it. | P3 | FRS-BB-1343 |
| URS-BB-1225 | The report catalog shows a mark or column only when it tells reports apart. | P3 | FRS-BB-1344 |
| URS-BB-1226 | The supervisor queue says once that the user performed QC waiting on another reviewer. | P3 | FRS-BB-1345 |
| URS-BB-1227 | The test builder header holds its one action, with related setup a line of links. | P3 | FRS-BB-1346 |
| URS-BB-1228 | The product builder header holds its one action, and the product list shows retype tests only when one needs setting. | P3 | FRS-BB-1347 |
| URS-BB-1229 | A crossmatch read on paper is not entered on a specimen that has expired since until the specimen's expiration is extended (OCD-091, revised 2026-12-20). | P1 | FRS-BB-1348 |
| URS-BB-1230 | Admin page headers hold their own actions. Related setup screens are one line of links. | P3 | FRS-BB-1349 |
| URS-BB-1231 | The ISBT code list says a status and version that every listed code shares once, not on each row. | P3 | FRS-BB-1350 |
| URS-BB-1232 | Modify Products opens with one short line, and says where to add a modification that is not offered for a unit. | P3 | FRS-BB-1351 |
| URS-BB-1233 | Every admin page lists related setup screens the same way: one line of links, with no "Open ..." buttons in the header. | P3 | FRS-BB-1352 |
| URS-BB-1234 | Screens that warn about a specimen type the test does not accept describe the OCD-095 override, not a flat block. | P2 | FRS-BB-1353 |
| URS-BB-1235 | The common expiration offsets are ready to pick when building a modification rule, listed by length of time. | P2 | FRS-BB-1354 |
| URS-BB-1236 | The subtest list says a result type every listed subtest shares once, not on each row. | P3 | FRS-BB-1355 |
| URS-BB-1237 | When building a test grouper, the user sees which draft tests are left out of the member list and where to activate them. | P3 | FRS-BB-1356 |
| URS-BB-1238 | When building a reflex rule, the user sees which draft tests are left out of the trigger and reflex lists and where to activate them. | P3 | FRS-BB-1357 |
| URS-BB-1239 | No admin builder leaves a draft test out of a test list without saying so. | P3 | FRS-BB-1358 |
| URS-BB-1240 | Admin screens describe what a setting stops the user doing in plain words, not rule-engine terms. | P3 | FRS-BB-1359 |
| URS-BB-1241 | Every screen says what the user cannot do in plain words, not "HardStop". | P3 | FRS-BB-1360 |
| URS-BB-1242 | Count links above a worklist read as separate items, not one run-on line. | P3 | FRS-BB-1361 |
| URS-BB-1243 | Buttons side by side in a table row never touch. | P3 | FRS-BB-1362 |
| URS-BB-1244 | The test builder offers presets only for the kind of test being built. | P3 | FRS-BB-1363 |
| URS-BB-1245 | Changing a new subtest's result type does not leave choices from the old type to delete by hand. | P3 | FRS-BB-1364 |
| URS-BB-1246 | Rule and policy messages users read say what cannot be done in plain words, not "HardStop". | P3 | FRS-BB-1365 |
| URS-BB-1247 | Every builder page says in one line what it is for. | P3 | FRS-BB-1366 |
| URS-BB-1248 | A product administrator can add a product attribute the facility uses (for example HbS negative) from the product form, without a code change. | P2 | FRS-BB-1367 |
| URS-BB-1249 | A builder that picks a product attribute says where a missing one is added. | P3 | FRS-BB-1368 |
| URS-BB-1250 | A page opened from the menu is headed with the same words, written the same way, as its menu entry. | P3 | FRS-BB-1369 |
| URS-BB-1251 | An order cancellation reason can require a comment, as discard and rejection reasons can, so a catch-all reason such as Other records why. | P2 | FRS-BB-1370 |
| URS-BB-1252 | Every product stored frozen and thawed in place, including cryoprecipitate, can be set up for auto thaw. | P2 | FRS-BB-1371 |
| URS-BB-1253 | Transfusion Criteria reads in plain words and links to the setting that switches it on. | P3 | FRS-BB-1372 |
| URS-BB-1254 | A user viewing a patient's Test history can open a verified result's correction form from there, without first finding the tube on Specimens. | P2 | FRS-BB-1373 |
