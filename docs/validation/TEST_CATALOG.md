# Formal test identifiers (`TEST-BB-*`)

These IDs are **validation evidence handles**. They are not a claim that the
software is AABB-accredited or FDA-cleared. Remaining automated tests stay
citable by class or method name until an ID is assigned.

Numbering: `TEST-BB-NNN` is assigned once and is not reused. Next free ID:
**TEST-BB-1609**. Withdrawn when the two development branches were combined
(their feature was replaced): TEST-BB-497, TEST-BB-1283, TEST-BB-1355, TEST-BB-1449.

| ID | Layer | Test | Traces to |
|---|---|---|---|
| TEST-BB-001 | I | `IdentitySpoofingRegressionTests` | URS-BB-147 / FRS-BB-181 / RISK-BB-254 |
| TEST-BB-002 | I | `AuthSessionServiceTests` | URS-BB-147 / FRS-BB-181 / RISK-BB-254 |
| TEST-BB-003 | D | `AuthSessionValidityRuleTests` | URS-BB-147 / FRS-BB-181 / RISK-BB-254 |
| TEST-BB-004 | I | `AuthSessionServiceTests.AssignRoles_RevokesOutstandingSessions` | URS-BB-148 / FRS-BB-182 / RISK-BB-255 |
| TEST-BB-005 | I | `AuthSessionServiceTests.UpdateRolePermissions_RevokesSessionsForRoleMembers` | URS-BB-148 / FRS-BB-182 / RISK-BB-255 |
| TEST-BB-006 | I | `ElectronicXmHistoryRegressionTests.AntibodyAddedAfterEligibleAssess_BlocksElectronicXmRecord` | URS-BB-149 / FRS-BB-183 / RISK-BB-256 |
| TEST-BB-007 | D | `AuditHashChainRuleTests` | URS-BB-150 / FRS-BB-184 / RISK-BB-257 |
| TEST-BB-008 | I | `AuditHashChainTests` | URS-BB-150 / FRS-BB-184 / RISK-BB-257 |
| TEST-BB-009 | I | `Phase4IssuingTests.Transfusion_MissingPatientIdentifiers_IsHardStopped` | URS-BB-151 / FRS-BB-185 / RISK-BB-258 |
| TEST-BB-010 | I | `Phase4IssuingTests.Transfusion_MismatchedPatientIdentifiers_IsHardStopped` | URS-BB-151 / FRS-BB-185 / RISK-BB-258 |
| TEST-BB-011 | I | `Phase4IssuingTests.Transfusion_IsbtUnit_RequiresIdentityAndMatchingScan` | URS-BB-151 / FRS-BB-185 / RISK-BB-258 |
| TEST-BB-012 | I | `Phase4IssuingTests.Transfusion_RequireSecondVerifier_WithoutElectronicId_NeedsDirectoryUser` | URS-BB-151 / FRS-BB-185 / RISK-BB-258 |
| TEST-BB-013 | D | `IsbtLicensedCatalogImportRuleTests` | URS-BB-152 / FRS-BB-186 / RISK-BB-259 |
| TEST-BB-014 | I | `IsbtLicensedCatalogImportTests` | URS-BB-152 / FRS-BB-186 / RISK-BB-259 |
| TEST-BB-015 | I | `Hl7EndpointAuthorizationTests` | URS-BB-153 / FRS-BB-187 / RISK-BB-260 |
| TEST-BB-016 | D | `HttpSecurityHeaderPolicyTests` | URS-BB-154 / FRS-BB-188 / RISK-BB-261 |
| TEST-BB-017 | I | `TestCatalogPackagingTests.FormalIds_AreUnique` | URS-BB-155 / FRS-BB-189 / RISK-BB-262 |
| TEST-BB-018 | D | `DowntimeReconciliationAuthorizationRuleTests` | URS-BB-156 / FRS-BB-190 / RISK-BB-263 |
| TEST-BB-019 | I | `DowntimeReconciliationTests` | URS-BB-156 / FRS-BB-190 / RISK-BB-263 |
| TEST-BB-020 | I | `IssueGateSafetyRegressionTests` | URS-BB-008 / FRS-BB-032 / RISK-BB-007 |
| TEST-BB-021 | I | `MergedPatientClinicalUseTests` | URS-BB-015 / FRS-BB-003 / RISK-BB-015 |
| TEST-BB-022 | I | `ElectronicCrossmatchEligibilityTests.Assess_OpenAntibodyIdWorkup_BlocksEligibility` | URS-BB-009 / FRS-BB-033 / RISK-BB-168 |
| TEST-BB-023 | D | `LookbackAuthorizationRuleTests` | URS-BB-113 / FRS-BB-147 / RISK-BB-120 |
| TEST-BB-024 | I | `LookbackSearchAuthorizationTests` | URS-BB-113 / FRS-BB-147 / RISK-BB-120 |
| TEST-BB-025 | I | `TestCatalogPackagingTests.CitedClasses_HaveSourceFiles` | URS-BB-157 / FRS-BB-191 / RISK-BB-264 |
| TEST-BB-026 | I | `AllocationIssueConcurrencyTests` | URS-BB-007 / FRS-BB-041 / RISK-BB-006 |
| TEST-BB-027 | I | `PatientMergeServiceTests` | URS-BB-017 / FRS-BB-003 / RISK-BB-017 |
| TEST-BB-028 | I | `ProductRetypeServiceTests` | URS-BB-018 / FRS-BB-051 / RISK-BB-018 |
| TEST-BB-029 | D | `IssueAuthorizationRuleTests` | URS-BB-006 / FRS-BB-040 / RISK-BB-019 |
| TEST-BB-030 | D | `ImmunoAuthorizationRuleTests` | URS-BB-002 / FRS-BB-002 / RISK-BB-021 |
| TEST-BB-031 | A | `IccbbaExtractParserTests` | URS-BB-159 / FRS-BB-193 / RISK-BB-266 |
| TEST-BB-032 | I | `IccbbaExtractImportTests` | URS-BB-159 / FRS-BB-193 / RISK-BB-266 |
| TEST-BB-033 | I | `SeederTests.Seed_DoesNotRevertLicensedProductCode` | URS-BB-159 / FRS-BB-193 / RISK-BB-266 |
| TEST-BB-034 | D | `CrossmatchSettingsValidatorTests` | URS-BB-160 / FRS-BB-194 |
| TEST-BB-035 | I | `CrossmatchSettingsTests` | URS-BB-160 / FRS-BB-194 |
| TEST-BB-036 | I | `FdaAabbScenarioTests.PregnantPatientSpecimen_ExpiresAt72HourAlloimmunizationWindow` | URS-BB-003 / FRS-BB-010 |
| TEST-BB-037 | I | `FdaAabbScenarioTests.AutologousUnit_IssuesOnlyToReservedPatient` | URS-BB-008 / FRS-BB-032 |
| TEST-BB-038 | I | `FdaAabbScenarioTests.DirectedUnit_ConvertWithoutSecondVerifier_IsHardStopped` | URS-BB-024 / FRS-BB-053 |
| TEST-BB-039 | I | `FdaAabbScenarioTests.LookbackByDin_ListsSeededRecipientAndPendingNotification` | URS-BB-113 / FRS-BB-147 / FRS-BB-165 |
| TEST-BB-040 | I | `FdaAabbScenarioTests.EmergencyRelease_CarriesIncompleteTestingStatement` | URS-BB-006 / FRS-BB-040 |
| TEST-BB-041 | I | `FdaAabbScenarioTests.AntiKPatient_UntypedOrKPositiveUnit_RequiresAntigenNegOverride` | URS-BB-005 / FRS-BB-030 |
| TEST-BB-042 | I | `FdaAabbScenarioTests.QuarantineMissingAndExpiredUnits_AreNotIssuable` | URS-BB-006 / FRS-BB-031 |
| TEST-BB-043 | I | `FdaAabbScenarioTests.AboSelfVerify_IsBlockedBySeededFacilityPolicy` | URS-BB-020 / FRS-BB-022 |
| TEST-BB-044 | I | `FdaAabbScenarioTests.ReactionInvestigation_HasClericalCheckAndDat` | URS-BB-036 / FRS-BB-066 |
| TEST-BB-045 | I | `FdaAabbScenarioTests.SeededClinicalActions_ProduceAuditEvents` | URS-BB-011 / FRS-BB-060 |
| TEST-BB-046 | I | `FdaAabbScenarioTests.PatriciaDemo_IsElectronicXmEligible_WhenFacilityAllows` | URS-BB-009 / FRS-BB-033 |
| TEST-BB-047 | I | `TestWorklistTests.PendingWorklist_SurfacesBloodTypeAntibodyHistoryAndSpecimenExpiry` | URS-BB-161 / FRS-BB-195 / RISK-BB-267 |
| TEST-BB-048 | I | `InventoryServiceTests.ListExpected_FlagsOverdueWhenPastDue` | URS-BB-162 / FRS-BB-196 / RISK-BB-268 |
| TEST-BB-049 | I | `Phase4IssuingTests.Issue_SetsCoolerAndAppearsOnInTransitWorklist` | URS-BB-163 / FRS-BB-197 / RISK-BB-269 |
| TEST-BB-050 | I | `ReactionInvestigationServiceTests.ListDtos_SurfacesPatientUnitTypeAndWorkupIncomplete` | URS-BB-164 / FRS-BB-198 / RISK-BB-270 |
| TEST-BB-051 | I | `Phase5Hl7Tests.Replay_AfterPatientExists_ResolvesMappingError` | URS-BB-165 / FRS-BB-199 / RISK-BB-271 |
| TEST-BB-052 | I | `TestWorklistTests.PendingWorklist_InterfaceResult_CanVerifyWithoutReentry` | URS-BB-166 / FRS-BB-200 / RISK-BB-272 |
| TEST-BB-053 | I | `Phase7BillingTests.ReviewQueueDtos_SurfaceMrnUnitAndQueuedDft` | URS-BB-167 / FRS-BB-201 / RISK-BB-273 |
| TEST-BB-054 | I | `TestWorklistTests.PendingWorklist_SurfacesElectronicXmHoldAndOpenAntibodyId` | URS-BB-168 / FRS-BB-202 / RISK-BB-274 |
| TEST-BB-055 | I | `InventoryServiceTests.ListQuarantine_SurfacesRetypeMismatch` | URS-BB-169 / FRS-BB-203 / RISK-BB-275 |
| TEST-BB-056 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-170 / FRS-BB-204 / RISK-BB-276 |
| TEST-BB-057 | I | `Phase4IssuingTests.Transfusion_ReactionCompleted_QuarantinesRemainder` | URS-BB-171 / FRS-BB-205 / RISK-BB-277 |
| TEST-BB-058 | I | `Phase5Hl7Tests.InboundOrm_UnknownPatient_ProducesApplicationErrorAndQueuesIt` | URS-BB-172 / FRS-BB-206 / RISK-BB-278 |
| TEST-BB-059 | I | `Phase5Hl7Tests.InboundRas_DocumentsTransfusionOnIssuedUnitWithoutRekey` | URS-BB-173 / FRS-BB-207 / RISK-BB-279 |
| TEST-BB-060 | I | `Phase7BillingTests.ReviewQueueDtos_KeepReviewedUntilExported` | URS-BB-174 / FRS-BB-208 / RISK-BB-280 |
| TEST-BB-061 | I | `TestWorklistTests.PendingWorklist_PostedInterface_SurfacesResultAndVerifyAction` | URS-BB-175 / FRS-BB-209 / RISK-BB-281 |
| TEST-BB-062 | I | `InventoryServiceTests.ListOnHold_SurfacesProductAndHoldReason` | URS-BB-176 / FRS-BB-210 / RISK-BB-282 |
| TEST-BB-063 | I | `Phase4IssuingTests.EmergencyRelease_AppearsOnRetrospectiveWorklist_UntilCompatibleXm` | URS-BB-177 / FRS-BB-211 / RISK-BB-283 |
| TEST-BB-064 | I | `ReactionInvestigationServiceTests.ListDtos_SurfacesAboIncompatibilityAndEmergencyIssueContext` | URS-BB-178 / FRS-BB-212 / RISK-BB-284 |
| TEST-BB-065 | I | `Phase5Hl7Tests.OutboundSender_Aa_ResolvesErrorQueue` | URS-BB-179 / FRS-BB-213 / RISK-BB-285 |
| TEST-BB-066 | I | `SeederTests.Seed_HelenHl7Order_SurfacesPostedInterfaceValueAndVerifyAction` | URS-BB-180 / FRS-BB-214 / RISK-BB-286 |
| TEST-BB-067 | I | `SeederTests.Seed_ChargeRulesDoNotOverlapBillingCatalogs` | URS-BB-181 / FRS-BB-215 / RISK-BB-287 |
| TEST-BB-068 | I | `TestWorklistTests.PendingWorklist_SurfacesAboRhDeltaHold_OnEnteredAborh` | URS-BB-182 / FRS-BB-216 / RISK-BB-288 |
| TEST-BB-069 | I | `SeederTests.Seed_PendingRetypeWorklist_IncludesRetDemoUnits` | URS-BB-183 / FRS-BB-217 / RISK-BB-289 |
| TEST-BB-070 | I | `Phase4IssuingTests.ListReadyToIssue_SurfacesUnitPatientAndXmStatusAfterAllocate` | URS-BB-184 / FRS-BB-218 / RISK-BB-290 |
| TEST-BB-071 | I | `ReactionInvestigationServiceTests.ListDtos_SurfacesRepeatAboRhDiscrepancy` | URS-BB-185 / FRS-BB-219 / RISK-BB-291 |
| TEST-BB-072 | I | `SeederTests.Seed_HelenHl7Messages_SurfacePlacerTestAndUnit` | URS-BB-186 / FRS-BB-220 / RISK-BB-292 |
| TEST-BB-073 | I | `SeederTests.Seed_HelenHl7Bpam_SurfacesVolumeLocationAndTransfusionist` | URS-BB-187 / FRS-BB-221 / RISK-BB-293 |
| TEST-BB-074 | I | `FdaAabbScenarioTests.PatriciaDemo_ElectronicXm_IsOffUntilFacilityAllows` | URS-BB-189 / FRS-BB-223 / RISK-BB-295 |
| TEST-BB-075 | I | `Phase3ServicesTests.ResultSourcedAntigen_ChangeWithoutOverride_IsRejected` | URS-BB-190 / FRS-BB-224 / RISK-BB-296 |
| TEST-BB-076 | D | `ImmunoAuthorizationRuleTests.ResultSourcedAntigenChange_WithoutOverride_IsHardStop` | URS-BB-190 / FRS-BB-224 / RISK-BB-296 |
| TEST-BB-077 | D | `FacilityPolicyValidatorTests.SecondVerifierFlags_RemainOptional` | URS-BB-191 / FRS-BB-225 / RISK-BB-297 |
| TEST-BB-078 | D | `ActionCatalogValidatorTests` | URS-BB-192 / FRS-BB-226 |
| TEST-BB-079 | D | `ActionDefinitionAuthorizationRuleTests`; `ActionBillingAuthorizationRuleTests` | URS-BB-194 / FRS-BB-228 |
| TEST-BB-080 | I | `OrderActionTests.AddAction_ToProductOrder_ListsPendingAction` | URS-BB-192 / FRS-BB-226 |
| TEST-BB-081 | I | `OrderActionTests.OrderLinkedIrradiate_TransfersAllocation_BillsAction_AndLeavesResultAssigned` | URS-BB-193 / URS-BB-194 / FRS-BB-227 / FRS-BB-228 |
| TEST-BB-082 | I | `OrderActionTests.StandaloneModify_StillQuarantines_AndDoesNotBill` | URS-BB-193 / FRS-BB-062 / FRS-BB-227 |
| TEST-BB-083 | I | `ActionDefinitionAuthorizationTests`; `ActionBillingAuthorizationTests` | URS-BB-194 / FRS-BB-228 |
| TEST-BB-084 | I | `OrderActionTests` | URS-BB-193 / FRS-BB-229 |
| TEST-BB-085 | I | `PatientAllocationTests.Allocate_AntiK_Level1Override_IsBlocked`; `PatientAllocationTests.AllocateUnit_AntiK_RequiresPrivilegedOverrideRow`; `PatientAllocationTests.ListCompatibleUnits_FlagsUntypedAndAntigenPositive` | URS-BB-196 / FRS-BB-231 / RISK-BB-298 |
| TEST-BB-086 | I | `Phase7BillingTests.Return_CancelsOpenIssueCharge_AndLeavesExported` | URS-BB-197 / FRS-BB-232 / RISK-BB-299 |
| TEST-BB-087 | I | `ReactionInvestigationServiceTests.Update_DiscardedUnit_SavesWorkupWhenRemainderCannotBeHeld` | URS-BB-198 / FRS-BB-233 / RISK-BB-300 |
| TEST-BB-088 | I | `ComplianceWorkflowTests.RecallByDin_IssuedUnit_OpensOneNotification_AndSecondRecallDoesNotDuplicate` | URS-BB-199 / FRS-BB-234 / RISK-BB-301 |
| TEST-BB-089 | I | `Phase5Hl7Tests.Replay_WhenEndpointDisallows_DoesNotReprocess` | URS-BB-200 / FRS-BB-235 / RISK-BB-302 |
| TEST-BB-090 | I | `Phase5Hl7Tests.InboundOru_LinksNamedAcceptedSpecimen_AndPosts`; `Phase5Hl7Tests.InboundOru_RejectsNamedSpecimenForAnotherPatient` | URS-BB-201 / FRS-BB-236 / RISK-BB-303 |
| TEST-BB-091 | I | `Phase7BillingTests.Invalidate_CancelsOpenTestCharge_AndLeavesExported` | URS-BB-202 / FRS-BB-237 / RISK-BB-304 |
| TEST-BB-092 | D | `AboRhDeltaRuleTests.OpensOverride_OnlyForBlockedOverridableDelta` | URS-BB-203 / FRS-BB-238 / RISK-BB-305 |
| TEST-BB-093 | D | `ReceiveAppearanceRuleTests.SuggestedSupplierReturnReason_UsesDefect_AndKeepsTypedReason` | URS-BB-204 / FRS-BB-239 / RISK-BB-306 |
| TEST-BB-094 | I | `Phase4IssuingTests.ListReadyToIssue_FlagsCellularUnitWhenSecondAboIsMissing` | URS-BB-205 / FRS-BB-240 / RISK-BB-307 |
| TEST-BB-095 | D | `ReactionFatalityFollowUpRuleTests.ClosedFatality_StaysDueUntilCberAndWrittenReport` | URS-BB-206 / FRS-BB-241 / RISK-BB-308 |
| TEST-BB-096 | I | `ComplianceWorkflowTests.ListOpenNotifications_IncludesPending_AndOmitsCompleted` | URS-BB-207 / FRS-BB-242 / RISK-BB-309 |
| TEST-BB-097 | I | `Phase5Hl7Tests.ResolveQueueItem_ClearsTheRow_WithoutReprocessing` | URS-BB-208 / FRS-BB-243 / RISK-BB-310 |
| TEST-BB-098 | I | `Phase5Hl7Tests.InboundOrm_StatPriority_CreatesStatOrder`; `Hl7MapperTests.OrmMapper_MapsPriorityCodes` | URS-BB-209 / FRS-BB-244 / RISK-BB-311 |
| TEST-BB-099 | I | `Phase7BillingTests.ReviewQueueDtos_ShowActionCodeAndUnit` | URS-BB-210 / FRS-BB-245 / RISK-BB-312 |
| TEST-BB-100 | I | `TestWorklistTests.PendingWorklist_ListsRushPriorityAheadOfNewerRoutine` | URS-BB-211 / FRS-BB-246 / RISK-BB-313 |
| TEST-BB-101 | I | `InventoryServiceTests.Discard_NearExpiryUnit_LeavesTheBoard` | URS-BB-212 / FRS-BB-247 / RISK-BB-314 |
| TEST-BB-102 | I | `ReturnDisposalRuleTests` | URS-BB-213 / FRS-BB-248 / RISK-BB-315 |
| TEST-BB-103 | I | `ReactionInvestigationServiceTests.Update_IncompleteWorkup_DoesNotClose` | URS-BB-214 / FRS-BB-249 / RISK-BB-316 |
| TEST-BB-104 | I | `LookbackSearchAuthorizationTests.RecordAttempt_CompletedWithoutPhysician_StaysOnTheBoard` | URS-BB-215 / FRS-BB-250 / RISK-BB-317 |
| TEST-BB-105 | I | `Phase5Hl7Tests.OutboundSender_ExhaustedRetries_DoesNotSend` | URS-BB-216 / FRS-BB-251 / RISK-BB-318 |
| TEST-BB-106 | I | `Phase5Hl7Tests.InboundAdt_SparseA08_KeepsNameSexAndDateOfBirth` | URS-BB-217 / FRS-BB-252 / RISK-BB-319 |
| TEST-BB-107 | I | `Phase7BillingTests.Cancel_UnsentDft_IsWithheldFromSend` | URS-BB-218 / FRS-BB-253 / RISK-BB-320 |
| TEST-BB-108 | I | `TestWorklistTests.PendingWorklist_ExpiredSpecimen_DoesNotOfferVerify` | URS-BB-219 / FRS-BB-254 / RISK-BB-321 |
| TEST-BB-109 | I | `ProductRetypeServiceTests.MatchingRetype_OutdatedUnit_DoesNotBecomeAvailable` | URS-BB-220 / FRS-BB-255 / RISK-BB-322 |
| TEST-BB-110 | I | `Phase4IssuingTests.ListReadyToIssue_ExpiredSpecimen_DoesNotOfferIssue` | URS-BB-221 / FRS-BB-256 / RISK-BB-323 |
| TEST-BB-111 | I | `ReactionInvestigationServiceTests.RecordFatalityFollowUp_SecondStamp_DoesNotRewrite` | URS-BB-222 / FRS-BB-257 / RISK-BB-324 |
| TEST-BB-112 | I | `LookbackSearchAuthorizationTests.Recall_ReturnedThenReissued_NotifiesTheCurrentRecipient` | URS-BB-223 / FRS-BB-258 / RISK-BB-325 |
| TEST-BB-113 | I | `Phase5Hl7Tests.Replay_AlreadyApplied_DoesNotRunAgain` | URS-BB-224 / FRS-BB-259 / RISK-BB-326 |
| TEST-BB-114 | I | `Phase5Hl7Tests.InboundOru_CancelledOrder_DoesNotPost`; `InterfaceResultAcceptanceRuleTests.ClosedOrder_HardStop` | URS-BB-225 / FRS-BB-260 / RISK-BB-327 |
| TEST-BB-115 | I | `Phase7BillingTests.Export_UnacceptedDft_StaysOnTheQueue`; `BillingDftExportRuleTests.UnacceptedDft_HardStops` | URS-BB-226 / FRS-BB-261 / RISK-BB-328 |
| TEST-BB-116 | I | `TestWorklistTests.PendingWorklist_HeldOrder_DoesNotOfferEnter` | URS-BB-227 / FRS-BB-262 / RISK-BB-329 |
| TEST-BB-117 | I | `InventoryServiceTests.ReceiveExpected_OutdatedUnit_DoesNotEnterStock` | URS-BB-228 / FRS-BB-263 / RISK-BB-330 |
| TEST-BB-118 | I | `Phase4IssuingTests.ListReadyToIssue_OutdatedUnit_DoesNotOfferIssue` | URS-BB-229 / FRS-BB-264 / RISK-BB-331 |
| TEST-BB-119 | I | `ReactionInvestigationServiceTests.Update_FatalSeverity_StartsFatalityFollowUp` | URS-BB-230 / FRS-BB-265 / RISK-BB-332 |
| TEST-BB-120 | I | `LookbackSearchAuthorizationTests.RecordAttempt_FinishedNotification_DoesNotChange` | URS-BB-231 / FRS-BB-266 / RISK-BB-333 |
| TEST-BB-121 | I | `Phase5Hl7Tests.Replay_ErroredCopy_WhenSiblingAlreadyApplied_DoesNotRunAgain` | URS-BB-232 / FRS-BB-267 / RISK-BB-334 |
| TEST-BB-122 | D,I | `ProductSelectionOrderTests.OwnRestrictedUnit_PrecedesIdentical_WhichPrecedesSubstitute`; `PatientAllocationTests.ListCompatibleUnits_RanksOwnRestrictedAndIdenticalBeforeSubstitute` | URS-BB-233 / FRS-BB-268 / RISK-BB-335 |
| TEST-BB-123 | I | `PatientAllocationTests.ListCompatibleUnits_OmitsOutdatedUnit` | URS-BB-234 / FRS-BB-269 / RISK-BB-336 |
| TEST-BB-124 | I | `PatientAllocationTests.ListCompatibleUnits_MarksUnitInsideNearExpiryWindow` | URS-BB-235 / FRS-BB-270 / RISK-BB-337 |
| TEST-BB-125 | D,I | `SpecialTransfusionRequirementRuleTests.UnitSelection_OmitsMissingProductAttribute_KeepsAcknowledgmentOnly`; `SpecialTransfusionRequirementRuleTests.UnitSelection_OmitsUnitThatIsNotAntigenNegative`; `PatientAllocationTests.ListCompatibleUnits_OmitsUnitThatFailsSpecialRequirement`; `PatientAllocationTests.ListCompatibleUnits_KeepsUnitForAcknowledgmentOnlyRequirement` | URS-BB-236 / FRS-BB-271 / RISK-BB-338 |
| TEST-BB-126 | D | `CurrentSpecimenBannerTests` | URS-BB-237 / FRS-BB-272 / RISK-BB-339 |
| TEST-BB-127 | D,I | `CrossmatchRuleTests.CurrentCompatible_MatchesTheIssuePredicate`; `PatientAllocationTests.ListCompatibleUnits_ListsCurrentCrossmatchAheadOfShorterDatedUnit` | URS-BB-238 / FRS-BB-273 / RISK-BB-340 |
| TEST-BB-128 | D | `SecondAboDeterminationRuleTests.ChartNotice_OnlyWhenRequiredAndCurrentTypeLacksAMatch` | URS-BB-239 / FRS-BB-274 / RISK-BB-341 |
| TEST-BB-129 | D,I | `CrossmatchRuleTests.CountsAsIncompatible_MatchesTheIssuePredicate`; `PatientAllocationTests.ListCompatibleUnits_ListsIncompatibleCrossmatchAfterUnmatchedUnit` | URS-BB-240 / FRS-BB-275 / RISK-BB-342 |
| TEST-BB-130 | D | `ElectronicCrossmatchBannerTests.Notice_ShowsBlockingReasonOnlyWhenNotEligible` | URS-BB-241 / FRS-BB-276 / RISK-BB-343 |
| TEST-BB-131 | D,I | `AntibodyIdentificationHistoryPostRuleTests.ReadyToIssueNotice_UsesTheIssueWarning`; `Phase4IssuingTests.ListReadyToIssue_FlagsOpenAntibodyWorkupWithoutRemovingTheRow` | URS-BB-242 / FRS-BB-277 / RISK-BB-344 |
| TEST-BB-132 | I | `Phase4IssuingTests.ListReadyToIssue_MarksUnitInsideTheIssueNearExpiryWindow` | URS-BB-243 / FRS-BB-278 / RISK-BB-345 |
| TEST-BB-133 | I | `Phase4IssuingTests.ListReadyToIssue_ShowsElectronicCrossmatchBlockingReason` | URS-BB-244 / FRS-BB-279 / RISK-BB-346 |
| TEST-BB-134 | D, I | `CrossmatchRuleTests.DescribeReadyToIssue_MatchesTheStandardIssueEvaluation`; `Phase4IssuingTests.ListReadyToIssue_MarksMissingCrossmatchAndKeepsIncompatibleIssuable` | URS-BB-245 / FRS-BB-280 / RISK-BB-347 |
| TEST-BB-135 | D, I | `SpecialTransfusionRequirementRuleTests.ReadyToIssueNotice_UsesTheUnitFactHardStop`; `Phase4IssuingTests.ListReadyToIssue_MarksUnmetSpecialRequirementWithoutOfferingIssue` | URS-BB-246 / FRS-BB-281 / RISK-BB-348 |
| TEST-BB-136 | D, I | `BloodAttributeCompatibilityRuleTests.ReadyToIssueNotice_UsesTheIssueWarning`; `Phase4IssuingTests.ListReadyToIssue_MarksAntigenWarningWithoutRemovingTheRow` | URS-BB-247 / FRS-BB-282 / RISK-BB-349 |
| TEST-BB-137 | D, I | `IssueGateTests.DescribeAboRhDiscrepancy_MatchesTheIssueGate`; `Phase4IssuingTests.ListReadyToIssue_MarksUnresolvedAboRhDiscrepancy` | URS-BB-248 / FRS-BB-283 / RISK-BB-350 |
| TEST-BB-138 | D | `IssueGateTests.PatientBannerNotice_UsesTheDisagreementWarning` | URS-BB-249 / FRS-BB-284 / RISK-BB-351 |
| TEST-BB-139 | D | `ReactionHistoryBannerTests.Notice_NamesARecordedReactionAndStaysQuietOtherwise` | URS-BB-250 / FRS-BB-285 / RISK-BB-352 |
| TEST-BB-140 | I | `Phase4IssuingTests.ListReadyToIssue_MarksRecordedReactionWithoutRemovingTheRow` | URS-BB-251 / FRS-BB-286 / RISK-BB-353 |
| TEST-BB-141 | A | `ReadyToIssueFormCueTests.Notices_RepeatTheReadyToIssueMarks` | URS-BB-252 / FRS-BB-287 / RISK-BB-354 |
| TEST-BB-142 | I | `Phase4IssuingTests.ListReadyToIssue_MarksThisPatientsAutologousAndDirectedUnits` | URS-BB-253 / FRS-BB-288 / RISK-BB-355 |
| TEST-BB-143 | I | `Phase4IssuingTests.ListReadyToIssue_SurfacesUnitPatientAndXmStatusAfterAllocate` | URS-BB-254 / FRS-BB-289 / RISK-BB-356 |
| TEST-BB-144 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-255 / FRS-BB-290 / RISK-BB-357 |
| TEST-BB-145 | I | `Phase4IssuingTests.ListReadyToIssue_SurfacesUnitPatientAndXmStatusAfterAllocate` | URS-BB-256 / FRS-BB-291 / RISK-BB-358 |
| TEST-BB-146 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-257 / FRS-BB-292 / RISK-BB-359 |
| TEST-BB-147 | I | `PatientAllocationTests.Allocate_Rbc_OrdersCxm_AndListsReserved` | URS-BB-258 / FRS-BB-293 / RISK-BB-360 |
| TEST-BB-148 | I | `Phase4IssuingTests.ListReadyToIssue_SurfacesUnitPatientAndXmStatusAfterAllocate` | URS-BB-259 / FRS-BB-294 / RISK-BB-361 |
| TEST-BB-149 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-260 / FRS-BB-295 / RISK-BB-362 |
| TEST-BB-150 | I | `PatientAllocationTests.Allocate_Rbc_OrdersCxm_AndListsReserved` | URS-BB-261 / FRS-BB-296 / RISK-BB-363 |
| TEST-BB-151 | I | `Phase4IssuingTests.ListReadyToIssue_SurfacesUnitPatientAndXmStatusAfterAllocate` | URS-BB-262 / FRS-BB-297 / RISK-BB-364 |
| TEST-BB-152 | I | `Phase4IssuingTests.ListReadyToIssue_SurfacesUnitPatientAndXmStatusAfterAllocate` | URS-BB-263 / FRS-BB-298 / RISK-BB-365 |
| TEST-BB-153 | I | `PatientAllocationTests.Allocate_Rbc_OrdersCxm_AndListsReserved` | URS-BB-264 / FRS-BB-299 / RISK-BB-366 |
| TEST-BB-154 | I | `Phase4IssuingTests.ListReadyToIssue_SurfacesUnitPatientAndXmStatusAfterAllocate` | URS-BB-265 / FRS-BB-300 / RISK-BB-367 |
| TEST-BB-155 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-266 / FRS-BB-301 / RISK-BB-368 |
| TEST-BB-156 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-267 / FRS-BB-302 / RISK-BB-369 |
| TEST-BB-157 | I | `PatientAllocationTests.Allocate_Rbc_OrdersCxm_AndListsReserved` | URS-BB-268 / FRS-BB-303 / RISK-BB-370 |
| TEST-BB-158 | I | `PatientAllocationTests.Allocate_Rbc_OrdersCxm_AndListsReserved` | URS-BB-269 / FRS-BB-304 / RISK-BB-371 |
| TEST-BB-159 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-270 / FRS-BB-305 / RISK-BB-372 |
| TEST-BB-160 | I | `PatientAllocationTests.Allocate_Rbc_OrdersCxm_AndListsReserved` | URS-BB-271 / FRS-BB-306 / RISK-BB-373 |
| TEST-BB-161 | I | `ReadyToIssueFormCueTests.Notices_RepeatTheReadyToIssueMarks` | URS-BB-272 / FRS-BB-307 / RISK-BB-374 |
| TEST-BB-162 | I | `PatientAllocationTests.Allocate_Rbc_OrdersCxm_AndListsReserved` | URS-BB-273 / FRS-BB-308 / RISK-BB-375 |
| TEST-BB-163 | I | `Phase10PatientWorkspaceTests.ProductHistory_IsPatientScoped` | URS-BB-274 / FRS-BB-309 / RISK-BB-376 |
| TEST-BB-164 | I | `Phase10PatientWorkspaceTests.ProductHistory_IsPatientScoped` | URS-BB-275 / FRS-BB-310 / RISK-BB-377 |
| TEST-BB-165 | I | `Phase10PatientWorkspaceTests.ProductHistory_IsPatientScoped` | URS-BB-276 / FRS-BB-311 / RISK-BB-378 |
| TEST-BB-166 | I | `Phase10PatientWorkspaceTests.ProductHistory_IsPatientScoped` | URS-BB-277 / FRS-BB-312 / RISK-BB-379 |
| TEST-BB-167 | I | `Phase10PatientWorkspaceTests.ProductHistory_IsPatientScoped` | URS-BB-278 / FRS-BB-313 / RISK-BB-380 |
| TEST-BB-168 | I | `Phase10PatientWorkspaceTests.ProductHistory_IsPatientScoped` | URS-BB-279 / FRS-BB-314 / RISK-BB-381 |
| TEST-BB-169 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-280 / FRS-BB-315 / RISK-BB-382 |
| TEST-BB-170 | U | `IssuedToNoticeTests.IssuedToNotice_NamesThePerson` | URS-BB-281 / FRS-BB-316 / RISK-BB-383 |
| TEST-BB-171 | I | `Phase4IssuingTests.EmergencyRelease_AppearsOnRetrospectiveWorklist_UntilCompatibleXm` | URS-BB-282 / FRS-BB-317 / RISK-BB-384 |
| TEST-BB-172 | I | `Phase10PatientWorkspaceTests.ProductHistory_IsPatientScoped` | URS-BB-283 / FRS-BB-318 / RISK-BB-385 |
| TEST-BB-173 | U | `CoolerNoticeTests.CoolerNotice_NamesTheContainer` | URS-BB-284 / FRS-BB-319 / RISK-BB-386 |
| TEST-BB-174 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-285 / FRS-BB-320 / RISK-BB-387 |
| TEST-BB-175 | I | `Phase4IssuingTests.EmergencyRelease_AppearsOnRetrospectiveWorklist_UntilCompatibleXm` | URS-BB-286 / FRS-BB-321 / RISK-BB-388 |
| TEST-BB-176 | U | `RetrospectiveFollowUpNoticeTests.RetrospectiveFollowUpNotice_NamesCustody` | URS-BB-287 / FRS-BB-322 / RISK-BB-389 |
| TEST-BB-177 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-288 / FRS-BB-323 / RISK-BB-390 |
| TEST-BB-178 | U | `IssuedToLocationNoticeTests.IssuedToLocationNotice_NamesTheWard` | URS-BB-289 / FRS-BB-324 / RISK-BB-391 |
| TEST-BB-179 | I | `Phase4IssuingTests.EmergencyRelease_AppearsOnRetrospectiveWorklist_UntilCompatibleXm` | URS-BB-290 / FRS-BB-325 / RISK-BB-392 |
| TEST-BB-180 | I | `Phase10PatientWorkspaceTests.ProductHistory_IsPatientScoped` | URS-BB-291 / FRS-BB-326 / RISK-BB-393 |
| TEST-BB-181 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-292 / FRS-BB-327 / RISK-BB-394 |
| TEST-BB-182 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-293 / FRS-BB-328 / RISK-BB-395 |
| TEST-BB-183 | U | `IssuedByNoticeTests.IssuedByNotice_NamesTheTechnologist` | URS-BB-294 / FRS-BB-329 / RISK-BB-396 |
| TEST-BB-184 | I | `Phase4IssuingTests.EmergencyRelease_AppearsOnRetrospectiveWorklist_UntilCompatibleXm` | URS-BB-295 / FRS-BB-330 / RISK-BB-397 |
| TEST-BB-185 | U | `RetrospectiveFollowUpNoticeTests.RetrospectiveFollowUpNotice_NamesCustody` | URS-BB-296 / FRS-BB-331 / RISK-BB-398 |
| TEST-BB-186 | I | `Phase4IssuingTests.EmergencyRelease_AppearsOnRetrospectiveWorklist_UntilCompatibleXm` | URS-BB-297 / FRS-BB-332 / RISK-BB-399 |
| TEST-BB-187 | U | `EmergencyReleaseReasonNoticeTests.EmergencyReleaseReasonNotice_NamesTheReason` | URS-BB-298 / FRS-BB-333 / RISK-BB-400 |
| TEST-BB-188 | I | `Phase10PatientWorkspaceTests.ProductHistory_IsPatientScoped` | URS-BB-299 / FRS-BB-334 / RISK-BB-401 |
| TEST-BB-189 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-300 / FRS-BB-335 / RISK-BB-402 |
| TEST-BB-190 | U | `EmergencyReleaseReasonNoticeTests.EmergencyReleaseReasonNotice_NamesTheReason` | URS-BB-301 / FRS-BB-336 / RISK-BB-403 |
| TEST-BB-191 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-302 / FRS-BB-337 / RISK-BB-404 |
| TEST-BB-192 | U | `SecondVerifierNoticeTests.SecondVerifierNotice_NamesTheWitness` | URS-BB-303 / FRS-BB-338 / RISK-BB-405 |
| TEST-BB-193 | I | `Phase4IssuingTests.EmergencyRelease_AppearsOnRetrospectiveWorklist_UntilCompatibleXm` | URS-BB-304 / FRS-BB-339 / RISK-BB-406 |
| TEST-BB-194 | U | `RetrospectiveFollowUpNoticeTests.RetrospectiveFollowUpNotice_NamesCustody` | URS-BB-305 / FRS-BB-340 / RISK-BB-407 |
| TEST-BB-195 | I | `Phase10PatientWorkspaceTests.ProductHistory_IsPatientScoped` | URS-BB-306 / FRS-BB-341 / RISK-BB-408 |
| TEST-BB-196 | I | `Phase4IssuingTests.EmergencyRelease_AppearsOnRetrospectiveWorklist_UntilCompatibleXm` | URS-BB-307 / FRS-BB-342 / RISK-BB-409 |
| TEST-BB-197 | U | `EmergencyReleaseAuthorizerNoticeTests.EmergencyReleaseAuthorizerNotice_NamesTheAuthorizer` | URS-BB-308 / FRS-BB-343 / RISK-BB-410 |
| TEST-BB-198 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-309 / FRS-BB-344 / RISK-BB-411 |
| TEST-BB-199 | U | `EmergencyReleaseAuthorizerNoticeTests.EmergencyReleaseAuthorizerNotice_NamesTheAuthorizer` | URS-BB-310 / FRS-BB-345 / RISK-BB-412 |
| TEST-BB-200 | I | `Phase10PatientWorkspaceTests.ProductHistory_IsPatientScoped` | URS-BB-311 / FRS-BB-346 / RISK-BB-413 |
| TEST-BB-201 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-312 / FRS-BB-347 / RISK-BB-414 |
| TEST-BB-202 | U | `IssueAppearanceNoticeTests.IssueAppearanceNotice_NamesTheCode` | URS-BB-313 / FRS-BB-348 / RISK-BB-415 |
| TEST-BB-203 | I | `Phase4IssuingTests.EmergencyRelease_AppearsOnRetrospectiveWorklist_UntilCompatibleXm` | URS-BB-314 / FRS-BB-349 / RISK-BB-416 |
| TEST-BB-204 | U | `IssueAppearanceNoticeTests.IssueAppearanceNotice_NamesTheCode` | URS-BB-315 / FRS-BB-350 / RISK-BB-417 |
| TEST-BB-205 | I | `Phase10PatientWorkspaceTests.ProductHistory_IsPatientScoped` | URS-BB-316 / FRS-BB-351 / RISK-BB-418 |
| TEST-BB-206 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-317 / FRS-BB-352 / RISK-BB-419 |
| TEST-BB-207 | U | `WardAppearanceNoticeTests.WardAppearanceNotice_NamesTheCode` | URS-BB-318 / FRS-BB-353 / RISK-BB-420 |
| TEST-BB-208 | I | `Phase10PatientWorkspaceTests.ProductHistory_IsPatientScoped` | URS-BB-319 / FRS-BB-354 / RISK-BB-421 |
| TEST-BB-209 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-320 / FRS-BB-355 / RISK-BB-422 |
| TEST-BB-210 | U | `PtagNoticeTests.PtagNotice_NamesTheCode` | URS-BB-321 / FRS-BB-356 / RISK-BB-423 |
| TEST-BB-211 | I | `Phase4IssuingTests.EmergencyRelease_AppearsOnRetrospectiveWorklist_UntilCompatibleXm` | URS-BB-322 / FRS-BB-357 / RISK-BB-424 |
| TEST-BB-212 | U | `PtagNoticeTests.PtagNotice_NamesTheCode` | URS-BB-323 / FRS-BB-358 / RISK-BB-425 |
| TEST-BB-213 | I | `Phase10PatientWorkspaceTests.ProductHistory_IsPatientScoped` | URS-BB-324 / FRS-BB-359 / RISK-BB-426 |
| TEST-BB-214 | I | `Phase4IssuingTests.ListOutstandingIssued_SurfacesUnitAndStaysAfterWardReceipt` | URS-BB-325 / FRS-BB-360 / RISK-BB-427 |
| TEST-BB-215 | U | `CrossmatchStatusNoticeTests.CrossmatchStatusNotice_NamesTheStatus` | URS-BB-326 / FRS-BB-361 / RISK-BB-428 |
| TEST-BB-216 | I | `Phase4IssuingTests.EmergencyRelease_AppearsOnRetrospectiveWorklist_UntilCompatibleXm` | URS-BB-327 / FRS-BB-362 / RISK-BB-429 |
| TEST-BB-217 | U | `CrossmatchStatusNoticeTests.CrossmatchStatusNotice_NamesTheStatus` | URS-BB-328 / FRS-BB-363 / RISK-BB-430 |
| TEST-BB-218 | I | `Phase10PatientWorkspaceTests.ProductHistory_IsPatientScoped` | URS-BB-329 / FRS-BB-364 / RISK-BB-431 |
| TEST-BB-219 | I | `ElectronicXmHistoryRegressionTests.DeactivatedAntibody_BlocksElectronicXm_WithExplainableReason` | URS-BB-330 / FRS-BB-365 / RISK-BB-432 |
| TEST-BB-220 | A | `OpenReactionInvestigationRuleTests.Count_IncludesOpenAndUnderReview_AndOmitsClosed` | URS-BB-331 / FRS-BB-366 / RISK-BB-433 |
| TEST-BB-221 | A | `InTransitAttentionRuleTests.CountOverdue_IncludesOnlyFlagsAlreadyPastTheArrivalWindow` | URS-BB-332 / FRS-BB-367 / RISK-BB-434 |
| TEST-BB-222 | A | `DashboardDueCountTests.RetrospectiveCountOverdue_IncludesOnlyItemsPastTheStoredDueTime` | URS-BB-333 / FRS-BB-368 / RISK-BB-435 |
| TEST-BB-223 | A | `DashboardDueCountTests.FatalityFollowUpDue_CountsClosedCasesThatStillNeedFollowUp` | URS-BB-333 / FRS-BB-368 / RISK-BB-435 |
| TEST-BB-224 | A | `SpecimenReceiptRuleTests`; `Phase3ServicesTests.ReceiveThenAccept_MovesCollectedToAccepted_AndLeavesTheBoard`; `Phase3ServicesTests.Receive_ExpiredCollected_IsHardStopped` | URS-BB-334 / FRS-BB-369 / RISK-BB-436 |
| TEST-BB-225 | A | `ShiftHandoffRuleTests`; `ShiftHandoffServiceTests.Create_WritesSnapshotAndAudit`; `ShiftHandoffServiceTests.Acknowledge_SameUser_IsHardStopped` | URS-BB-335 / FRS-BB-370 / RISK-BB-437 |
| TEST-BB-226 | A | `SpecimenRelabelRuleTests`; `Phase3ServicesTests.Relabel_WritesBarcode_WithReason`; `Phase3ServicesTests.Update_BarcodeChange_IsHardStopped`; `Phase3ServicesTests.Relabel_RejectedSpecimen_IsHardStopped` | URS-BB-336 / FRS-BB-371 / RISK-BB-438 |
| TEST-BB-227 | A | `SupervisorQueueRuleTests`; `SupervisorQueueServiceTests.List_WithInventoryRelease_IncludesQuarantineUnit`; `SupervisorQueueServiceTests.List_WithResultVerifyOnly_OmitsQuarantine`; `SupervisorQueueServiceTests.List_WithoutSupervisorPermissions_IsHardStopped` | URS-BB-337 / FRS-BB-372 / RISK-BB-439 |
| TEST-BB-228 | A | `PatientHistoricalAliasRuleTests`; `PatientServiceTests.Update_WritesDemographics_AndLeavesMrnUnchanged`; `PatientServiceTests.Update_NameChangeWithoutReason_IsHardStopped`; `PatientServiceTests.ListDtos_SearchMatchesPriorNameAlias` | URS-BB-338 / FRS-BB-373 / RISK-BB-440 |
| TEST-BB-229 | A | `Phase5Hl7Tests.InboundAdt_Update_ChangesDemographicsWithoutDuplicating`; `Phase5Hl7Tests.InboundAdt_SparseA08_DoesNotArchiveWhenNameUnchanged` | URS-BB-339 / FRS-BB-374 / RISK-BB-441 |
| TEST-BB-230 | I | `PatientUnmergeRuleTests`; `PatientMergeServiceTests.Unmerge_RestoresOrdersSpecimensAntibodiesAndElution`; `PatientMergeServiceTests.Unmerge_BlankReason_IsHardStopped`; `PatientMergeServiceTests.Unmerge_WithoutPatientMerge_IsRejected`; `PatientMergeServiceTests.Unmerge_SecondTime_IsHardStopped`; `PatientMergeServiceTests.Unmerge_OrderCreatedAfterMerge_IsHardStopped`; `PatientMergeServiceTests.Unmerge_WithoutLedger_IsHardStopped`; `PatientMergeServiceTests.Unmerge_SkippedDuplicateAntibody_StaysOnTheDuplicate` | URS-BB-340 / FRS-BB-375 / RISK-BB-442 |
| TEST-BB-231 | I | `UnitModificationAttributeRuleTests`; `BloodProductModificationServiceTests.Divide_CopiesSourceAntigenTypingOntoEachChild`; `BloodProductModificationServiceTests.Pool_DiscordantAntigen_IsHardStoppedAndSourcesStayAvailable`; `BloodProductModificationServiceTests.Pool_PositiveAndUntyped_CopiesPositive_AndDoesNotClaimAPartialNegative` | URS-BB-341 / FRS-BB-376 / RISK-BB-443 |
| TEST-BB-232 | I | `UnitModificationRestrictionRuleTests`; `BloodProductModificationServiceTests.Divide_CopiesAutologousReservationOntoEachChild`; `BloodProductModificationServiceTests.Pool_AutologousWithAllogeneic_IsHardStoppedAndSourcesStayAvailable`; `BloodProductModificationServiceTests.Pool_SameDirectedPatient_CopiesReservation` | URS-BB-342 / FRS-BB-377 / RISK-BB-444 |
| TEST-BB-233 | I | `UnitModificationEligibilityRuleTests.EvaluateAliquot_VolumeLessThanParent_Passes`; `UnitModificationEligibilityRuleTests.EvaluateAliquot_VolumeNotLessThanParent_HardStops`; `UnitModificationEligibilityRuleTests.EvaluateAliquot_MissingVolume_HardStops`; `BloodProductModificationServiceTests.Aliquot_KeepsParentAvailable_ReducesVolume_AndCopiesTyping`; `BloodProductModificationServiceTests.Aliquot_VolumeNotLessThanParent_IsHardStopped` | URS-BB-343 / FRS-BB-378 / RISK-BB-445 |
| TEST-BB-234 | I | `UnitModificationEligibilityRuleTests.EvaluateDivide_VolumesShortOfSource_HardStops`; `UnitModificationEligibilityRuleTests.EvaluateResultVolume_ExceedsSource_HardStops`; `UnitModificationEligibilityRuleTests.EvaluateResultVolume_NonPositive_HardStops`; `BloodProductModificationServiceTests.Divide_VolumesShortOfSource_IsBlocked`; `BloodProductModificationServiceTests.ApplySingle_ResultVolumeExceedsSource_IsBlocked`; `BloodProductModificationServiceTests.ApplySingle_ResultVolumeWithinSource_Succeeds` | URS-BB-344 / FRS-BB-379 / RISK-BB-446 |
| TEST-BB-235 | I | `UnitModificationEligibilityRuleTests.EvaluatePoolVolumes_MissingAmongKnown_HardStops`; `UnitModificationEligibilityRuleTests.EvaluatePoolVolumes_NonPositive_HardStops`; `UnitModificationEligibilityRuleTests.EvaluatePoolVolumes_NoneRecorded_Passes`; `BloodProductModificationServiceTests.Pool_MissingVolumeAmongKnownVolumes_IsBlocked`; `BloodProductModificationServiceTests.Pool_RecordedVolumes_SumOntoTheResult_AndAuditKeepsTheSources` | URS-BB-345 / FRS-BB-380 / RISK-BB-447 |
| TEST-BB-236 | I | `UnitModificationEligibilityRuleTests.EvaluatePoolLocations_DifferentLocations_HardStops`; `UnitModificationEligibilityRuleTests.EvaluatePoolLocations_AssignedAndUnassigned_HardStops`; `UnitModificationEligibilityRuleTests.EvaluatePoolLocations_AllUnassigned_Passes`; `BloodProductModificationServiceTests.Pool_DifferentLocations_IsBlocked`; `BloodProductModificationServiceTests.Pool_SameLocation_KeepsThatLocationOnTheResult` | URS-BB-346 / FRS-BB-381 / RISK-BB-448 |
| TEST-BB-237 | I | `BloodProductModificationServiceTests.GetHistory_ShowsWhereTheResultWasMade_AfterItIsMoved`; `BloodProductModificationServiceTests.GetHistory_WithoutALocation_ShowsNone` | URS-BB-347 / FRS-BB-382 / RISK-BB-449 |
| TEST-BB-238 | I | `BloodProductModificationServiceTests.GetHistory_ShowsWhereTheResultWasMade_AfterItIsMoved`; `BloodProductModificationServiceTests.GetHistory_StillAtTheCreationLocation_DoesNotMarkAMove`; `BloodProductModificationServiceTests.GetHistory_WithoutALocation_ShowsNone` | URS-BB-348 / FRS-BB-383 / RISK-BB-450 |
| TEST-BB-239 | I | `BloodProductModificationServiceTests.GetHistory_ShowsWhereTheResultWasMade_AfterItIsMoved`; `BloodProductModificationServiceTests.GetHistory_MoveWithoutAStatusRow_ShowsTheNewPlaceWithoutATimeOrReason`; `BloodProductModificationServiceTests.GetHistory_StillAtTheCreationLocation_DoesNotMarkAMove` | URS-BB-349 / FRS-BB-384 / RISK-BB-451 |
| TEST-BB-240 | I | `BloodProductModificationServiceTests.GetHistory_ShowsWhereTheResultWasMade_AfterItIsMoved`; `BloodProductModificationServiceTests.GetHistory_MoveWithoutAPerson_ShowsTimeAndReasonWithoutAName`; `BloodProductModificationServiceTests.GetHistory_MoveWithoutAStatusRow_ShowsTheNewPlaceWithoutATimeOrReason` | URS-BB-350 / FRS-BB-385 / RISK-BB-452 |
| TEST-BB-241 | D | `StorageLocationLabelTests.Format_NamedLocation_UsesTheName`; `StorageLocationLabelTests.Format_BlankOrUnknownName_KeepsTheLocationId`; `StorageLocationLabelTests.Format_NoLocation_DoesNotInventOne` | URS-BB-351 / FRS-BB-386 / RISK-BB-453 |
| TEST-BB-242 | D | `ModificationResultNextStepTests.ReleaseCue_Quarantine_NamesThePlaceAndTheRelease`; `ModificationResultNextStepTests.ReleaseCue_QuarantineWithoutALocation_DoesNotInventAPlace`; `ModificationResultNextStepTests.ReleaseCue_NotQuarantine_HasNoReleaseStep`; `ModificationResultNextStepTests.ReleaseHref_WithoutPermission_DoesNotOfferRelease`; `ModificationResultNextStepTests.QuarantineReleaseTarget_OpensOnlyAUnitOnTheBoard` | URS-BB-352 / FRS-BB-387 / RISK-BB-454 |
| TEST-BB-243 | D | `ModificationResultNextStepTests.AliquotParentCue_ConfirmedParent_NamesStatusAndRemainingVolume`; `ModificationResultNextStepTests.AliquotParentCue_UnrecordedVolume_DoesNotInventOne`; `ModificationResultNextStepTests.AliquotParentCue_UnconfirmedParent_DoesNotInventStatusOrVolume`; `ModificationResultNextStepTests.AliquotParentCue_ReportsTheParentStatusItWasGiven` | URS-BB-353 / FRS-BB-388 / RISK-BB-455 |
| TEST-BB-244 | D | `ModificationResultNextStepTests.RetiredSourceCue_ConfirmedSources_NamesEachStatus`; `ModificationResultNextStepTests.RetiredSourceCue_UnconfirmedSource_DoesNotInventModified`; `ModificationResultNextStepTests.RetiredSourceCue_ReportsTheStatusItWasGiven` | URS-BB-354 / FRS-BB-389 / RISK-BB-456 |
| TEST-BB-245 | I | `UnitModificationEligibilityRuleTests.OfferModification_Available_IsOffered`; `UnitModificationEligibilityRuleTests.OfferModification_Assigned_OnlyWhileCompletingAnOrder`; `UnitModificationEligibilityRuleTests.OfferModification_RetiredOrHeld_IsNotOffered`; `BloodProductModificationServiceTests.GetEligibleModifications_ModifiedUnit_ReturnsNone`; `BloodProductModificationServiceTests.GetEligibleModifications_AssignedUnit_StillListsRules` | URS-BB-355 / FRS-BB-390 / RISK-BB-457 |
| TEST-BB-246 | I | `InventoryServiceTests.ListQuarantine_NamesTheStorageLocation` | URS-BB-356 / FRS-BB-391 / RISK-BB-458 |
| TEST-BB-247 | I | `InventoryServiceTests.ListQuarantine_ShowsRecordedVolume_AndDoesNotInventOne` | URS-BB-357 / FRS-BB-392 / RISK-BB-459 |
| TEST-BB-248 | I | `InventoryServiceTests.ListDiscrepancy_NamesTheStorageLocation` | URS-BB-358 / FRS-BB-393 / RISK-BB-460 |
| TEST-BB-249 | I | `InventoryServiceTests.ListOnHold_NamesTheStorageLocation` | URS-BB-359 / FRS-BB-394 / RISK-BB-461 |
| TEST-BB-250 | D | `StorageLocationLabelTests.ForInventoryList_NamedLocation_UsesTheNameNotTheCode`; `StorageLocationLabelTests.ForInventoryList_BlankName_DoesNotFallBackToTheCode`; `StorageLocationLabelTests.ForInventoryList_NoLocation_DoesNotInventOne` | URS-BB-360 / FRS-BB-395 / RISK-BB-462 |
| TEST-BB-251 | I | `InventoryServiceTests.ListNearExpiry_NamesTheStorageLocation` | URS-BB-361 / FRS-BB-396 / RISK-BB-463 |
| TEST-BB-252 | D | `StorageLocationLabelTests.ForUnitChart_NamedLocation_UsesTheNameNotTheCode`; `StorageLocationLabelTests.ForUnitChart_BlankName_DoesNotFallBackToTheCode`; `StorageLocationLabelTests.ForUnitChart_NoLocation_DoesNotInventOne` | URS-BB-362 / FRS-BB-397 / RISK-BB-464 |
| TEST-BB-253 | I | `StatusHistoryLocationCueTests`; `InventoryServiceTests.UnitActivity_NamesTheStorageLocationsOnAMove` | URS-BB-363 / FRS-BB-398 / RISK-BB-465 |
| TEST-BB-254 | I | `PatientActivityLabelTests`; `InventoryServiceTests.UnitActivity_NamesThePatientOnAnAllocation` | URS-BB-364 / FRS-BB-399 / RISK-BB-466 |
| TEST-BB-255 | I | `InventoryServiceTests.UnitActivity_NamesThePatientOnACrossmatch` | URS-BB-365 / FRS-BB-400 / RISK-BB-467 |
| TEST-BB-256 | I | `InventoryServiceTests.UnitActivity_NamesThePatientOnATransfusion` | URS-BB-366 / FRS-BB-401 / RISK-BB-468 |
| TEST-BB-257 | I | `ReturnActivityCueTests`; `InventoryServiceTests.UnitActivity_NamesThePatientOnAReturn` | URS-BB-367 / FRS-BB-402 / RISK-BB-469 |
| TEST-BB-258 | I | `ModificationActivityCueTests`; `InventoryServiceTests.UnitActivity_NamesThePatientOnAnOrderModification` | URS-BB-368 / FRS-BB-403 / RISK-BB-470 |
| TEST-BB-259 | I | `BenchModificationActivityCueTests`; `InventoryServiceTests.UnitActivity_SaysWhenABenchModificationHasNoPatientOrder` | URS-BB-369 / FRS-BB-404 / RISK-BB-471 |
| TEST-BB-260 | I | `BenchModificationActivityCueTests`; `InventoryServiceTests.UnitActivity_SaysWhenABenchModificationHasNoPatientOrder` | URS-BB-370 / FRS-BB-405 / RISK-BB-472 |
| TEST-BB-261 | I | `ModificationHistoryPatientCueTests`; `BloodProductModificationServiceTests.GetHistory_NamesThePatientWhenAnOrderPointsAtTheModification` | URS-BB-371 / FRS-BB-406 / RISK-BB-473 |
| TEST-BB-262 | I | `InventoryServiceTests.UnitActivity_NamesThePatientOnAModificationStatusRow` | URS-BB-372 / FRS-BB-407 / RISK-BB-474 |
| TEST-BB-263 | I | `IssueDestinationCueTests`; `InventoryServiceTests.UnitActivity_NamesTheStorageLocationOnAnIssue` | URS-BB-373 / FRS-BB-408 / RISK-BB-475 |
| TEST-BB-264 | I | `Phase4IssuingTests.IssuedBoards_NameTheStorageLocationWhenThePlaceIsALocationCode` | URS-BB-374 / FRS-BB-409 / RISK-BB-476 |
| TEST-BB-265 | I | `ComplianceWorkflowTests.Lookback_NamesTheStorageLocationWhenThePlaceIsALocationCode` | URS-BB-375 / FRS-BB-410 / RISK-BB-477 |
| TEST-BB-266 | U | `IssuedToLocationNoticeTests.IssuedToLocationNotice_NamesTheWard`; `RetrospectiveFollowUpNoticeTests.RetrospectiveFollowUpNotice_NamesCustody` | URS-BB-376 / FRS-BB-411 / RISK-BB-478 |
| TEST-BB-267 | I | `StorageLocationCueTests.StorageLocationLabel_KeepsTheLocationIdWhenTheNameIsBlank`; `Phase4IssuingTests.ListReadyToIssue_KeepsTheLocationIdWhenTheNameIsBlank`; `PatientAllocationTests.CompatibleAndReserved_KeepTheLocationIdWhenTheNameIsBlank` | URS-BB-377 / FRS-BB-412 / RISK-BB-479 |
| TEST-BB-268 | D | `StorageLocationLabelTests.ForPicker_KeepsTheCodeAndTheLocationIdWhenTheNameIsBlank` | URS-BB-378 / FRS-BB-413 / RISK-BB-480 |
| TEST-BB-269 | A | `InventoryLocationAdminDtoTests.NameLabel_KeepsTheLocationIdWhenTheNameIsBlank` | URS-BB-379 / FRS-BB-414 / RISK-BB-481 |
| TEST-BB-270 | I | `OrderingLocationAuthorizationTests.Create_BlankName_DoesNotStoreTheCodeAsTheName`; `OrderingLocationAuthorizationTests.Hl7_BlankName_DoesNotStoreTheCodeAsTheName`; `AdminCatalogTests.CreateLocation_CodeOnly_DoesNotStoreTheCodeAsTheName` | URS-BB-380 / FRS-BB-415 / RISK-BB-482 |
| TEST-BB-271 | A | `BloodSupplierLabelTests.ForChoice_KeepsTheCodeAndTheSupplierIdWhenTheNameIsBlank`; `BloodSupplierChoiceTests.DisplayName_KeepsTheCodeAndTheSupplierIdWhenTheNameIsBlank` | URS-BB-381 / FRS-BB-416 / RISK-BB-483 |
| TEST-BB-272 | A | `BloodSupplierLabelTests.Name_KeepsTheSupplierIdWhenTheNameIsBlank`; `BloodSupplierChoiceTests.NameLabel_KeepsTheSupplierIdWhenTheNameIsBlank` | URS-BB-382 / FRS-BB-417 / RISK-BB-484 |
| TEST-BB-273 | I | `DeliverySupplierLabelTests.SupplierNameLabel_KeepsTheSupplierIdWhenTheNameIsBlank`; `DeliveryServiceTests.BlankSupplierName_ShowsTheSupplierIdAndDoesNotWriteItOnTheUnit` | URS-BB-383 / FRS-BB-418 / RISK-BB-485 |
| TEST-BB-274 | I | `BloodUnitSupplierLabelTests.SupplierLabel_KeepsTheSupplierIdWhenTheDeliveryNamesABlankSupplier`; `DeliveryServiceTests.UnitChart_ShowsTheSupplierIdAndDoesNotRewriteTheStoredName` | URS-BB-384 / FRS-BB-419 / RISK-BB-486 |
| TEST-BB-275 | I | `ExpectedInboundSupplierLabelTests.SupplierLabel_KeepsTheSupplierIdWhenTheDeliveryNamesABlankSupplier`; `DeliveryServiceTests.ExpectedInbound_ShowsTheSupplierIdAndDoesNotRewriteTheStoredName` | URS-BB-385 / FRS-BB-420 / RISK-BB-487 |
| TEST-BB-276 | A | `ProductTypeLabelTests.ForChoice_KeepsTheCodeAndTheProductIdWhenTheNameIsBlank`; `ProductTypeLabelTests.Name_KeepsTheProductIdWhenTheNameIsBlank`; `ProductTypeChoiceTests.ChoiceLabel_KeepsTheCodeAndTheProductIdWhenTheNameIsBlank`; `ProductTypeChoiceTests.ChargeRuleChoice_KeepsTheProductCodeAndDoesNotUseTheIsbtCodeAsTheName` | URS-BB-386 / FRS-BB-421 / RISK-BB-488 |
| TEST-BB-277 | A | `ProductTypeLabelTests.Name_KeepsTheProductIdWhenTheNameIsBlank`; `ProductTypeChoiceTests.NameLabel_KeepsTheProductIdWhenTheNameIsBlank` | URS-BB-387 / FRS-BB-422 / RISK-BB-489 |
| TEST-BB-278 | A | `ProductTypeChoiceTests.OrderChoice_KeepsTheCodeAndDoesNotUseItAsTheName` | URS-BB-388 / FRS-BB-423 / RISK-BB-490 |
| TEST-BB-279 | I | `ReturnReissueRuleTests.ExemptDevice_DoesNotFailTheWindow`; `Phase4IssuingTests.Return_CallerTimeOutFlag_DoesNotOverrideAGovernedWindow`; `Phase4IssuingTests.Return_ExemptLocation_AfterThirtyMinutes_CanReturnToAvailable` | URS-BB-389 / FRS-BB-424 / RISK-BB-491 |
| TEST-BB-280 | I | `ModificationLabelVerificationRuleTests`; `BloodProductModificationServiceTests.ReleaseModificationResult_RequiresAMatchingUnitNumberScan` | URS-BB-390 / FRS-BB-425 / RISK-BB-492 |
| TEST-BB-281 | I | `CompetitorGapRuleTests`; `CompetitorGapWorkflowTests.ReagentQc_ReviewerMustDiffer_AndWorklistClearsAfterReview`; `CompetitorGapWorkflowTests.PatientResult_StaysOpenWhenReagentQcPolicyIsOff` | URS-BB-391 / FRS-BB-426 / RISK-BB-493 |
| TEST-BB-282 | I | `CompetitorGapRuleTests`; `CompetitorGapWorkflowTests.OverdueDisposition_ListsOnlyUndocumentedIssuedUnits` | URS-BB-392 / FRS-BB-427 / RISK-BB-494 |
| TEST-BB-283 | I | `BloodProductModificationServiceTests.ApplySingle_RecordsOptionalSupplyLot_OnHistory`; `BloodProductModificationServiceTests.ApplySingle_RequiredSupplyLot_BlocksWhenMissing` | URS-BB-393 / FRS-BB-428 / RISK-BB-495 |
| TEST-BB-284 | I | `BloodProductModificationServiceTests.ApplyBatch_IneligibleUnit_ModifiesNone`; `BloodProductModificationServiceTests.ApplyBatch_AllEligible_ModifiesEach` | URS-BB-394 / FRS-BB-429 / RISK-BB-496 |
| TEST-BB-285 | I | `CompetitorGapRuleTests`; `CompetitorGapWorkflowTests.MinimumStock_ShowsOnHandAgainstTheMinimum` | URS-BB-395 / FRS-BB-430 / RISK-BB-497 |
| TEST-BB-286 | A | `DashboardQueueCatalogTests` | URS-BB-396 / FRS-BB-431 / RISK-BB-498 |
| TEST-BB-287 | A | `TestDefinitionChoiceTests.OrderChoice_KeepsTheCodeAndDoesNotUseItAsTheName` | URS-BB-397 / FRS-BB-432 / RISK-BB-499 |
| TEST-BB-288 | A | `TestDefinitionChoiceTests.CatalogList_KeepsTheCodeAndDoesNotUseItAsTheName` | URS-BB-398 / FRS-BB-433 / RISK-BB-500 |
| TEST-BB-289 | A | `SubtestDefinitionChoiceTests.CatalogList_KeepsTheCodeAndDoesNotUseItAsTheName` | URS-BB-399 / FRS-BB-434 / RISK-BB-501 |
| TEST-BB-290 | A | `TestGrouperChoiceTests.CatalogList_KeepsTheCodeAndDoesNotUseItAsTheName` | URS-BB-400 / FRS-BB-435 / RISK-BB-502 |
| TEST-BB-291 | A | `PhaseDefinitionChoiceTests.CatalogList_KeepsTheCodeAndDoesNotUseItAsTheName` | URS-BB-401 / FRS-BB-436 / RISK-BB-503 |
| TEST-BB-292 | A | `BloodAttributeChoiceTests.CatalogList_KeepsTheCodeAndDoesNotUseItAsTheName` | URS-BB-402 / FRS-BB-437 / RISK-BB-504 |
| TEST-BB-293 | A | `SpecialRequirementChoiceTests.CatalogList_KeepsTheCodeAndDoesNotUseItAsTheName` | URS-BB-403 / FRS-BB-438 / RISK-BB-505 |
| TEST-BB-294 | A | `ReflexRuleChoiceTests.CatalogList_KeepsTheCodeAndDoesNotUseItAsTheName` | URS-BB-404 / FRS-BB-439 / RISK-BB-506 |
| TEST-BB-295 | I | `InventoryServiceTests.ScheduledExpirationSweep_ExpiresDueUnits_WithoutUserPermission`; `InventoryServiceTests.ScheduledExpirationSweep_SkipsTerminalStatuses` | URS-BB-405 / FRS-BB-440 / RISK-BB-507 |
| TEST-BB-296 | D / A / I | `StorageTemperatureRuleTests`; `DashboardQueueCatalogTests.Select_TemperatureExcursions_FollowsReceiveOrDeviationPermission`; `StorageTemperatureServiceTests` | URS-BB-406 / FRS-BB-441 / RISK-BB-508 |
| TEST-BB-297 | D / I | `DiscardReasonRuleTests`; `InventoryServiceTests.Discard_StoresTheCode_AndBlocksUnknownInactiveOrMissingComment`; `DiscardReasonWorkflowTests` | URS-BB-407 / FRS-BB-442 / RISK-BB-509 |
| TEST-BB-298 | D / I | `UtilizationRuleTests`; `UtilizationServiceTests` | URS-BB-408 / FRS-BB-443 / RISK-BB-510 |
| TEST-BB-299 | D / I | `AlertRuleTests`; `AlertWorkflowTests` | URS-BB-409 / FRS-BB-444 / RISK-BB-511 |
| TEST-BB-300 | D / I | `CsvFormatTests`; `CsvExportTests` | URS-BB-410 / FRS-BB-445 / RISK-BB-512 |
| TEST-BB-301 | D / I | `SupplierOrderRuleTests`; `SupplierOrderTests` | URS-BB-411 / FRS-BB-446 / RISK-BB-513 |
| TEST-BB-302 | D / I | `DatabaseBackupRuleTests`; `DatabaseBackupServiceTests` | URS-BB-412 / FRS-BB-447 / RISK-BB-514 |
| TEST-BB-303 | D / I | `TotpTests`; `MfaTests` | URS-BB-413 / FRS-BB-448 / RISK-BB-515 |
| TEST-BB-304 | D / I | `StorageExcursionQuarantineRuleTests`; `StorageTemperatureServiceTests.SustainedExcursion_*`, `ShortExcursion_*`, `QuarantineMinutesZero_*` | URS-BB-414 / FRS-BB-449 / RISK-BB-516 |
| TEST-BB-305 | D / I | `TotpTests.MfaRule_*`, `TotpTests.IsRequired_*`; `MfaTests` | URS-BB-415 / FRS-BB-450 / RISK-BB-517 |
| TEST-BB-306 | D / I | `TransfusionIndicationRuleTests`; `TransfusionIndicationTests` | URS-BB-416 / FRS-BB-451 / RISK-BB-518 |
| TEST-BB-1527 | D / A / I | `WorkspaceRuleTests.DonationNumber_*`, `WorkspaceRuleTests.Preference_*`; `DashboardQueueCatalogTests`; `WorkspaceTests.Search_*`, `WorkspaceTests.Recent_ListsNewestFirst_OncePerRecord_PerUser`, `WorkspaceTests.Preferences_SaveChangeAndClear_WithoutAuditEvents`; `DevelopmentSqliteBootstrapTests.InitializeAsync_AddsMissingTablesAndNullableColumns_KeepingData` | URS-BB-1255 / FRS-BB-1374 / RISK-BB-591 |
| TEST-BB-1528 | D / A / I | `PatientRecordRuleTests.Transplant_*`, `PatientRecordRuleTests.Duplicate_*`, `PatientRecordRuleTests.Import_*`, `PatientRecordRuleTests.Csv_reads_quotes_commas_and_line_breaks`; `PatientRecordTests.*`; `PatientMergeServiceTests.Merge_KeepsAntibodiesThatDifferOnlyByCase_AndMovesTheTransplant_AndUnmergeReturnsThem`, `PatientMergeServiceTests.Preview_ShowsDifferencesCountsAndBlocks_WithoutChangingAnything`; `Phase4IssuingTests.TransplantPhaseMismatch_NeedsAnAuthorizedOverride_ToAllocateAndToIssue` | URS-BB-1256 / FRS-BB-1375 / RISK-BB-592 |
| TEST-BB-1529 | Domain/Integration | `BenchWorkflowTests.Batch_RefusesATestThatNeedsItsOwnScreen_AndAnExistingResult`; `BenchRuleTests.Batch_TakesOnlySimpleTests`; `BenchWorkflowTests.Verify_OnItsOwn_AlsoCompletesTheOrderLine` | URS-BB-1257 / FRS-BB-1376 / RISK-BB-593 |
| TEST-BB-1530 | Domain/Integration | `BenchWorkflowTests.Titers_KeepAntibodiesThatDifferOnlyByCaseApart_AndSkipVoidedOnes`; `BenchRuleTests.Titer_ReportsTheChangeInDilutions` | URS-BB-1258 / FRS-BB-1377 / RISK-BB-594 |
| TEST-BB-1531 | Integration | `BenchWorkflowTests.SendOut_FollowsTheSpecimenUntilTheReportIsBack` | URS-BB-1259 / FRS-BB-1378 / RISK-BB-595 |
| TEST-BB-1532 | Domain/Integration | `SpecimenDiscardRuleTests`; `BenchRuleTests.Retention_CountsFromTheLaterOfExpiryAndLastIssue` | URS-BB-1260 / FRS-BB-1379 / RISK-BB-596 |
| TEST-BB-1533 | Domain/Integration | `BenchWorkflowTests.Worklist_FlagsAStatThatIsLateAndLeavesARoutineAlone`; `BenchWorkflowTests.Turnaround_UsesTheFirstVerifiedVersion`; `BenchRuleTests.Turnaround_UsesTheTargetForThePriority` | URS-BB-1261 / FRS-BB-1380 / RISK-BB-597 |
| TEST-BB-1534 | Domain/Integration | `BenchWorkflowTests.Critical_StaysOnTheListUntilTheCallIsConfirmed`; `BenchWorkflowTests.Critical_FindsAnAboDiscrepancyBeforeAndAfterVerification_AndAnIncompatibleCrossmatch`; `BenchRuleTests.Critical_ACallNeedsAPersonAndAReadBack` | URS-BB-1262 / FRS-BB-1381 / RISK-BB-598 |
| TEST-BB-1535 | Integration | `BenchWorkflowTests.Assignment_ATechClaimsForThemselfButCannotTakeOrAssign`; `BenchWorksheetRendererTests.ToPdf_FitsShortAndLongWorksheets` | URS-BB-1263 / FRS-BB-1382 / RISK-BB-599 |
| TEST-BB-1536 | Integration | `BenchWorkflowTests.OrderSet_ListsWhatCanNoLongerBeOrdered` | URS-BB-1264 / FRS-BB-1383 / RISK-BB-600 |
| TEST-BB-1537 | Domain/Integration | `BenchWorkflowTests.Surgery_BecomesReadyWhenSpecimenScreenAndUnitsAreInPlace`; `BenchWorkflowTests.Merge_MovesBenchRecordsAndUnmergeCanPutThemBack`; `BenchRuleTests.Surgery_IsReadyOnlyWithSpecimenScreenAndUnits` | URS-BB-1265 / FRS-BB-1384 / RISK-BB-601 |
| TEST-BB-1538 | Integration | `Phase4IssuingTests.MtpPack_InvalidContents_AreRefused_AndNoneAreShipped`; `Phase4IssuingTests.MtpPack_ChosenAtActivation_ShowsRoundProgress_AndIgnoresReturnedUnits` | URS-BB-1266 / FRS-BB-1385 / RISK-BB-602 |
| TEST-BB-1539 | Integration | `Phase4IssuingTests.Issue_WithoutCrossmatch_OnRequiredProduct_IsHardStopped`; `Phase4IssuingTests.Issue_MismatchedPatientIdentifiers_IsHardStopped` | URS-BB-1267 / FRS-BB-1386 / RISK-BB-603 |
| TEST-BB-1540 | Integration | `OperationsWorkflowTests.Pickup_PutsRushFirstMarksLateAndNeedsACollector` | URS-BB-1268 / FRS-BB-1387 / RISK-BB-604 |
| TEST-BB-1541 | Domain/Integration | `InventoryServiceTests.ShipOutByScan_ContainerNotSetUpOrWithoutRange_IsRefused_AndTheUnitStays`; `InventoryServiceTests.ShipOutByScan_OutsideTheContainerRange_IsRefused` | URS-BB-1269 / FRS-BB-1388 / RISK-BB-605 |
| TEST-BB-1542 | Domain/Integration | `OperationsWorkflowTests.Vitals_ShowChangeFromTheBeforeReadingAndKeepARemovedOne`; `OperationsRuleTests.Vitals_RefuseOnlyTypingMistakes` | URS-BB-1270 / FRS-BB-1389 / RISK-BB-606 |
| TEST-BB-1543 | Domain/Integration | `OperationsWorkflowTests.Find_LeavesOutPositiveAndUntypedUnitsUnlessAsked`; `OperationsWorkflowTests.Find_ForAPatientLeavesOutIncompatibleUnitsAndPutsTheirOwnTypeFirst`; `OperationsRuleTests.Suggestions_PutCautionsLastThenOwnTypeThenEarliestExpiry` | URS-BB-1271 / FRS-BB-1390 / RISK-BB-607 |
| TEST-BB-1544 | Domain/Integration | `OperationsWorkflowTests.Count_ReportsDifferencesAndKeepsThemAfterTheUnitMoves`; `OperationsRuleTests.Count_ComparesTheScanWithTheRecord`; `OperationsRuleTests.Count_FlagsAScanWithNoUnit` | URS-BB-1272 / FRS-BB-1391 / RISK-BB-608 |
| TEST-BB-1545 | Domain/Integration | `OperationsRuleTests.DonationList_ReadsTheFirstColumnAndReportsTheRest`; `ComplianceWorkflowTests.RecallByDin_RecallsNonTransfusedAndListsRecipients` | URS-BB-1273 / FRS-BB-1392 / RISK-BB-609 |
| TEST-BB-1546 | Domain/Integration | `OperationsWorkflowTests.Forecast_IgnoresReturnedUnitsAndUsesTheFacilitySettings`; `OperationsRuleTests.ParForecast_RoundsUp` | URS-BB-1274 / FRS-BB-1393 / RISK-BB-610 |
| TEST-BB-1547 | Domain/Integration | `OperationsWorkflowTests.Derivative_TracesALotToItsPatientAndKeepsEveryStockChange`; `OperationsRuleTests.Derivative_BlocksExpiredHeldAndShortLots` | URS-BB-1275 / FRS-BB-1394 / RISK-BB-611 |
| TEST-BB-1548 | Domain/Integration | `QualityWorkflowTests.Deviation_ClosesAfterItsTasks_AndComesBackWhenTheActionDidNotWork`; `QualityRuleTests.Deviation_CannotCloseWithOpenTasks_AndLateOnesShow` | URS-BB-1276 / FRS-BB-1395 / RISK-BB-612 |
| TEST-BB-1549 | Domain/Integration | `EquipmentServiceTests.Edit_EquipmentAndCheck_WithAReason`; `QualityRuleTests.Due_CountsTheDueDayAsStillOnTime` | URS-BB-1277 / FRS-BB-1396 / RISK-BB-613 |
| TEST-BB-1550 | Domain/Integration | `QualityWorkflowTests.Competency_SomeoneElseAssesses_AndExpiryShows`; `QualityRuleTests.Competency_NewestAssessmentDecides` | URS-BB-1278 / FRS-BB-1397 / RISK-BB-614 |
| TEST-BB-1551 | Domain/Integration | `QualityWorkflowTests.ReagentTrend_AndLotComparison`; `QualityRuleTests.QcGrade_ReadsUsualReactionsOnly` | URS-BB-1279 / FRS-BB-1398 / RISK-BB-615 |
| TEST-BB-1552 | Domain/Integration | `QualityWorkflowTests.Indicators_AndHemovigilance_CountTheSameTransfusions`; `QualityRuleTests.Indicator_TargetsReadInTheRightDirection` | URS-BB-1280 / FRS-BB-1399 / RISK-BB-616 |
| TEST-BB-1553 | Integration | `QualityWorkflowTests.Indicators_AndHemovigilance_CountTheSameTransfusions` | URS-BB-1281 / FRS-BB-1400 / RISK-BB-617 |
| TEST-BB-1554 | Domain/Integration | `QualityWorkflowTests.Schedule_StoresFiles_KeepsOnlyTheNewest_AndMovesOn`; `QualityWorkflowTests.Schedule_OfADeletedReport_SaysSo`; `QualityRuleTests.Schedule_NextRun` | URS-BB-1282 / FRS-BB-1401 / RISK-BB-618 |
| TEST-BB-1555 | Domain/Integration | `QualityWorkflowTests.Interface_OneFailureStopsTheCycle_ThenWaitsLongerEachTime`; `QualityWorkflowTests.Interface_TurnedOff_HoldsMessages`; `QualityRuleTests.InterfaceRetry_DoublesUpToAnHour` | URS-BB-1283 / FRS-BB-1402 / RISK-BB-619 |
| TEST-BB-1556 | Integration | `QualityWorkflowTests.DowntimePacket_ListsPatientsWithWork_AndEveryAntibody` | URS-BB-1284 / FRS-BB-1403 / RISK-BB-620 |
| TEST-BB-1557 | Domain/Integration | `QualityWorkflowTests.AuditCheck_FindsAChangedRow_AndMissingNewestRows`; `QualityWorkflowTests.Audit_NeverHoldsPasswordHashes`; `QualityRuleTests.AuditLoss_NoticesRowsMissingFromTheEnd` | URS-BB-1285 / FRS-BB-1404 / RISK-BB-621 |
| TEST-BB-1558 | Domain/Integration/Browser | `AuthSessionServiceTests.TemporaryPassword_GivesNoSessionUntilAGoodNewOneIsChosen`; `AuthSessionServiceTests.ChangePassword_NeedsTheCurrentOne_EndsOtherSessions_AndLocksAfterGuessing`; `AuthSessionServiceTests.Sessions_OnlyTheOwnerOrAnAdministratorCanEndOne`; `PasswordRuleTests.Password_IsRefusedWhenShortOrEasyToGuess`; `BrowserTests.TemporaryPassword_IsReplacedAtSignIn` | URS-BB-1286 / FRS-BB-1405 / RISK-BB-622 |
| TEST-BB-1559 | API/Domain | `ApiTests.Hl7Log_PagesFilters_AndMarksAnAppliedControlIdFromAnotherPage`; `ApiTests.UnitPages_CoverTheSameUnitsAsTheFullSearch`; `ApiTests.PrintJobsAndInstrumentMessages_AnswerInPages`; `AuditHashChainRuleTests.Verify_IntactChain_Passes` | URS-BB-1287 / FRS-BB-1406 / RISK-BB-623 |
| TEST-BB-1560 | API/Browser | `ApiTests.Health_AnswersWithoutSignIn_AndSaysNothingElse`; `ApiTests.Requests_WithoutASession_AreRefused`; `ApiTests.BackgroundRefresh_DoesNotKeepASessionAwake`; `BrowserTests.SignIn_CarriesTheSessionToEveryRequest`; `BrowserTests.EveryMenuPage_OpensWithoutAnError` | URS-BB-1288 / FRS-BB-1407 / RISK-BB-624 |
| TEST-BB-1561 | Domain | `FacilityTimeTests.ToLocal_And_ToUtc_AreOpposites_InWinterAndSummer`, `FacilityTimeTests.ToUtc_RepeatedHourUsesTheEarlierMoment_AndSkippedHourMovesForward`, `FacilityTimeTests.Day_FollowsTheFacilityCalendar_NotTheUtcOne`, `FacilityTimeTests.UnknownZone_IsRefused_AndChangesNothing` | URS-BB-1289 / FRS-BB-1408 / RISK-BB-625 |
| TEST-BB-1562 | E2E | `BrowserTests.List_SortsBothWaysAndBack_AndSavesWhatItShows`, `ApiTests.Files_AreSentAsTheyAre_AndTableExportsNeedPermission` | URS-BB-1290 / FRS-BB-1409 / RISK-BB-626 |
| TEST-BB-1563 | Integration | `TeamworkWorkflowTests.Notes_StayUntilTheyEnd_AndNeedARecordAndPermission`, `TeamworkWorkflowTests.Merge_MovesThePatientsNotesAndFiles_ButNotAUnitsWithTheSameNumber`, `TeamworkRulesTests.Note_ShowsThroughItsLastDay_AndNotAfterItIsEnded` | URS-BB-1291 / FRS-BB-1410 / RISK-BB-627 |
| TEST-BB-1564 | Integration | `TeamworkWorkflowTests.Announcement_ListsWhoHasNotReadIt_AndMarksEachPersonOnce` | URS-BB-1292 / FRS-BB-1411 / RISK-BB-628 |
| TEST-BB-1565 | Integration | `TeamworkWorkflowTests.StaffTask_IsLateAfterItsDay_AndCancellingNeedsAReason`, `TeamworkRulesTests.TaskLink_OpensOnlyThisSite` | URS-BB-1293 / FRS-BB-1412 / RISK-BB-629 |
| TEST-BB-1566 | Integration | `TeamworkWorkflowTests.Files_KeepTheirBytes_RecordEachOpening_AndRemovalNeedsAReason`, `TeamworkWorkflowTests.File_WhoseBytesChangedInTheDatabase_IsNotOpened`, `TeamworkWorkflowTests.DeviationNotesAndFiles_AreReadOnlyByThoseWhoManageDeviations`, `TeamworkRulesTests.File_MustBeAnAllowedType_AndItsContentsMustMatch` | URS-BB-1294 / FRS-BB-1413 / RISK-BB-630 |
| TEST-BB-1567 | API | `ApiTests.Wall_NeedsItsKey_AndNamesNoPatient`, `TeamworkWorkflowTests.AccessKey_IsStoredOnlyAsAHash_AndStopsWhenRevoked`, `TeamworkRulesTests.AccessKey_StopsAfterItsLastDay_OrWhenRevoked` | URS-BB-1295 / FRS-BB-1414 / RISK-BB-631 |
| TEST-BB-1568 | Integration | `PatientCareTests.Consent_RefusalReplacesNothingUntilTheOtherRecordEnds`, `PatientCareTests.Consent_MissingNoticeFollowsTheFacilitySetting`, `PatientCareRulesTests.Consent_RefusalAlwaysShows_AndMissingShowsOnlyWhenTheFacilityWantsIt`, `PatientCareRulesTests.Consent_CoversOnlyItsProductsAndDays` | URS-BB-1296 / FRS-BB-1415 / RISK-BB-632 |
| TEST-BB-1569 | Integration | `MotherInfantTests.Infant_IsLinkedToTheMother_AndTheLinkFollowsAMerge`, `PatientCareTests.CordBlood_NeedsEveryResultToComplete_AndDoesNotSetTheBloodType` | URS-BB-1297 / FRS-BB-1416 / RISK-BB-633 |
| TEST-BB-1570 | Integration | `PatientCareTests.Genotype_NeedsASecondPerson_AndNeverOverwritesAnOppositeResult` | URS-BB-1298 / FRS-BB-1417 / RISK-BB-634 |
| TEST-BB-1571 | Integration | `PatientCareRulesTests.Cci_IsTheRiseTimesSurfaceOverPlateletsGiven`, `PatientCareRulesTests.Platelets_AreMarkedPoorOnlyByAFacilityCutoff`, `PatientCareTests.Platelets_OfferCountsOnEitherSide_AndMarkOnlyWithACutoff` | URS-BB-1299 / FRS-BB-1418 / RISK-BB-635 |
| TEST-BB-1572 | Integration | `Phase5Hl7Tests.InboundOru_KeepsLaboratoryValuesWithNoOrderHere_AndSkipsPreliminaryOnes`, `PatientCareTests.LabValues_SentAgainReplaceTheFirst_AndTypedOnesNeedAKnownCode`, `PatientCareRulesTests.LabCodes_ReadNamesAndIgnoreBlanks` | URS-BB-1300 / FRS-BB-1419 / RISK-BB-636 |
| TEST-BB-1573 | Integration | `PatientCareTests.CarePlan_MovesOneIntervalAfterAVisit_AndLeavesTheListWhenEnded` | URS-BB-1301 / FRS-BB-1420 / RISK-BB-637 |
| TEST-BB-1574 | Integration | `PatientCareTests.Adsorption_NeedsAResultToComplete_AndRefusesAnotherPatientsSpecimen` | URS-BB-1302 / FRS-BB-1421 / RISK-BB-638 |
| TEST-BB-1575 | Integration | `PatientCareTests.Rejection_WaitsForANewSpecimen_AndIsCountedByPlaceAndReason`, `PatientCareRulesTests.RejectionReasons_AreCountedUnderTheOfferedOnes` | URS-BB-1303 / FRS-BB-1422 / RISK-BB-639 |
| TEST-BB-1576 | Integration | `PatientCareTests.Expiring_ListsOnlySpecimensWithUnitsHeldOrOpenOrders` | URS-BB-1304 / FRS-BB-1423 / RISK-BB-640 |
| TEST-BB-1577 | Integration | `Phase4IssuingTests.Downtime_FilesAnIssueAndTransfusionAtThePaperTime_EvenAfterTheUnitExpired`, `Phase4IssuingTests.Downtime_KeepsARefusedForm_AndAnUnsafeIssueIsNeverFiled`, `Phase4IssuingTests.Downtime_ClosesOnlyWhenFormsAreFiledCheckedByAnother_AndCounted`, `Phase4IssuingTests.Downtime_ReturnUsesTheTimeOutOnPaper`, `DeskRulesTests.DowntimeForm_NeedsWhatEachKindOfWorkNeeds` | URS-BB-1305 / FRS-BB-1424 / RISK-BB-641 |
| TEST-BB-1578 | Integration | `Phase4IssuingTests.Preparation_LeavesTheBoardOnlyWhenTheChangeIsRecorded`, `DeskRulesTests.Preparation_IsLateWhenItCannotBeReadyInTime` | URS-BB-1306 / FRS-BB-1425 / RISK-BB-642 |
| TEST-BB-1579 | Integration | `Phase4IssuingTests.WardStatus_ShowsAUnitReadyOnlyWhenNothingHoldsItBack` | URS-BB-1307 / FRS-BB-1426 / RISK-BB-643 |
| TEST-BB-1580 | Integration | `Phase4IssuingTests.Holds_AreListedAndExtended_AndReleasedAloneOnlyWhenTurnedOn`, `DeskRulesTests.Hold_EndsAtItsOwnTime_OrAfterTheUsualHours`, `DeskRulesTests.Hold_StateFollowsTheNoticeHours` | URS-BB-1308 / FRS-BB-1427 / RISK-BB-644 |
| TEST-BB-1581 | Integration | `Phase4IssuingTests.OverrideReview_NeedsSomeoneElse_AndFollowUpOpensADeviation`, `Phase4IssuingTests.OverrideReview_NeedsSomeoneElse_AndFollowUpOpensADeviation` | URS-BB-1309 / FRS-BB-1428 / RISK-BB-645 |
| TEST-BB-1582 | Integration | `Phase6PrintingTests.PrintMany_PrintsEachNumberOnce_AndNamesTheOnesItCannot` | URS-BB-1310 / FRS-BB-1429 / RISK-BB-646 |
| TEST-BB-1583 | Integration | `SupplyTests.PutAway_SetsTheShelf_MovesFromAnotherLocation_AndRefusesUnitsThatShouldNotBeThere`, `SupplyRulesTests.Shelf_IsClearedWhenAUnitMovesOrLeaves` | URS-BB-1311 / FRS-BB-1430 / RISK-BB-647 |
| TEST-BB-1584 | Integration | `SupplyTests.Offer_KeepsTheUnitInStockUntilItLeaves`, `SupplyTests.Offer_DoesNotShipAUnitHeldSinceForAPatient_AndASupplierReturnUsesTheSupplierStatus` | URS-BB-1312 / FRS-BB-1431 / RISK-BB-648 |
| TEST-BB-1585 | Integration | `SupplyTests.Discrepancy_ShowsUnexplainedCounts_TracksTheClaim_AndScoresTheSupplier` | URS-BB-1313 / FRS-BB-1432 / RISK-BB-649 |
| TEST-BB-1586 | Integration | `SupplyTests.StandingOrder_DraftsOnceOnItsDay_AndSendsNothing`, `SupplyRulesTests.StandingOrder_IsDueOnceOnEachChosenDay` | URS-BB-1314 / FRS-BB-1433 / RISK-BB-650 |
| TEST-BB-1587 | Integration | `SupplyTests.Cost_ValuesStockAndWaste_AndSaysWhatHasNoCost`, `SupplyRulesTests.Cost_TakesTheSupplierFirst_ThenTheLatestInForce` | URS-BB-1315 / FRS-BB-1434 / RISK-BB-651 |
| TEST-BB-1588 | Integration | `SupplyTests.Supply_CountsByLot_AndMarksWhatToOrder`, `SupplyRulesTests.Supply_HeldOrExpiredLotsDoNotCount_AndCannotBeUsed` | URS-BB-1316 / FRS-BB-1435 / RISK-BB-652 |
| TEST-BB-1589 | Integration | `SupplyTests.TemperatureFile_IsPreviewed_FiledOnce_AndOpensOneDeviationForEachExcursion`, `SupplyRulesTests.MonitorTime_FollowsTheChosenDayOrderAndOffset`, `SupplyRulesTests.MonitorValue_ReadsTheNumberAndTurnsFahrenheitIntoCelsius` | URS-BB-1317 / FRS-BB-1436 / RISK-BB-653 |
| TEST-BB-1590 | Integration | `SupplyTests.Run_ChangesEveryUnitInTheLoad_OrNoneWhenOneIsNotEligible`, `SupplyTests.Run_ThatFailedIsKept_AndChangesNoUnit_AndADeviceOutOfServiceIsRefused`, `SupplyRulesTests.Run_NeedsALoadAnOperatorAndSensibleTimes` | URS-BB-1318 / FRS-BB-1437 / RISK-BB-654 |
| TEST-BB-1591 | Integration | `QualitySystemTests.Procedure_IsInForceOnlyAfterSomeoneElseApprovesIt`, `QualitySystemTests.Procedure_IsSignedOncePerVersion_AndANewVersionMustBeSignedAgain`, `QualitySystemTests.Procedure_ReviewOverdueAlerts_UntilItIsReviewedOrWithdrawn`, `QualitySystemRulesTests.Procedure_HasOneVersionInForce`, `QualitySystemRulesTests.Procedure_WithdrawingTheVersionInForce_DoesNotBringAnOldOneBack` | URS-BB-1319 / FRS-BB-1438 / RISK-BB-655 |
| TEST-BB-1592 | Integration | `QualitySystemTests.Survey_KeepsWhatWasReported_AndAResultNotAcceptedOpensADeviation`, `QualitySystemRulesTests.Proficiency_IsSubmittedOnlyWithEveryResult` | URS-BB-1320 / FRS-BB-1439 / RISK-BB-656 |
| TEST-BB-1593 | Integration | `QualitySystemTests.Inspection_KeepsItsQuestions_AndEachFindingOpensADeviation`, `QualitySystemRulesTests.Inspection_FinishesWhenAnswered_AndFindingsAreDescribed` | URS-BB-1321 / FRS-BB-1440 / RISK-BB-657 |
| TEST-BB-1594 | Integration | `QualitySystemTests.QualityTarget_AlertsForTheLastFullMonthOnly` | URS-BB-1322 / FRS-BB-1441 / RISK-BB-658 |
| TEST-BB-1595 | Integration | `QualitySystemTests.TransfusionUse_CountsByProviderAndLocation_AndShowsOnlyRecentValuesBefore` | URS-BB-1323 / FRS-BB-1442 / RISK-BB-659 |
| TEST-BB-1596 | Integration | `QualitySystemTests.Workload_CountsEachHourOnTheFacilityClock_AndEachShift`, `QualitySystemRulesTests.Shift_TakesTheHoursBeforeTheFirstStartFromTheNightBefore` | URS-BB-1324 / FRS-BB-1443 / RISK-BB-660 |
| TEST-BB-1597 | Integration | `GovernanceApiTests.WithApprovalOn_AChangeWaits_UntilSomeoneElseApproves`, `GovernanceApiTests.WithApprovalOn_DraftsAreFree_AndMakingOneActiveWaits`, `HeldChangeRuleTests.OnlyARecordInUse_NeedsApproval`, `HeldChangeRuleTests.Compare_LeavesOutBookkeeping_AndIgnoresTheOrderOfLists`, `HeldChangeRuleTests.TheRequester_CannotApprove`, `HeldChangeRuleTests.Label_ReadsAsWords` | URS-BB-1325 / FRS-BB-1444 / RISK-BB-661 |
| TEST-BB-1598 | Integration | `GovernanceApiTests.SettingsFile_ComparesEqualToItself_AndBringsInOnlyWhatIsChosen`, `GovernanceApiTests.SettingsFile_FillsANewSystem_WithItsLinks` | URS-BB-1326 / FRS-BB-1445 / RISK-BB-662 |
| TEST-BB-1599 | Integration | `SecurityUpkeepApiTests.SetupChecklist_ChecksWhatItCanSee_AndRecordsTheRest`, `GovernanceRulesTests.SetupSteps_HaveTheirOwnKeys_AndSayWhyInWords` | URS-BB-1327 / FRS-BB-1446 / RISK-BB-663 |
| TEST-BB-1600 | Integration | `AuthSessionServiceTests.Login_WithTheDemoPassword_IsRefusedOnALiveSystem`, `SecurityUpkeepApiTests.Environment_IsReadableBeforeSignIn_AndSaysOnlyHowScreensBehave` | URS-BB-1328 / FRS-BB-1447 / RISK-BB-664 |
| TEST-BB-1601 | Integration | `SecurityUpkeepApiTests.ChartAccess_NotesEachOpening_OncePerStretch_AndNotScreenRefreshes`, `GovernanceRulesTests.ChartUse_IsOneStretch_UntilFifteenMinutesPass` | URS-BB-1329 / FRS-BB-1448 / RISK-BB-665 |
| TEST-BB-1602 | Integration | `SecurityUpkeepApiTests.AccessReview_NeedsEveryDecision_AndTurnsOffWhatWasMarked`, `GovernanceRulesTests.Account_IsUnused_CountingFromCreationWhenNeverSignedIn`, `GovernanceRulesTests.AccessReview_IsNotDue_WhenTurnedOff` | URS-BB-1330 / FRS-BB-1449 / RISK-BB-666 |
| TEST-BB-1603 | Integration | `SecurityUpkeepApiTests.LockedScreen_RefusesEverything_UntilTheSamePersonUnlocks` | URS-BB-1331 / FRS-BB-1450 / RISK-BB-667 |
| TEST-BB-1604 | Integration | `SecurityUpkeepApiTests.AccessKey_OpensOnlyItsOwnDoor_AndIsReplacedWithAnOverlap`, `GovernanceRulesTests.AccessKey_WarnsBeforeItEnds_AndAfterOnlyIfItWasInUse` | URS-BB-1332 / FRS-BB-1451 / RISK-BB-668 |
| TEST-BB-1605 | Integration | `SecurityUpkeepApiTests.RestoreTest_ReadsTheBackupBack_AndFailsLoudlyWhenItIsDamaged` | URS-BB-1333 / FRS-BB-1452 / RISK-BB-669 |
| TEST-BB-1606 | Integration | `SecurityUpkeepApiTests.Hl7TestBench_SaysWhatWouldHappen_AndLeavesNothingBehind` | URS-BB-1334 / FRS-BB-1453 / RISK-BB-670 |
| TEST-BB-1607 | Browser | `AccessibilityTests.EveryPage_HasNoProblemThatAxeFinds` | URS-BB-1335 / FRS-BB-1454 / RISK-BB-671 |
| TEST-BB-1608 | Integration | `DatabaseUpdateRuleTests.Update_MayAddRowsAndTables_ButNeverLoseAny`, `DatabaseUpdateRuleTests.Database_UsedWithNewerSoftware_IsRecognized`, `NewSystemTests.NewLiveSystem_HasSettingsToReview_AndNothingFromTheDemonstration`, `NewSystemTests.Update_AddsWhatTheProgramNeeds_AndNoTestsOrRules`, `SecurityUpkeepApiTests.Startup_NeedsADatabaseOfTheSameVersion` | URS-BB-1336 / FRS-BB-1455 / RISK-BB-672 |
| TEST-BB-307 | D / I | `UniversalLookupTests` | URS-BB-417 / FRS-BB-452 / RISK-BB-519 |
| TEST-BB-308 | D / I | `PatientTimelineTests` | URS-BB-418 / FRS-BB-453 / RISK-BB-520 |
| TEST-BB-309 | D / I | `SpecimenTimelineTests` | URS-BB-419 / FRS-BB-454 / RISK-BB-521 |
| TEST-BB-310 | D / I | `DashboardHomeTests` | URS-BB-420 / FRS-BB-455 / RISK-BB-522 |
| TEST-BB-311 | D / I | `PatientIdentifierEntryRuleTests`; `RazorFormBindingTests.Patient_identifier_fields_are_not_filled_from_the_record_directly` | URS-BB-421 / FRS-BB-456 / RISK-BB-523 |
| TEST-BB-312 | D / I | `ComboBoxDisplayTests` | URS-BB-422 / FRS-BB-457 / RISK-BB-524 |
| TEST-BB-313 | D / I | `EnterFlowTests` | URS-BB-423 / FRS-BB-458 / RISK-BB-525 |
| TEST-BB-314 | D / I | `ReturnInspectionRuleTests`; `Phase4IssuingTests.Return_WithUnansweredInspection_*`, `Return_WithFacilityDefault_*`, `Return_ExplicitQuarantine_*`, `Return_ExplicitAvailable_*`; `AttestationDefaultTests` | URS-BB-424 / FRS-BB-459 / RISK-BB-526 |
| TEST-BB-315 | D / I | `AppearanceAttestationRuleTests`; `Phase4IssuingTests.Issue_WithoutAppearance_*`, `Issue_WithFacilityDefault_*`, `WardReceipt_WithoutAppearance_*`; `InventoryServiceTests.ReceiveUnit_WithoutAppearance_*`; `AttestationDefaultTests.Appearance_*` | URS-BB-425 / FRS-BB-460 / RISK-BB-527 |
| TEST-BB-316 | D / I | `CrossmatchSettingsTests.UpdateOrder_OverrideReasonWithoutAuthorizer_SaysWhoIsMissing`; `Phase3ServicesTests.Update_ExpiryChange_ReasonWithoutAuthorizer_SaysWhoIsMissing` | URS-BB-424 / FRS-BB-459 / RISK-BB-526 |
| TEST-BB-317 | D / I | `EluateVerificationRuleTests`; `EluateFindingTests` | URS-BB-426 / FRS-BB-461 / RISK-BB-528 |
| TEST-BB-318 | D / I | `IsbtReadinessRuleTests`; `IsbtReadinessTests` | URS-BB-427 / FRS-BB-462 / RISK-BB-529 |
| TEST-BB-319 | D / I | `PbmDraftCriteriaTests`; `TransfusionIndicationTests.LoadDrafts_*`, `Draft_CannotBeActivated_UntilRenamed` | URS-BB-428 / FRS-BB-463 / RISK-BB-530 |
| TEST-BB-320 | I | `FhirReadServiceTests` | URS-BB-429 / FRS-BB-464 / RISK-BB-531 |
| TEST-BB-321 | D / I | `IssueGateTests.Emergency_*`, `NonEmergency_AboConflict_UsesTheOrdinaryHardStop`; `Phase4IssuingTests.EmergencyRelease_RedCellsConflictingWithEstablishedType_AreRefused_EvenWithOverride`, `EmergencyRelease_GroupORedCells_ForEstablishedGroupA_StillIssueWithOverride`; `IssueGateSafetyRegressionTests.Emergency_GroupARedCells_ForEstablishedGroupO_IsHardStopped` | URS-BB-430 / FRS-BB-465 / RISK-BB-532 |
| TEST-BB-322 | D | `RequestReadErrorTests` | URS-BB-431 / FRS-BB-466 / RISK-BB-533 |
| TEST-BB-323 | D / I | `RetypeStockStatusTests`; `IssueGateTests.VerifiedRetypeMismatch_IsHardStopped_OnAnyIssueType`, `NoRetypeMismatch_Passes`; `Phase4IssuingTests.Return_OfUnretypedEmergencyUnit_GoesBackToReceived_ForRetype`, `Return_OfRetypedUnit_StillGoesToAvailable`, `EmergencyRelease_OfUnitWithVerifiedRetypeMismatch_IsHardStopped`; `InventoryServiceTests.QuarantineRelease_RespectsPendingRetype`, `HoldRelease_RespectsPendingRetype` | URS-BB-432 / FRS-BB-467 / RISK-BB-534 |
| TEST-BB-324 | D / I | `MtpActivationRuleTests`; `Phase4IssuingTests.MassiveTransfusionIssue_*`, `MtpActivation_*`, `EmergencyRelease_DoesNotNeedOrLinkAnActivation` | URS-BB-433 / FRS-BB-468 / RISK-BB-535 |
| TEST-BB-325 | D / I | `MtpPackRuleTests`; `Phase4IssuingTests.MtpPack_ChosenAtActivation_ShowsRoundProgress_AndIgnoresReturnedUnits`, `MtpActivation_WithInactiveOrUnknownPack_IsRefused`, `MtpPack_InvalidContents_AreRefused_AndNoneAreShipped` | URS-BB-434 / FRS-BB-469 / RISK-BB-536 |
| TEST-BB-326 | D / I | `TransportContainerRuleTests`; `MtpPackReportTextTests`; `MtpPackCrossmatchTextTests`; `Phase4IssuingTests.MtpPack_IsRecorded_Audited_AndReported`, `MtpPack_OutOfRangeTemperature_IsRefused_AndTheUnitsAreQuarantined`, `MtpPack_Refusals_WriteNothing`; `SeederTests.Seed_PopulatesReferenceAndDemoData_AndIsIdempotent` | URS-BB-435 / FRS-BB-470 / RISK-BB-537 |
| TEST-BB-327 | D / I | `ReactionInvestigationLockRuleTests`; `ReactionInvestigationServiceTests.ClosedInvestigation_RefusesChanges_ButAcceptsAnUnchangedResave`, `Reopen_NeedsReason_KeepsTheCloseInTheAudit_AndNeedsANewSignatureToClose`, `ClosedFatality_StillTakesItsFollowUpReporting` | URS-BB-436 / FRS-BB-471 / RISK-BB-538 |
| TEST-BB-328 | I | `FacilityTimeZoneTests`; `Phase4IssuingTests.MtpPackReport_PrintsLocalTime_AndNamesTheZone` | URS-BB-435 / FRS-BB-472 / RISK-BB-537 |
| TEST-BB-329 | D / I | `TransfusionDocumentationRuleTests`; `Phase4IssuingTests.DocumentTransfusion_InconsistentTimesOrVolume_AreRefused` | URS-BB-437 / FRS-BB-473 / RISK-BB-539 |
| TEST-BB-330 | D / I | `ShiftHandoffRuleTests`; `ShiftHandoffServiceTests`; `DashboardQueueCatalogTests.Select_AuditReadOnly_OmitsHandoff` | URS-BB-438 / FRS-BB-474 / RISK-BB-540 |
| TEST-BB-331 | D / I | `IssueTimeRuleTests`; `Phase4IssuingTests.Issue_LateEntry_NeedsReason_AndKeepsBothTimes`, `Issue_WithoutStatedTime_IsNotALateEntry` | URS-BB-439 / FRS-BB-475 / RISK-BB-541 |
| TEST-BB-332 | D / I | `OverrideReviewRuleTests`; `OverrideReviewTests` | URS-BB-440 / FRS-BB-476 / RISK-BB-542 |
| TEST-BB-333 | D / I | `DerivedFromSourceRuleTests`; `ResultLifecycleTests.InvalidateVerifiedAboRh_RetiresTheDerivedType_AndWarns`, `InvalidatedType_IsNotASecondConcordantDetermination`, `RejectSpecimen_WithActiveResults_IsRefused_ThenAllowedAfterInvalidation` | URS-BB-441 / FRS-BB-477 / RISK-BB-543 |
| TEST-BB-334 | D / I | `SpecimenRejectionReasonRuleTests`; `SpecimenRejectionReasonTests.CodedRejection_StoresCodeAndText_AndAudits`, `CommentRequiredReason_WithoutComment_IsRefused_ThenStoresComment`, `UnknownInactiveOrBlankReason_IsRefused_AndSpecimenUnchanged` | URS-BB-442 / FRS-BB-478 / RISK-BB-544 |
| TEST-BB-335 | I | `ReportServiceTests.RejectionsByCause_GroupsRejectedSpecimens_AndSkipsOthers`, `SeededReports_Exist_Run_AndCannotBeDeleted`; `SpecimenRejectionReasonTests.CodedRejection_StoresCodeAndText_AndAudits` (rejection time and user) | URS-BB-443 / FRS-BB-479 / RISK-BB-545 |
| TEST-BB-336 | D / I | `RetrospectiveCrossmatchIncompatibleRuleTests`; `Phase4IssuingTests.EmergencyRelease_IncompatibleXm_RaisesCriticalAlert_AndLeadsTheBoard`, `EmergencyRelease_CompatibleXm_RaisesNoAlert`, `EmergencyRelease_IncompatibleXm_StaysOnWorklist` | URS-BB-444 / FRS-BB-480 / RISK-BB-546 |
| TEST-BB-337 | D / I | `AuthorizerDirectoryRuleTests`; `OverrideAuthorizerMatchTests.Provider_User_AndUnknown_AreStamped`, `InactiveProvider_IsNotInDirectory`, `ExistingMatch_IsNotRecomputed_AndLaterEditsDoNotRestamp` | URS-BB-445 / FRS-BB-481 / RISK-BB-547 |
| TEST-BB-338 | D / I | `OverrideActionRuleTests`; `Phase4IssuingTests.MassiveTransfusionIssue_RecordsAMassiveTransfusionOverride_AndQueueNamesIt` | URS-BB-446 / FRS-BB-482 / RISK-BB-548 |
| TEST-BB-339 | I | `OverrideApproveGrantSeederTests.FreshInstall_GrantsSupervisor_AndRecordsTheMarker`, `OlderDatabaseWithoutTheMarker_IsGrantedOnce`, `AdministratorRemoval_AfterTheGrant_IsNotUndone` | OCD-047 |
| TEST-BB-340 | D / I | `ReturnDisposalRuleTests`; `Phase4IssuingTests.Return_AfterThirtyMinutes_DisposalRequested_QuarantinesInstead`, `Return_FailedVisual_QuarantinesAndLeavesOutstanding` | URS-BB-447 / FRS-BB-483 / RISK-BB-549 |
| TEST-BB-341 | I | `Phase4IssuingTests.Return_ToStock_OffersReserveAgain_ThenReissues`, `Return_ToQuarantine_OffersNoReserveAgain` | URS-BB-448 / FRS-BB-484 / RISK-BB-550 |
| TEST-BB-342 | D / I | `TransfusionUnitLifeRuleTests`; `Phase4IssuingTests.DocumentTransfusion_UnitExpiredAfterItStarted_CanBeDocumented`, `DocumentTransfusion_StartedAfterExpiry_IsRefused`, `DocumentTransfusion_StartBeforeIssue_IsRefused`, `DocumentTransfusion_InconsistentTimesOrVolume_AreRefused` (now issued before its documented start) | URS-BB-449 / FRS-BB-485 / RISK-BB-551 |
| TEST-BB-343 | I | `Phase4IssuingTests.StartThenComplete_ShowsTransfusing_ThenFinishesTheSameRecord`, `Start_WithoutIdentifiers_IsRefused_AndRecordsNothing`, `Complete_WithoutStart_OrWithStopBeforeStart_IsRefused`, `FinishedRecordOnAnIssuedIssue_IsNotShownAsStarted_AndCannotBeStartedAgain`, `StartOnlyPermission_CanStart_ButNotComplete` | URS-BB-450 / FRS-BB-486 / RISK-BB-552 |
| TEST-BB-344 | I | `DemoTransfusionConsistencyTests.EveryTransfusionOnAnIssuedIssue_IsARunningTransfusion`; `FdaAabbScenarioTests.LookbackByDin_ListsSeededRecipientAndPendingNotification` (running transfusion counts as reaching the patient) | FRS-BB-486 |
| TEST-BB-345 | I | `DemoDataInvariantTests.SeededUnitsIssuesAndRecords_AreConsistent` | Demo data |
| TEST-BB-346 | D / I | `TransfusionCompletionRuleTests`; `AlertWorkflowTests.Scanner_RaisesTransfusionNotCompleted_AfterReminderHours_AndResolvesWhenCompleted`, `Scanner_TransfusionReminder_OffWhenHoursAreZero` | URS-BB-451 / FRS-BB-487 / RISK-BB-553 |
| TEST-BB-347 | I | `DemoTransfusionConsistencyTests.RunningTransfusion_IsShownAsStarted_OnProductHistoryAndTimeline` | URS-BB-452 / FRS-BB-488 / RISK-BB-554 |
| TEST-BB-348 | D / I | `TransfusionRecordStateTests`; `FdaAabbScenarioTests.RunningTransfusion_HasNoDispositionInLookback_AndReportsInProgress` | URS-BB-453 / FRS-BB-489 / RISK-BB-555 |
| TEST-BB-349 | D / I | `SpecimenLabelIdentityRuleTests`; `SpecimenLabelIdentityTests.WithoutLabelIdentifiers_IsRefused_AndNothingIsAccessioned`, `LabelIdentifiersThatDoNotMatch_AreRefused`, `MatchingLabelIdentifiers_AreRecorded_WithCollectorAndDrawLocation`, `WhenTheFacilityPrefills_TheRecordIsUsed` | URS-BB-454 / FRS-BB-490 / RISK-BB-556 |
| TEST-BB-350 | D / I | `SpecimenReceiptScanRuleTests`; `SpecimenReceiptScanTests.ScanOfTheAccession_ReceivesThatTube_AndRecordsTheMethod`, `ScanOfTheLabelBarcode_ReceivesThatTube`, `UnknownTube_IsRefused_AndNothingChanges`, `ScanningAReceivedTubeAgain_IsRefused_NamingTheAccession` | URS-BB-455 / FRS-BB-491 / RISK-BB-557 |
| TEST-BB-351 | D / I | `SpecimenTransitRuleTests`; `SpecimenReceiptScanTests.AcceptByScan_AfterReceipt_AcceptsThatTube_AndRecordsTheMethod`, `AcceptByScan_BeforeReceipt_IsRefused_NamingTheTube`, `PendingList_ShowsTimeSinceDraw_ThenTimeToReceipt` | URS-BB-456 / FRS-BB-492 |
| TEST-BB-352 | D / I | `DerivedFromSourceRuleTests.TypeRetiredByCorrection_IsAWarningSayingWhenTheTypeReturns`; `ResultLifecycleTests.CorrectVerifiedAboRh_RetiresTheDerivedTypeImmediately_AndWarns` | URS-BB-457 / FRS-BB-493 / RISK-BB-558 |
| TEST-BB-353 | D / I | `SecondAboSeparateSpecimenTests`; `ResultLifecycleTests.SameSpecimenRetest_IsNotASecondDetermination_ButASecondTubeIs`, `Backfill_FillsTheSpecimenFromTheSourceResult` | URS-BB-458 / FRS-BB-494 / RISK-BB-559 |
| TEST-BB-354 | I | `Phase4IssuingTests.ShiftHandoff_CountsRunningTransfusions_AndIncompatibleRetrospectiveCrossmatches` | URS-BB-459 / FRS-BB-495 |
| TEST-BB-355 | D / I | `ManualBloodTypeDocumentationRuleTests`; `Phase3ServicesTests.ManualBloodType_Documented_NeedsAReference_AndIsStored`, `ManualBloodType_Undocumented_StoresNoDocumentation` | URS-BB-460 / FRS-BB-496 / RISK-BB-560 |
| TEST-BB-356 | D / A | `BloodTypeHistoryLabelTests`; `BloodTypeDtoTests.RetiredTestedType_IsMarked_AndDoesNotCount`, `DocumentedManualType_NamesItsRecord_AndCounts` | URS-BB-461 / FRS-BB-497 |
| TEST-BB-357 | D / I | `ResultReleaseRuleTests`; `Hl7OruBuilderTests.FirstVerifiedResult_IsFinal`, `VerifiedCorrection_IsCorrected`, `InvalidatedAfterVerification_IsPostedAsWrong`; `ResultLifecycleTests.Outbound_InvalidatedVerifiedResult_IsSentAsWrong_UnverifiedIsRefused` | URS-BB-462 / FRS-BB-498 / RISK-BB-561 |
| TEST-BB-358 | D / I | `ResultReleaseRuleTests.OnlyCorrectionsAndWithdrawals_AreSentAutomatically`; `ResultEhrUpdateTests.InvalidatingAVerifiedResult_QueuesAWithdrawal_WhenAResultsInterfaceIsEnabled`, `VerifyingACorrection_QueuesACorrection`, `WithoutAnEnabledResultsInterface_NothingIsQueued`, `WhenQueueingFails_TheInvalidationStands_AndAWarningSaysToSendByHand` | URS-BB-463 / FRS-BB-499 / RISK-BB-562 |
| TEST-BB-359 | I | `InventoryServiceTests.ExpireDueUnits_EndsTheReservationOnAnExpiredUnit_AndLeavesOthers`; `AlertWorkflowTests.UnitsExpiredAndExcursion_RaiseEventAlerts` | URS-BB-464 / FRS-BB-500 / RISK-BB-563 |
| TEST-BB-360 | D / I | `ProductAllocationDisplayStatusRuleTests.Evaluate_AnExpiredCrossmatch_IsNotReadyForIssue`; `Phase4IssuingTests.ListReadyToIssue_AnExpiredCrossmatch_ShowsCrossmatchExpired_NotReady` | URS-BB-465 / FRS-BB-501 / RISK-BB-564 |
| TEST-BB-361 | D | `DashboardDueCountTests.ReadyToIssue_CountsOnlyReservationsWhoseCrossmatchExpired` | URS-BB-466 / FRS-BB-502 / RISK-BB-565 |
| TEST-BB-362 | D | `DashboardDueCountTests.ReadyToIssue_IssuableRowsComeFirst_AndKeepTheirOrder`; `DashboardDueCountTests.ReadyToIssue_EachBlockingMark_StopsRoutineIssue` | URS-BB-467 / FRS-BB-503 / RISK-BB-566 |
| TEST-BB-363 | D / I | `CrossmatchSpecimenRuleTests.ExpiredSpecimen_IsAHardStop_NamingTheSpecimenAndTheNextStep`, `AtTheExpirationTime_TheSpecimenHasExpired`, `InDateOrUndatedSpecimen_Passes`, `ExpiredCompatibleCrossmatch_NeedsRepeating_UnlessElectronicOrIssued`; `Phase4IssuingTests.RecordCrossmatch_OnAnExpiredSpecimen_IsRefused_AndNothingIsSaved` | URS-BB-468 / FRS-BB-504 / RISK-BB-567 |
| TEST-BB-364 | D / I | `CrossmatchSpecimenRuleTests.RetrospectiveOnPreTransfusionSpecimen_IsAWarningToOverride`, `PreTransfusionSpecimen_IsCollectedAtOrBeforeIssue`; `Phase4IssuingTests.RetrospectiveXm_OnExpiredPreTransfusionSpecimen_AsksForAnException_ThenRecordsIt`, `RetrospectiveXm_OnSpecimenCollectedAfterIssue_ThatExpired_IsStillAHardStop`, `RetrospectiveXm_Exception_WithoutAnActiveDefinition_IsRefused` | URS-BB-469 / FRS-BB-505 / RISK-BB-568 / OCD-050 |
| TEST-BB-365 | I | `ResultLifecycleTests.InterfaceResend_OnAnExpiredSpecimen_IsRefused_AndThePendingValueStands` | URS-BB-470 / FRS-BB-506 / RISK-BB-569 |
| TEST-BB-366 | I | `ResultCorrectionAfterExpiryTests.CorrectionOfAVerifiedResult_CanBeVerified_AfterTheSpecimenExpires`, `APendingFirstResult_IsStillNotVerified_OnAnExpiredSpecimen`, `CorrectionOnARejectedSpecimen_IsStillRefusedAtVerification` | URS-BB-471 / FRS-BB-507 / RISK-BB-570 / OCD-051 |
| TEST-BB-367 | I | `TestWorklistTests.WorklistCorrection_AfterTheSpecimenExpires_CreatesTheCorrectedVersion`, `CorrectionReason_DoesNotLetAFirstResultPost_OnAnExpiredSpecimen`; `ResultCorrectionAfterExpiryTests.VerifiedResult_CanBeInvalidated_AfterTheSpecimenExpires` | URS-BB-471 / FRS-BB-507 / RISK-BB-570 / OCD-051 |
| TEST-BB-368 | D / I | `VerificationDeadlineRuleTests.PendingResult_WithSpecimenExpiringInsideTheWindow_GetsTheDeadline`, `NoDeadline_OutsideTheWindow_AfterExpiry_OrWithoutAnExpiration`, `NoDeadline_ForCorrectionsOrFinishedResults`, `OnlyAPendingCorrection_IsAllowedAnExpiredSpecimen`; `TestWorklistTests.PendingResult_WhoseSpecimenExpiresSoon_NamesTheDeadline_AndComesFirst`, `PendingCorrection_OnAnExpiredSpecimen_CanStillBeWorkedFromTheWorklist` | URS-BB-472 / FRS-BB-508 / RISK-BB-571 |
| TEST-BB-369 | D | `DashboardDueCountTests.PendingTests_CountsOnlyRowsWithAVerificationDeadline` | URS-BB-473 / FRS-BB-509 / RISK-BB-572 |
| TEST-BB-370 | I | `TestWorklistTests.ShiftHandoff_CountsResultsToVerifyBeforeSpecimenExpiry` | URS-BB-474 / FRS-BB-510 / RISK-BB-573 |
| TEST-BB-371 | I | `TestWorklistTests.PatientTestsTab_CarriesTheVerificationDeadline` | URS-BB-475 / FRS-BB-511 / RISK-BB-571 |
| TEST-BB-372 | D | `BloodTypeDtoDeterminationTests.ChartDeterminations_MatchTheServer`, `TheDto_CarriesTheSpecimen` | URS-BB-476 / FRS-BB-512 / RISK-BB-574 |
| TEST-BB-373 | D | `BloodTypeDtoDeterminationTests.ChartDiscrepancy_MatchesTheIssueGate` | URS-BB-476 / FRS-BB-513 / RISK-BB-574 |
| TEST-BB-374 | I | `Phase4IssuingTests.OutstandingIssue_TimeOutDecision_FollowsTheFacilityWindow` | URS-BB-477 / FRS-BB-514 / RISK-BB-575 |
| TEST-BB-375 | I | `Phase3ServicesTests.ExpirationPreview_MatchesTheSave_ForAnAlloRiskPatient`, `ExpirationPreview_WithoutRisk_IsTheCatalogWindow_AndUnknownPatientFails` | URS-BB-478 / FRS-BB-515 / RISK-BB-576 |
| TEST-BB-376 | I | `Phase3ServicesTests.ExpirationPreview_WithValidityHours_MatchesAccession` | URS-BB-478 / FRS-BB-516 / RISK-BB-576 |
| TEST-BB-377 | I | `SeederTests.Seed_DemoPatientSpecimens_ExpireAsPolicySays` | URS-BB-478 / RISK-BB-576 |
| TEST-BB-378 | I | `Phase4IssuingTests.EmergencyRelease_Override_StoresTrimmedFields_AndNeedsAnAuthorizer` | FRS-BB-517 / OCD-041 |
| TEST-BB-379 | I | `InventoryServiceTests.NearExpiry_NamesThePatientAReservedUnitIsHeldFor`; `AlertWorkflowTests.NearExpiryAlert_OnAReservedUnit_NamesThePatient_AndIsAWarning` | URS-BB-479 / FRS-BB-518 / RISK-BB-577 |
| TEST-BB-380 | D | `DashboardDueCountTests.ReadyToIssueCard_NamesExpiringSoonAndExpiredCrossmatches` | URS-BB-479 / FRS-BB-519 / RISK-BB-577 |
| TEST-BB-381 | D / I | `ExceptionCatalogChangeReasonRuleTests.MissingOrShortReason_IsAHardStop`, `EightCharactersAfterTrimming_Passes`; `AdminCatalogTests.ExceptionDefinition_CreateAndUpdate_WriteConfigure`; `ExceptionDefinitionAuthorizationTests.Deactivate_WithoutAdminConfigActivate_IsRejected` | URS-BB-480 / FRS-BB-520 / RISK-BB-578 |
| TEST-BB-382 | D / I | `CompatibilityTableChangeReasonRuleTests.ActiveTable_WithoutAReason_IsAHardStop`, `ActiveTableWithReason_OrDraftTable_Passes`; `CompatibilityRuleAdminTests.RuleInTheActiveTable_ChangesOnlyWithAReason` | URS-BB-481 / FRS-BB-521 / RISK-BB-579 |
| TEST-BB-383 | D / I | `CompatibilityTablePolicyTests.ActiveHardStopRow_MakesAMatchingWarningAHardStop`, `SeededRowsEqualToTheBuiltInDefault_ChangeNothing`, `Table_NeverSoftensAHardStop`, `InactiveRow_OtherComponentClass_OtherCode_OrPass_LeaveTheResultAlone`, `Admin_CannotSaveARowSofterThanTheBuiltInRule`; `CompatibilityRuleValidatorTests.Rule_ValidObject_Passes`; `Phase4IssuingTests.Issue_ActiveCompatibilityTable_MakesAWarningAHardStop_AndNeverSoftens` | URS-BB-482 / FRS-BB-522 / RISK-BB-580 / OCD-052 |
| TEST-BB-384 | D | `CompatibilityTablePolicyTests.DescribeAtIssue_MatchesWhatTheGateDoes` | URS-BB-482 / FRS-BB-523 / RISK-BB-580 |
| TEST-BB-385 | I | `UserAdminAuthorizationTests.AccessChanges_RequireAReason_AndKeepTheBeforeState`, `RolePermissionOrLevelChange_NeedsAReason_DescriptionDoesNot` | URS-BB-483 / FRS-BB-524 / RISK-BB-581 |
| TEST-BB-386 | D / I | `EmergencyPreSpecimenRuleTests.OnlyGroupORedCellsAndAbOrAPlasma`, `Applies_OnlyToEmergency_WithNoUsableSpecimen`, `Gate_EmergencyGroupORedCells_WithoutSpecimen_IsAnOverridableWarning_ThatSaysToCollectOne`, `Gate_EmergencyGroupARedCells_WithoutSpecimen_IsAHardStop`, `Gate_RoutineIssue_WithoutSpecimen_StaysAHardStop`, `Gate_Emergency_WithAnotherPatientsSpecimen_StaysAHardStop`, `Gate_Emergency_WithAnExpiredSpecimen_UsesThePreSpecimenRule`; `Phase4IssuingTests.EmergencyRelease_WithAnExpiredSpecimen_GroupORedCells_IssuesUnderOverride` | URS-BB-484 / FRS-BB-525 / RISK-BB-582 / OCD-053 |
| TEST-BB-387 | I | `Phase4IssuingTests.ReadyToIssue_ExpiredSpecimen_OffersEmergencyOnlyForGroupORedCells` | URS-BB-484 / FRS-BB-526 / RISK-BB-582 |
| TEST-BB-388 | D | `AlertHelpCoverageTests.EverySource_HasAHelpName_AndIsDescribedOnTheAlertsPage`, `ThePageCount_MatchesTheSources` | Alerts help / `AlertRule.HelpName` |
| TEST-BB-389 | I | `ExceptionDefinitionCoverageTests.TheScan_FindsTheKnownOverridePaths`, `EveryCheckedCode_HasAnActiveOverridableSeededDefinition` | Exception catalog / `ExceptionOverridePolicy` |
| TEST-BB-390 | D / I | `RetrospectiveCrossmatchIncompatibleRuleTests.Deviation_IsCritical_AndItsNumberIsNamedInTheWarningAndAlert`; `Phase4IssuingTests.EmergencyRelease_IncompatibleXm_RaisesCriticalAlert_AndLeadsTheBoard`, `EmergencyRelease_CompatibleXm_RaisesNoAlert` | URS-BB-444 / FRS-BB-527 / RISK-BB-546 / OCD-046 |
| TEST-BB-391 | D / I | `OutsideProviderRuleTests`; `OutsideProviderTests.Add_WithPermissionAndReason_CreatesAnOutsideProvider_WithAnAssignedId_AndAuditsTheReason`, `Add_WithoutPermission_IsRefused_AndNothingIsAdded`, `Add_WithoutReason_WithoutName_OrAlreadyListed_IsRefused`, `AnOverrideAuthorizedByTheAddedProvider_IsRecordedAsOutsideProvider` | URS-BB-485 / FRS-BB-528 / RISK-BB-583 / OCD-055 |
| TEST-BB-392 | D / I | `DowntimeBackEntryRuleTests`; `Phase4IssuingTests.Downtime_FilesAnIssueAndTransfusionAtThePaperTime_EvenAfterTheUnitExpired` | URS-BB-486 / FRS-BB-529 / RISK-BB-584 / OCD-054 |
| TEST-BB-393 | D / I | `SpecimenReceiptScanRuleListTests`; `SpecimenReceiptScanTests.ScanRequired_RefusesReceiptFromARow_ButAcceptsTheScan`, `ScanNotRequired_ByDefault_ReceiptFromARowIsAllowed`, `ScanRequired_DuplicateLabel_DoesNotSendTheUserToTheRow` | URS-BB-487 / FRS-BB-530 / OCD-056 |
| TEST-BB-394 | D / I | `DowntimeBackEntryRuleTests.FollowOn_OnlyForABackEnteredIssue_WithTheRightDin`; `Phase4IssuingTests.DowntimeBackEntry_WardReceiptAndTransfusion_UseThePaperDin_InPlaceOfTheScan` | URS-BB-486 / FRS-BB-531 / RISK-BB-584 / OCD-054 |
| TEST-BB-395 | D / I | `DowntimeBackEntryRuleTests.ReceiptTime_IsRequired_NotBeforeTheIssue_AndNotInTheFuture`; `Phase4IssuingTests.DowntimeBackEntry_WardReceiptAndTransfusion_UseThePaperDin_InPlaceOfTheScan` (In transit row, receipt time checks, stamped time, audit) | URS-BB-486 / FRS-BB-532 / RISK-BB-584 / OCD-054 |
| TEST-BB-396 | I | `DowntimeReconciliationTests.GetSnapshot_CountsOpenWorkAndReportsChain` (back-entered issues: open without receipt, open with receipt, transfused) | URS-BB-486 / FRS-BB-533 / OCD-054 |
| TEST-BB-397 | A | `FacilityPolicyDefaultsCoverageTests.EveryKey_IsInTheCatalog_UnlessRetired`, `EveryGetter_ReadsACatalogKey_AndUsesTheCatalogDefault` | URS-BB-488 / FRS-BB-534 / RISK-BB-585 / OCD-008 |
| TEST-BB-398 | I | `FacilityPolicyStorageTests.Seeding_AnUpgradedDatabase_StoresEveryMissingPolicy_AtItsDefault_WithHistory`, `Seeding_Twice_AddsNothingMore` | URS-BB-488 / FRS-BB-535 / RISK-BB-585 |
| TEST-BB-399 | I | `Phase5Hl7Tests.ResolveQueueItem_ClearsTheRow_WithoutReprocessing`, `Replay_AfterPatientExists_ResolvesMappingError`, `OutboundSender_Aa_ResolvesErrorQueue` | URS-BB-489 / FRS-BB-536 |
| TEST-BB-400 | D / I | `InstrumentMessageFollowUpRuleTests`; `InstrumentInterfaceTests.FailedMessage_ClosesOnASuccessfulReplay_AndProcessedMessages_AreNotReplayed`, `FailedMessage_ResolvedByHand_NeedsAReason_AndIsAudited` | URS-BB-489 / FRS-BB-537 / RISK-BB-586 |
| TEST-BB-401 | A / I | `DashboardQueueCatalogTests.InterfaceCards_FollowTheInterfacePermissions`; `DashboardHomeTests.InterfaceFailures_AreAttention_WhenNonZero_AfterPatientSafetyItems`; `DowntimeReconciliationTests.GetSnapshot_CountsOpenWorkAndReportsChain` | URS-BB-489 / FRS-BB-538 |
| TEST-BB-402 | D / I | `LateReactionReportRuleTests.AValidReport_Passes_WithOrWithoutAnOnset`, `Refusals_SayWhy`; `Phase4IssuingTests.LateReactionReport_OpensAnInvestigation_AndMarksTheTransfusion` | URS-BB-490 / FRS-BB-539 / RISK-BB-587 |
| TEST-BB-403 | I | `SpecialRequirementReactionLinkTests.Requirement_AddedFromAReaction_IsLinked_AndAudited`, `Requirement_CannotLinkAnotherPatientsReaction_OrOneThatDoesNotExist` | URS-BB-490 / FRS-BB-540 / OCD-057 |
| TEST-BB-404 | D | `ReactionNextStepRuleTests.FatalityFollowUp_LeadsEverything_EvenWhenClosed`, `Steps_FollowTheUrgencyOrder`, `ARemainderThatCannotBeHeld_IsNotAskedToBeHeld` | URS-BB-490 / FRS-BB-541 |
| TEST-BB-405 | A | `PendingSpecimenAttentionRuleTests.ExpiredTubes_AreCounted_AndMakeTheCardNeedAttention`, `NoExpiredTubes_KeepsAPlainCount` | URS-BB-487 / FRS-BB-542 |
| TEST-BB-406 | D / I | `QuarantineReleaseRuleTests.OrdinaryHolds_CanBeReleased`, `ReactionRemainder_WaitsForTheInvestigation`, `Expired_RetypeMismatch_AndDisposal_AreNeverReleased_AndSayWhatToDo`; `InventoryServiceTests.QuarantineRelease_FollowsWhyTheUnitIsHeld` | URS-BB-491 / FRS-BB-543 / RISK-BB-588 |
| TEST-BB-407 | D / I | `HoldReleaseRuleTests.Release_NeedsAReason_AndAnInDateUnit`; `InventoryServiceTests.ReleaseFromQuarantineAndHold_WriteProductStatus` | URS-BB-491 / FRS-BB-544 |
| TEST-BB-408 | I | `InventoryServiceTests.MarkMissing_ThenLocate_EntersQuarantine`, `MarkDamaged_ThenInspect_EntersQuarantine`, `LocateAndInspect_WriteProductStatus` | URS-BB-491 / FRS-BB-545 |
| TEST-BB-409 | D / I | `ReactionConclusionRuleTests.Closing_NeedsAReactionAndATreatment_NoneCountsForEach`, `CodesMustBeOnTheActiveList_OfTheRightKind_AndNoTreatmentStandsAlone`, `TheNoneEntries_CannotBeDeactivatedOrRecoded`; `ReactionNextStepRuleTests.AWorkedUpCase_WithoutAConclusion_AsksForIt`; `ReactionCatalogTests.Seeding_GivesNoneOnBothLists_AndTheyCannotBeRemovedOrRecoded`, `Closing_RecordsTheConclusion_FromTheLists_AsTheyReadThen`, `NoReaction_AndNoTreatment_CloseAnInvestigation` | URS-BB-492 / FRS-BB-546 / OCD-057 |
| TEST-BB-410 | D / I | `StorageLocationChangeReasonRuleTests.AReasonOfAtLeastEightCharacters_IsRequired`; `InventoryLocationAuthorizationTests.CreateAndUpdate_WriteConfigure`, `Deactivate_WithoutAdminConfigActivate_IsRejected`, `Deactivate_WhileUnitsAreStored_IsRefused` | URS-BB-483 / FRS-BB-547 |
| TEST-BB-411 | D / I | `ValidatedConfigChangeReasonRuleTests.AReasonOfAtLeastEightCharacters_IsRequired_AndNamesWhatChanged`; `Phase4IssuingTests.TransportContainer_Update_And_Deactivate_NeedAReason`, `MtpActivation_WithInactiveOrUnknownPack_IsRefused` | URS-BB-483 / FRS-BB-548 |
| TEST-BB-412 | D / I | `SpecialRequirementCategoryRuleTests.ARequirementForOneUnitCategory_IgnoresUnitsOfAnother_AndAllCategoriesAppliesToEvery`, `UnitAbo_AcceptsOnlyTheAllowedGroups_AndRhNegative_OnlyRhNegativeUnits`, `UnitTestNegative_IsMetByTheProductCode_OrANegativeTestOnTheUnit_AndNotOtherwise`, `Informational_NeverBlocks_SelectionOrIssue`, `ARequirement_AppliesFromItsStart_AndNoLongerOnOrAfterItsEnd`, `AtIssue_AnUnmetTypingStops_ButOnEmergencyRelease_NeedsTheOverride_WhileProceduresStillStop`, `Validator_PutsEachKindInItsTable_AndAsksForWhatTheKindNeeds`, `ChoiceLabels_NameTheUnitCategory`; `Phase4IssuingTests.Issue_GroupORedCellsOnly_RefusesAGroupARedCell_ButNotGroupAPlasma`, `Issue_UnmetModification_OnEmergencyRelease_IssuesUnderTheRecordedOverride`, `Issue_CmvNegativeTyping_IsMetByANegativeTestRecordedOnTheUnit`; `PatientAllocationTests.ListCompatibleUnits_GroupORedCellsOnly_AppliesToRedCellsOnly_UntilItsEndDate`; `SpecialRequirementAdminTests.Create_InEachTable_AsksForWhatThatTableNeeds`, `Backfill_PlacesEarlierDefinitions_AndKeepsAllCategories`, `ChartDates_AreFacilityMidnight_AndTheEndMustFollowTheStart` | URS-BB-493 / FRS-BB-549, FRS-BB-550 / RISK-BB-589 |
| TEST-BB-413 | D / I | `UnitSpecialTestRuleTests.ACodeAndANegativeOrPositiveResult_AreRequired`, `TheSameResultTwice_IsRefused_AndAChange_NeedsAReason`; `UnitSpecialTestTests.Record_KeepsTheResult_AuditsIt_AndRefusesTheSameResultAgain`, `Correction_NeedsAReason_KeepsHistory_AndTheLatestResultCounts`, `Record_WithoutInventoryReceive_IsRefused` | URS-BB-493 / FRS-BB-551 / RISK-BB-589 |
| TEST-BB-414 | I | `PatientAllocationTests.ListActive_ReservedUnitThatFailsALaterRequirement_SaysWhatItLacks` | URS-BB-493 / FRS-BB-552 / RISK-BB-589 |
| TEST-BB-415 | D | `IssueRunTests.NextForPatient_OffersThatPatientsOtherReadyUnits_OldestReservationFirst`, `UnitsTheBoardWouldNotIssueRoutinely_AreNotOffered_ButCounted` | URS-BB-494 / FRS-BB-553 |
| TEST-BB-416 | D | `IssueRunTests.NextToReceive_OffersTheRestOfTheSameCooler_ForThatPatient_EarliestFirst`, `NextToReceive_WithoutACooler_MatchesTheDestination_AndOnlyUncooledUnits` | URS-BB-494 / FRS-BB-554 |
| TEST-BB-417 | D / I | `Hl7BpsBuilderTests.Dispensed_SendsBpsO29_WithTheUnitTheOrderAndWhereItWent`, `Returned_SendsReturnedUnused_WithoutADestination_AndWithoutAnOrderUsesTheIssue`, `TheDispenseStatus_CanBeTranslatedForASite`; `Phase4IssuingTests.IssueAndReturn_QueueADispenseMessage_OnlyWithAnEnabledBloodProductInterface` | URS-BB-495 / FRS-BB-555 |
| TEST-BB-418 | D | `IssueRunTests.NextAtBedside_PutsUnitsStillTransfusingFirst_ThenReceivedOnes_ForThatPatientOnly` | URS-BB-494 / FRS-BB-556 |
| TEST-BB-419 | D | `IssueRunTests.APickedUnit_FillsItsReservedPatient_OrSaysWhoseItIs` | URS-BB-494 / FRS-BB-557 |
| TEST-BB-420 | D | `IssueRunTests.RoutineIssueBlocks_NameWhatStopsRoutineIssue_AndAreEmptyWhenReady` | URS-BB-494 / FRS-BB-558 |
| TEST-BB-421 | D | `IssueRunTests.AnIssuedUnitsNextStep_FollowsReceiptThenStartThenComplete_AndReturnStopsOnceStarted` | URS-BB-494 / FRS-BB-559 |
| TEST-BB-422 | D / I | `CrossmatchShownStatusTests.ARecordedResult_IsShown_OtherwiseTheClinicalStatus`; `PatientTimelineTests.RecordedCrossmatchResults_AndWardReceipt_AreShown`; `Phase4IssuingTests.Issue_CmvNegativeTyping_IsMetByANegativeTestRecordedOnTheUnit` (records the crossmatch and asserts its clinical status) | URS-BB-494 / FRS-BB-560 / RISK-BB-590 |
| TEST-BB-423 | D | `DashboardQueueCatalogTests.Select_NearExpiry_ForInventoryOrIssue_OpensTheNearExpiryBoard`; `DashboardHomeTests.NearExpiry_IsAnIssueDeskAndSupervisorQueue_AndReservedOnesNeedAttention` | URS-BB-496 / FRS-BB-561 |
| TEST-BB-424 | D | `IssueRunTests.NearExpiry_OffersIssueForAReadyReservedUnit_AndAllocateWhenOrdersAreOpen` | URS-BB-496 / FRS-BB-562 |
| TEST-BB-425 | D / I | `DashboardDueCountTests.LapsedReservations_AreCountedOnTheReadyCard`; `Phase4IssuingTests.LapsedReservation_StaysOnReadyToIssue_UntilReleasedWithAReason` | URS-BB-497 / FRS-BB-563 |
| TEST-BB-426 | D / I | `MinimumStockRuleOpenOrdersTests.OpenOrdersExceedOnHand_OnlyWhenThereAreMoreOrdersThanUnits`; `MinimumStockOpenOrdersTests.OpenOrders_CountOnlyActiveProductLines_OnOpenOrders` | URS-BB-498 / FRS-BB-564 |
| TEST-BB-427 | D | `TestWorkItemBenchActionTests.AnEnteredResult_SaysVerify_WhateverItsSource`, `TheEntererOfAnAboRh_SeesReview_OthersSeeVerify_AndThePromptNamesTheOrigin` | URS-BB-499 / FRS-BB-566 |
| TEST-BB-428 | D | `TestWorkItemBenchActionTests.ToVerify_KeepsWaitingResults_ButNotEmptyBlockedOrOwnAboRhLines` | URS-BB-499 / FRS-BB-567 |
| TEST-BB-429 | D / I | `ShiftHandoffSummaryTests.Summary_NamesTheNewCounts_OnlyWhenAboveZero`; `TestWorklistTests.ShiftHandoff_CountsResultsToVerifyBeforeSpecimenExpiry`; `Phase4IssuingTests.LapsedReservation_StaysOnReadyToIssue_UntilReleasedWithAReason` | URS-BB-500 / FRS-BB-568 |
| TEST-BB-430 | I | `DowntimePatientSummaryTests.Summary_ListsPatientsBeingWorkedFor_WithTypeAntibodiesRequirementsSpecimensAndUnits`; `DowntimePatientSummaryTests.Print_IsAudited_WithThePatientsOnTheSheet` | URS-BB-501 / FRS-BB-569 |
| TEST-BB-431 | I | `TestWorklistTests.DowntimeSnapshot_CountsResultsToVerify_AndThoseDueBeforeSpecimenExpiry`; `Phase4IssuingTests.LapsedReservation_StaysOnReadyToIssue_UntilReleasedWithAReason` | URS-BB-502 / FRS-BB-570 |
| TEST-BB-432 | D | `TestWorkItemBenchActionTests.ForTube_KeepsTheScannedTubesLines_AndFirstToWorkSkipsBlockedOnes` | URS-BB-503 / FRS-BB-571 |
| TEST-BB-433 | D / I | `TestWorkItemBenchActionTests.ForTube_MatchesTheLabelBarcode_AndNamesTheTubeByItsAccession`; `TestWorklistTests.WorklistRow_CarriesTheLabelBarcode_AndALabelScanFindsIt` | URS-BB-503 / FRS-BB-572 |
| TEST-BB-434 | I | `DowntimePatientSummaryTests.OnePatient_IsOnTheSheetEvenWithNothingCurrent_AndThePrintIsAuditedAgainstThem` | URS-BB-501 / FRS-BB-573 |
| TEST-BB-435 | D | `DashboardQueueCatalogTests.ToVerify_ForVerifiersOnly_CountsTheirOwnVerifiableResults_WithTheExpiryNote` | URS-BB-504 / FRS-BB-574 |
| TEST-BB-436 | I | `PatientListFlagsTests.PatientList_ShowsCurrentType_ActiveAntibodies_AndRequirementsInEffect` | URS-BB-505 / FRS-BB-575 |
| TEST-BB-437 | I | `UniversalLookupTests.PatientHit_CarriesTypeAndAlerts_FromTheSurvivingChart` | URS-BB-505 / FRS-BB-576 |
| TEST-BB-438 | D | `PatientPickerLabelTests.PickerLabel_ShowsTypeAndAlerts_AndMarksMergedRecords` | URS-BB-505 / FRS-BB-577 |
| TEST-BB-439 | I | `SeederTests.Seed_PopulatesReferenceAndDemoData_AndIsIdempotent` (special-requirements demo patient: MRN0023 with IRRAD-RBC, CMVNEG-RBC, and CALL-TSMD in effect, typed O+ twice) | SRS-BB-457 |
| TEST-BB-440 | D / I | `PatientListFlagsTests.PatientList_ShowsCurrentType_ActiveAntibodies_AndRequirementsInEffect`; `UniversalLookupTests.PatientHit_CarriesTypeAndAlerts_FromTheSurvivingChart`; `PatientPickerLabelTests.PickerLabel_ShowsTypeAndAlerts_AndMarksMergedRecords` | URS-BB-505 / FRS-BB-578 |
| TEST-BB-441 | I | `Phase4IssuingTests.CompatibilityReserve_RefusesAUnitThatMissesARequirement_ButReservesOneThatMeetsIt` | URS-BB-506 / FRS-BB-579 |
| TEST-BB-442 | D / I | `ReactionWorkupRulesTests.Settings_AcceptOnlyReleasedGroups_AndNeedAReason`; `ReactionWorkupServiceTests.Settings_StartAtTheStarterGroups_AndAcceptOnlyReleasedGroupsWithAReason` | URS-BB-507 / FRS-BB-581 |
| TEST-BB-443 | I | `ReactionWorkupServiceTests.PreSpecimen_OrdersItsTestGroup_OnTheChosenTube_AndOptionsSuggestTheCrossmatchTube`; `ReactionWorkupServiceTests.Attach_RefusesTheWrongTube_AnUnchosenGroup_AndAClosedCase` | URS-BB-507 / FRS-BB-582 |
| TEST-BB-444 | I | `ReactionWorkupServiceTests.ExpiredPreTube_IsUsed_AndThePostTubeIsAccessionedWithItsGroup`; `TestWorklistTests.ExpiredTube_TakesReactionWorkupResults_ButNotOrdinaryOnes` | URS-BB-507 / FRS-BB-583 |
| TEST-BB-445 | D | `ReactionWorkupRulesTests.PreSpecimen_MustBeThePatients_Usable_AndCollectedBeforeTheIssue`; `ReactionWorkupRulesTests.PostSpecimen_MustBeANewAcceptedTube_CollectedAfterTheStart`; `ReactionWorkupRulesTests.ExpiredSpecimens_AreAllowedOnlyForReactionWorkupOrders` | URS-BB-507 / FRS-BB-582, FRS-BB-583 |
| TEST-BB-446 | D / I | `ReactionWorkupRulesTests.CloseGate_NamesTheNextMissingStep_InOrder`; `ReactionInvestigationServiceTests.Close_WaitsForEveryWorkupTestToBeVerified_AndTheBoardShowsTheResults`; `ReactionInvestigationServiceTests.RepeatAboRh_ComesFromTheWorkupResults` | URS-BB-507 / FRS-BB-584 |
| TEST-BB-447 | I | `SeederTests.Seed_PopulatesReferenceAndDemoData_AndIsIdempotent` (MRN0006 workup: ACC0014 pre with ORD0016, ACC0024 post with RXN-n-POST unresulted, settings TRX-PRE and TRX-POST) | URS-BB-507 / FRS-BB-584 |
| TEST-BB-448 | I | `ReactionWorkupServiceTests.CancelledWorkupOrder_FreesTheRole_ForAReplacementTube` | URS-BB-507 / FRS-BB-582 |
| TEST-BB-449 | I | `ReactionInvestigationServiceTests.Report_CarriesTheTransfusionRecordAndWorkup_AndItsPrintIsAudited` | URS-BB-508 / FRS-BB-585 |
| TEST-BB-450 | I | `TestWorklistTests.ExpiredTube_TakesReactionWorkupResults_ButNotOrdinaryOnes` | URS-BB-507 / FRS-BB-586 |
| TEST-BB-451 | I | `TestWorklistTests.RejectedTube_NamesItsWaitingOrders_AndTheBenchAsksForRecollection` | URS-BB-509 / FRS-BB-587 |
| TEST-BB-452 | D | `DashboardQueueCatalogTests.PendingTestsNote_NamesRecollections_AndTheRecollectViewKeepsThem` | URS-BB-509 / FRS-BB-588 |
| TEST-BB-453 | I | `InventoryServiceTests.TransferByScan_MovesTheScannedUnit_AndRefusesWhatItCannotMove` | URS-BB-510 / FRS-BB-589 |
| TEST-BB-454 | I | `OperationsWorkflowTests.Count_ReportsDifferencesAndKeepsThemAfterTheUnitMoves` | URS-BB-511 / FRS-BB-590 |
| TEST-BB-455 | I | `OperationsWorkflowTests.Count_ReportsDifferencesAndKeepsThemAfterTheUnitMoves` | URS-BB-511 / FRS-BB-591 |
| TEST-BB-456 | I | `InventoryServiceTests.CoolerCheck_CatchesWrongAndUnissuedUnits_AndFinishingIsAudited` | URS-BB-512 / FRS-BB-592 |
| TEST-BB-457 | U | `CoolerCheckNoticeTests.CoolerCheckNotice_SaysWhetherTheCoolerWasCheckedBeforeItLeft` | URS-BB-512 / FRS-BB-593 |
| TEST-BB-458 | U | `IssueRunTests.NextToReturn_OffersTheRestOfTheCooler_ForThatPatient_NotOnesTransfusing` | URS-BB-513 / FRS-BB-594 |
| TEST-BB-459 | I | `OperationsWorkflowTests.Count_ReportsDifferencesAndKeepsThemAfterTheUnitMoves` | URS-BB-511 / FRS-BB-595 |
| TEST-BB-460 | U, I | `ShiftHandoffSummaryTests.Summary_NamesCoolersOut_AndTheirChecks`; `ShiftHandoffServiceTests.Create_CountsCoolersInTransit_AndTheirChecks` | URS-BB-512 / FRS-BB-596 |
| TEST-BB-461 | U | `DashboardQueueCatalogTests.InTransitNote_NamesOverdueUnits_AndCoolerChecks` | URS-BB-512 / FRS-BB-597 |
| TEST-BB-462 | I | `SeederTests.Seed_DemoCoolers_ShowEachCheckState_Once` | URS-BB-512 / FRS-BB-592 |
| TEST-BB-463 | U | `DashboardDueCountTests.ReactionsNote_NamesPostSpecimenAndWorkupStillToVerify` | URS-BB-507 / FRS-BB-598 |
| TEST-BB-464 | I, U | `SupervisorQueueServiceTests.List_WithInventoryRelease_IncludesMissingUnit_UntilLocated`; `SupervisorQueueRuleTests.KindSortOrder_PutsAntibodyReviewFirst` | URS-BB-337 / FRS-BB-599 |
| TEST-BB-465 | U, I | `DashboardQueueCatalogTests.NoSpecimen_ListsRushFirst_AndTheNoteCountsStatOrders`; `SeederTests.Seed_PopulatesReferenceAndDemoData_AndIsIdempotent` | URS-BB-509 / FRS-BB-600 |
| TEST-BB-466 | U, I | `PossibleDuplicatePatientRuleTests.SameBirthday_MatchesOnLastNameAndInitial_OrSwappedNames`; `PatientServiceTests.Create_PossibleDuplicate_IsRefusedUntilConfirmed_AndTheConfirmationIsAudited` | URS-BB-514 / FRS-BB-601 |
| TEST-BB-467 | I | `PatientServiceTests.PossibleDuplicatePairs_ListActiveMatches_OlderFirst`; `SeederTests.Seed_PopulatesReferenceAndDemoData_AndIsIdempotent` | URS-BB-514 / FRS-BB-602 |
| TEST-BB-468 | I | `SupplierOrderTests.Reconcile_CountsEachDeliveredUnitOnce`; `SupplierOrderTests.Order_FromMinimumStockShortfall_EditSubmitReceive` | URS-BB-411 / FRS-BB-603 |
| TEST-BB-469 | I | `SeederTests.Seed_PopulatesReferenceAndDemoData_AndIsIdempotent` | URS-BB-411 / FRS-BB-603 |
| TEST-BB-470 | U | `BenchShortcutTests.Shortcut_clicks_only_row_toggles_and_ignores_typing`; `BenchShortcutTests.Worklist_rows_carry_the_toggle_and_entry_markers` | URS-BB-515 / FRS-BB-604 |
| TEST-BB-471 | U | `CrossmatchUnitOfferTests.Offer_IsReservedPlusCompatible_CountedOnce`; `CrossmatchUnitOfferTests.UnreadableCompatibleList_OffersEveryUnit_AndSaysWhy` | URS-BB-506 / FRS-BB-605 |
| TEST-BB-472 | I | `InventoryServiceTests.DiscardExpiredByScan_DiscardsOnlyExpiredUnits_WithTheExpiredReason` | URS-BB-516 / FRS-BB-606 |
| TEST-BB-473 | U | `DashboardHomeTests.ExpiredOnShelf_IsForDiscarders_AndNeedsAttentionAboveZero` | URS-BB-516 / FRS-BB-607 |
| TEST-BB-474 | U, I | `ShiftHandoffSummaryTests.Summary_NamesExpiredUnitsOnTheShelf`; `InventoryServiceTests.DiscardExpiredByScan_DiscardsOnlyExpiredUnits_WithTheExpiredReason` | URS-BB-516 / FRS-BB-608 |
| TEST-BB-475 | I | `InventoryServiceTests.ReturnToSupplierByScan_ReturnsEachUnit_WithTheShipmentReason`; `OperationsWorkflowTests.Count_ReportsDifferencesAndKeepsThemAfterTheUnitMoves` | URS-BB-517 / FRS-BB-609 |
| TEST-BB-476 | I | `InventoryServiceTests.RepeatedStatusActions_AreRefused_AndKeepTheFirstReason` | URS-BB-517 / FRS-BB-610 |
| TEST-BB-477 | I | `ReportServiceTests.TestTurnaround_MinutesFromOrderAndReceipt_ByPriority`; `ReportServiceTests.SeededReports_Exist_Run_AndCannotBeDeleted` | URS-BB-518 / FRS-BB-611 |
| TEST-BB-478 | I | `DowntimePatientSummaryTests.AntibodyCard_CarriesTypeAndActiveAntibodies_AndPrintIsAudited` | URS-BB-519 / FRS-BB-612 |
| TEST-BB-479 | U, I | `DormantAccountRuleTests.Dormant_WhenActivePersonNotSignedInWithinTheDays`; `SecurityUpkeepApiTests.AccessReview_NeedsEveryDecision_AndTurnsOffWhatWasMarked` | URS-BB-520 / FRS-BB-613 |
| TEST-BB-480 | U, I | `IssueRequestServiceTests.Request_ThenCancel_KeepsTheTrail_AndRefusesWhatItShould`; `DashboardDueCountTests.Requested_LeadReadyToIssue_AndAreNamedOnTheCard` | URS-BB-521 / FRS-BB-614 |
| TEST-BB-481 | U | `PatientVisitLocationTests.ReservationVisit_WinsWhenOpen_ElseLatestOpenVisit`; `PatientVisitLocationTests.NoOpenVisitWithALocation_SuggestsNothing` | URS-BB-521 / FRS-BB-615 |
| TEST-BB-482 | U | `PatientVisitLocationTests.ChartVisitList_GivesTheSameChoice` | URS-BB-521 / FRS-BB-616 |
| TEST-BB-483 | I | `Phase4IssuingTests.CompletionOverdue_LeadsTheIssuedList` | URS-BB-451 / FRS-BB-617 |
| TEST-BB-484 | U | `DashboardQueueCatalogTests.SupervisorNote_NamesTheItemsWithADeadlineOrAReview` | URS-BB-337 / FRS-BB-618 |
| TEST-BB-485 | I | `PatientTestHistoryTests.Rows_NameTheEnterer_AndRevisedOnlyGroupsTheCorrectionChain` | URS-BB-067 / FRS-BB-619 |
| TEST-BB-486 | U | `OrderVisitDefaultsTests.LocationFor_MatchesCodeOrName_OnlyWhenExactlyOneActiveLocation`; `OrderVisitDefaultsTests.AttendingFor_FindsTheVisitAttending_OrNothing` | URS-BB-522 / FRS-BB-620 |
| TEST-BB-487 | U | `AlertInboxViewTests.Kinds_AreNamedAsTheHelpPage_MostSevereFirst`; `AlertInboxViewTests.OpenFor_UsesMinutesThenHoursThenDays` | URS-BB-409 / FRS-BB-621 |
| TEST-BB-488 | U | `PatientChartUrlsTests.Links_NameTheTube_TheOrder_OrTheVisit`; `PatientChartUrlsTests.TheChart_ReadsEveryQueryNameTheLinksUse` | URS-BB-523 / FRS-BB-622 |
| TEST-BB-489 | U, I | `DeviationStatusRuleTests.ClosingNeedsAnAction_AndARecordedActionIsNotCleared`; `DeviationServiceTests.Close_NeedsACorrectiveAction_AndReopenKeepsTheEarlierCloseInTheAudit` | URS-BB-524 / FRS-BB-623 |
| TEST-BB-490 | U | `DashboardQueueCatalogTests.Deviations_ForManagers_CountOpenAndNameCritical` | URS-BB-524 / FRS-BB-624 |
| TEST-BB-491 | I | `DeviationServiceTests.ListForRecord_MatchesTheRecordAndOlderSpellings_OpenFirst` | URS-BB-524 / FRS-BB-625 |
| TEST-BB-492 | U | `DeviationRecordTypesTests.EveryLookupKind_MapsToARecordType`; `DeviationRecordTypesTests.RecordPages_FindOlderSpellings` | URS-BB-524 / FRS-BB-626 |
| TEST-BB-493 | U, I | `ShiftHandoffSummaryTests.Summary_NamesOpenAndCriticalDeviations`; `ShiftHandoffServiceTests.Create_CountsOpenAndCriticalDeviations` | URS-BB-524 / FRS-BB-627 |
| TEST-BB-494 | U | `DashboardQueueCatalogTests.ReagentQc_ForResultEntry_NamesFailedAndOverdue` | URS-BB-391 / FRS-BB-628 |
| TEST-BB-495 | U | `ReagentQcResultBlockTests.Blocked_OnlyWhenPolicyOnAndWorkOpen` | URS-BB-391 / FRS-BB-629 |
| TEST-BB-496 | I | `ReagentQcHistoryTests.RecentQc_NewestFirst_WithinTheWindow_AndTheFormHelpers` | URS-BB-391 / FRS-BB-630 |
| TEST-BB-498 | U, I | `Hl7OruBuilderTests.NoResultNotice_CarriesTheOrderAndTheReason`; `SpecimenRejectionEhrNoticeTests.Rejecting_QueuesANoResultNoticePerOpenTest_OnlyWithAResultsInterface`; `SpecimenRejectionEhrNoticeTests.AFailureToQueue_KeepsTheRejection_AndWarns` | URS-BB-509 / FRS-BB-632 |
| TEST-BB-499 | I | `Phase5Hl7Tests.DispenseRequest_RequestsTheOneReservedUnit_ThenACancelWithdrawsIt`; `Phase5Hl7Tests.DispenseRequest_UsesThePatientLocation_WhenNoDeliverToIsSent`; `Phase5Hl7Tests.DispenseRequest_ForAnOrderWithSeveralUnits_GoesToTheErrorQueue_AndChangesNothing`; `Phase5Hl7Tests.DispenseRequest_ByDin_PicksThatUnit_EvenWhenTheOrderHasSeveral` | URS-BB-521 / FRS-BB-633 |
| TEST-BB-500 | U | `SupervisorQueueKindQueryTests.KindFromQuery_MatchesAKnownKind_AnyCase` | URS-BB-337 / FRS-BB-634 |
| TEST-BB-501 | U | `LookupRecordTypeTests.EveryLookupKind_MapsToTheAuditEntityType`; `AuditTrailLinkTests.UnitAuditLink_MatchesTheAuditPageQueryNames` (unit, patient timeline, specimen history) | URS-BB-526 / FRS-BB-635 |
| TEST-BB-502 | U, I | `DuplicateTestOrderRuleTests.NamesEachRepeatedTest_AndItsOpenOrders`; `Phase10PatientWorkspaceTests.CreateOrder_WarnsWhenTheSameTestIsAlreadyOpen`; `Phase10PatientWorkspaceTests.UpdateOrder_WarnsWhenAnAddedTestIsAlreadyOpenElsewhere` | URS-BB-527 / FRS-BB-636 |
| TEST-BB-503 | U | `CurrentVisitTests.Picks_TheLatestOpenVisit_AndCountsTheOthers`; `CurrentVisitTests.Describe_UsesOnlyWhatIsRecorded` | URS-BB-528 / FRS-BB-637 |
| TEST-BB-504 | I | `UniversalLookupTests.VisitNumber_OpensThatVisitsOrders_AndSaysItIsOpen`; `UniversalLookupTests.DischargedVisit_SaysSo_AndAMergedVisitOpensTheSurvivor`; `UniversalLookupTests.AccountAndOtherIdentifiers_FindThePatient_ButNamesStayPartial`; `UniversalLookupTests.OrderNumber_OpensThePatientsOrders` | URS-BB-529 / FRS-BB-638 |
| TEST-BB-505 | U, I | `CurrentVisitTests.StoredVisits_PickTheSameVisit_AndSayWhereThePatientIs`; `PatientListFlagsTests.PatientList_ShowsWhereThePatientIs_FromTheCurrentOpenVisit`; `UniversalLookupTests.PatientHit_SaysWhereThePatientIsNow` | URS-BB-530 / FRS-BB-639 |
| TEST-BB-506 | U, I | `PatientPickerLabelTests.PickerLabel_SaysWhereThePatientIs`; `PatientListFlagsTests.PatientList_ShowsWhereThePatientIs_FromTheCurrentOpenVisit` | URS-BB-531 / FRS-BB-640 |
| TEST-BB-507 | U | `DashboardHomeTests.LowStock_NamesTheShortfalls_AndNeedsAttention` | URS-BB-532 / FRS-BB-641 |
| TEST-BB-508 | U, I | `ShiftHandoffSummaryTests.Summary_NamesProductsBelowMinimumStock`; `ShiftHandoffServiceTests.Create_CountsProductsBelowMinimumStock` | URS-BB-533 / FRS-BB-642 |
| TEST-BB-509 | U, I | `SupplierOrderTests.SubmittedOrders_CountAsOnOrder_SoAShortageIsNotOrderedTwice`; `MinimumStockRuleTests.StillToOrder_IsTheShortfallLessWhatIsOnOrder`; `SeederTests.Seed_PopulatesReferenceAndDemoData_AndIsIdempotent` | URS-BB-534 / FRS-BB-643 |
| TEST-BB-510 | U, I | `SupplierOrderRuleTests.Arrival_IsDueAfterTheWindow_AndOverdueOnlyWhileSubmitted`; `SupplierOrderTests.SubmittedOrder_PastItsArrivalWindow_IsOverdue` | URS-BB-535 / FRS-BB-644 |
| TEST-BB-511 | U, I | `AlertRuleTests.Changed_ListsAlertsThatNowReadDifferently`; `AlertWorkflowTests.ShortageAlert_FollowsWhatIsOnOrder_WithoutRaisingAgain` | URS-BB-536 / FRS-BB-645 |
| TEST-BB-512 | U, I | `AlertRuleTests.RaisesAgain_OnlyWhenAnAcknowledgedAlertBecomesMoreSevere`; `AlertWorkflowTests.AcknowledgedShortage_IsRaisedAgain_WhenItsOrderIsLate` | URS-BB-537 / FRS-BB-646 |
| TEST-BB-513 | U, I | `SpecimenCollectorRuleTests.Accept_NeedsTheCollector_OnlyWhenRequired`; `SpecimenCollectorTests.Required_AcceptIsRefusedUntilTheCollectorIsRecorded`; `SpecimenCollectorTests.NotRequired_ByDefault_ATubeWithoutACollectorIsAccepted` | URS-BB-538 / FRS-BB-647 |
| TEST-BB-514 | I | `SpecimenVisitLinkTests.OneOpenVisit_IsTheTubesVisit_AndANamedVisitIsUsed`; `SpecimenVisitLinkTests.TwoOpenVisits_NoneIsGuessed`; `SpecimenVisitLinkTests.AnotherPatientsVisit_OrACancelledOne_IsRefused` | URS-BB-539 / FRS-BB-648 |
| TEST-BB-515 | U | `CurrentVisitTests.NewTube_StartsOnTheOnlyOpenVisit_AndListsChoicesOpenFirst` | URS-BB-540 / FRS-BB-649 |
| TEST-BB-516 | U | `NumericResultRuleTests.Flags_FollowTheRanges_AtEachBoundary`; `NumericResultRuleTests.DecimalsReportableRangeAndFormat_RefuseEntry`; `NumericResultRuleTests.NoLimits_AcceptsAnyNumber_WithoutAFlag` | URS-BB-542 / FRS-BB-651 |
| TEST-BB-517 | U | `TiterRuleTests.Dilutions_DoubleFromStartToEnd_AndBadSeriesAreRejected`; `TiterRuleTests.Endpoint_IsTheHighestDilutionAtTheEndpointGrade_WithScore`; `TiterRuleTests.NoReaction_IsBelowTheFirstDilution`; `TiterRuleTests.MissingDilutions_BeforeTheFirstNegative_AreRefused_AndUnknownGradesToo`; `TiterRuleTests.AReactionAfterANegative_IsKept_AndWarns`; `TiterRuleTests.Change_IsCountedInDilutionSteps`; `TiterRuleTests.Value_RoundTripsThroughJson` | URS-BB-543, URS-BB-544 / FRS-BB-652, FRS-BB-653 |
| TEST-BB-518 | U | `TestDefinitionNumericTiterValidatorTests.WellFormedNumericAndTiter_Pass`; `TestDefinitionNumericTiterValidatorTests.BadNumericLimits_AreRefused`; `TestDefinitionNumericTiterValidatorTests.BadTiterSetup_IsRefused` | URS-BB-541, URS-BB-543 / FRS-BB-650 |
| TEST-BB-519 | I | `NumericTiterResultTests.Numeric_IsChecked_Flagged_AndSentWithUnitsAndFlag`; `NumericTiterResultTests.Titer_IsStoredWithEndpointAndScore_AndACorrectionRecomputes`; `NumericTiterResultTests.History_TrendsTitersOfTheSameTest_OldestFirst` | URS-BB-542–544 / FRS-BB-651–653 |
| TEST-BB-520 | I | `SeederTests.Seed_AddsExampleTestsAsValidDrafts_AndTheTiterDemo` | URS-BB-545 / FRS-BB-654 |
| TEST-BB-521 | I | `AdminConfigTests.NumericAndTiterSettings_RoundTrip_AndOnlyTheMatchingPartIsKept` | URS-BB-541 / FRS-BB-650 |
| TEST-BB-522 | I | `NumericTiterResultTests.QueuedNumericResult_CarriesTheReferenceRange` | URS-BB-546 / FRS-BB-655 |
| TEST-BB-523 | U, I | `LoincCodeRuleTests.Code_NeedsDigitsHyphenAndCheckDigit`; `LoincCodeRuleTests.Definition_WithAMalformedCode_IsRefused`; `NumericTiterResultTests.QueuedNumericResult_CarriesTheReferenceRange` | URS-BB-547 / FRS-BB-656 |
| TEST-BB-524 | U | `InterfaceTranslatorScopeTests.InterfaceRows_OverrideGlobalRows_AndOtherInterfacesAreIgnored`; `InterfaceTranslatorScopeTests.TestCodes_FallBackToTheProcedureCode_AndASpecificRowWins`; `InterfaceTranslatorScopeTests.Inbound_AGrouperWinsOverATestForTheSameExternalCode`; `InterfaceTranslatorScopeTests.Misses_AreRecordedOnlyForFieldsWithTranslations_Once` | URS-BB-548 / FRS-BB-657 |
| TEST-BB-525 | I | `InterfaceTranslationScopeTests.GlobalAndInterfaceRows_AreSavedApart_WithAReason_AndCheckShowsTheSource`; `InterfaceTranslationScopeTests.LocalValues_MustBeOnesTheLisHas`; `InterfaceTranslationScopeTests.UnmappedValues_AreCounted_ResolvedByATranslation_OrDismissedWithAReason` | URS-BB-548 / FRS-BB-657 / FRS-BB-661 |
| TEST-BB-526 | I | `InterfaceTestCodeTranslationTests.ServiceCode_PrefersTheGroupersTranslation_ThenTheTests`; `InterfaceTestCodeTranslationTests.InboundGrouperCode_OrdersItsTests_AndTheResultGoesOutUnderIt`; `InterfaceTestCodeTranslationTests.UnknownOrderCode_GoesToTheErrorQueue_AndTheUnmappedList` | URS-BB-549 / FRS-BB-659 |
| TEST-BB-527 | U, I | `Hl7DemographicTranslationTests.Adt_ReadsRaceEthnicityAndPatientClass_ThroughTheTranslations`; `Hl7DemographicTranslationTests.Adt_UntranslatedValues_AreListed_AndNotStored`; `Hl7DemographicTranslationTests.Outbound_SendsTranslatedRaceEthnicity_FlagAndPatientClass`; `InterfaceTestCodeTranslationTests.Adt_StoresRaceEthnicityAndVisitType_AndASparseUpdateKeepsThem` | URS-BB-550 / FRS-BB-660 |
| TEST-BB-528 | A, I | `SeederTests.Seed_AddsStarterTranslations_OncePerField_AndTheTranslationDemo`; `DashboardQueueCatalogTests.UnmappedValuesCard_FollowsTheInterfaceAdminPermission` | URS-BB-548 / FRS-BB-658 / FRS-BB-661 |
| TEST-BB-529 | U | `InterfaceTranslationImportTests.SpreadsheetPaste_WithAHeader_ReadsEachRow_AndBlankDirectionIsBoth`; `InterfaceTranslationImportTests.Csv_HandlesQuotes_AndTwoColumnLines`; `InterfaceTranslationImportTests.BadLines_AreNamedAndSkipped_AndRepeatsCountedOnce`; `InterfaceTranslationImportTests.Export_ReadsBackUnchanged_IncludingAFormulaGuardedCode`; `InterfaceTranslationImportTests.Empty_HasNothing` | URS-BB-551 / FRS-BB-662 |
| TEST-BB-530 | I | `InstrumentInterfaceTests.UnknownAssay_IsNotPosted_IsListed_AndPostsOnReplayAfterATranslation`; `InstrumentInterfaceTests.NotOrderedTest_AndUnknownAnalyte_AreNotPosted` | URS-BB-553 / FRS-BB-665 |
| TEST-BB-531 | I | `InstrumentInterfaceTests.GroupInterpretation_IsTranslated_WithoutTheOldRule` | URS-BB-552 / FRS-BB-665 |
| TEST-BB-532 | I | `InstrumentInterfaceTests.ErrorCodes_HoldOrWarn` | URS-BB-554 / FRS-BB-666 |
| TEST-BB-533 | I | `InstrumentInterfaceTests.Query_ForATestWithNoInstrumentCode_LeavesItOut_AndListsIt`; `AstmParserTests.OrderBuilder_IncludesDonorCommentForCrossmatch` | URS-BB-553 / FRS-BB-665 |
| TEST-BB-534 | I | `InstrumentInterfaceTests.Admin_RefusesUnknownLocalValues_AndBadErrorActions` | URS-BB-552 / FRS-BB-663 |
| TEST-BB-535 | U | `InstrumentValueTranslatorTests.ARowForTheTest_WinsOverARowForEveryTest`; `InstrumentValueTranslatorTests.OrderTestCodes_GoOut_AndInboundRowsDoNot`; `InstrumentValueTranslatorTests.ErrorCodes_MapToActions_AndAnUnknownCodeHolds_AndIsListedOnce`; `InstrumentValueTranslatorTests.Validation_NamesBadRows`; `InstrumentValueTranslatorTests.InstrumentRows_ImportWithAnOptionalTestLimit`; `InstrumentInterfaceTests.Translator_UsesOrderWhenMultipleTestsShareInstrumentCode` | URS-BB-552 / FRS-BB-663 / FRS-BB-666 |
| TEST-BB-536 | I | `SeederTests.Upgrade_CopiesTheOldMap_AndTurnsOffOnlyUnchangedTextRules`; `SeederTests.Seed_GivesTheEchoTranslations_InsteadOfTextRules` | URS-BB-552 / FRS-BB-663 / FRS-BB-664 |
| TEST-BB-537 | U | `InstrumentMessageFollowUpRuleTests.Release_NeedsAHeldOpenFailure_AndAReason` | URS-BB-555 / FRS-BB-667 |
| TEST-BB-538 | I | `InstrumentInterfaceTests.HeldResult_IsReleasedWithAReason_AndOtherFailuresAreNot` | URS-BB-555 / FRS-BB-667 |
| TEST-BB-539 | U, I | `InstrumentValueTranslatorTests.ErrorCodes_AreDescribedFromTheTable`; `InstrumentValueTranslatorTests.ErrorCodeTable_ExportsAndImportsWithMeanings`; `InstrumentInterfaceTests.ErrorCodes_HoldOrWarn`; `SeederTests.Seed_GivesTheEchoTranslations_InsteadOfTextRules` | URS-BB-554 / FRS-BB-668 |
| TEST-BB-540 | U | `DashboardQueueCatalogTests.InstrumentFailuresCard_NamesHeldResults`; `DashboardQueueCatalogTests.InterfaceCards_FollowTheInterfacePermissions` | URS-BB-556 / FRS-BB-669 |
| TEST-BB-541 | U | `ReagentLotUseRuleTests.TestCodes_AreParsedAndNormalized`; `ReagentLotUseRuleTests.LotsInUse_AreOpenUnexpiredLotsOfActiveReagentsForTheTest` | URS-BB-557 / FRS-BB-670 |
| TEST-BB-542 | I | `ReagentLotTraceabilityTests.ManualResult_RecordsOpenLots_AndTheLotLookbackFindsIt`; `ReagentLotTraceabilityTests.ReagentTests_MustBeKnownTests_AndAreStoredTidy` | URS-BB-557 / FRS-BB-670 |
| TEST-BB-543 | I | `SeederTests.Seed_AddsDemoReagentLots_AndRecordsRecentManualResults_Once` | URS-BB-557 / FRS-BB-670 |
| TEST-BB-544 | U, I | `ReagentLotUseRuleTests.EntryWarnings_NameMissingLotsAndQc`; `ReagentLotTraceabilityTests.ManualResult_RecordsOpenLots_AndTheLotLookbackFindsIt` | URS-BB-558 / FRS-BB-671 |
| TEST-BB-545 | I | `ReagentLotTraceabilityTests.WorklistLine_ShowsTheLotsOfItsResult` | URS-BB-558 / FRS-BB-672 |
| TEST-BB-546 | U, I | `ReagentLotUseRuleTests.ReviewSince_IsTheLastPassBeforeTheLatestFailure`; `AlertWorkflowTests.FailedQc_NamesTheResultsToReview_AndTheAlertOpensThem` | URS-BB-559 / FRS-BB-673 |
| TEST-BB-547 | U, I | `ReagentLotUseRuleTests.Review_NeedsAResultToReview_AndANote`; `AlertWorkflowTests.FailedQc_NamesTheResultsToReview_AndTheAlertOpensThem` | URS-BB-560 / FRS-BB-674 |
| TEST-BB-548 | I | `FhirReadServiceTests.VerifiedResults_AreObservations_WithLoincAndQuantity` | URS-BB-561 / FRS-BB-675 |
| TEST-BB-549 | U | `AcceptedSpecimenTypesTests.List_IsParsedNormalizedAndDescribed`; `AcceptedSpecimenTypesTests.Accepts_AnyListedType`; `AcceptedSpecimenTypesTests.ResultEntry_AcceptsAnyListedType_AndNamesThemWhenRefused`; `AcceptedSpecimenTypesTests.Validator_RefusesAListedTypeMissingFromTheCatalog` | URS-BB-562 / FRS-BB-676 |
| TEST-BB-550 | U | `AcceptedSpecimenTypesTests.OrderNote_NamesAcceptedTypes_AndWhetherOneTubeSuitsAll` | URS-BB-562 / FRS-BB-677 |
| TEST-BB-551 | I | `FhirReadServiceTests.OrderReport_IsPartialThenFinalThenCorrected` | URS-BB-563 / FRS-BB-678 |
| TEST-BB-552 | I | `FhirReadServiceTests.Specimens_CarryTheirStateAndExpiry_AndResultsPointAtThem`; `FhirReadServiceTests.OrderReport_IsPartialThenFinalThenCorrected` | URS-BB-564 / FRS-BB-679 |
| TEST-BB-553 | I | `ShiftHandoffServiceTests.Create_CountsInstrumentFailuresAndFailedReagentLots` | URS-BB-565 / FRS-BB-680 |
| TEST-BB-554 | I | `ShiftHandoffServiceTests.Create_CountsHl7ErrorsAndUnmappedInterfaceValues` | URS-BB-565 / FRS-BB-681 |
| TEST-BB-555 | I | `ShiftHandoffServiceTests.Preview_MatchesTheRecordedCounts_AndSavesNothing` | URS-BB-566 / FRS-BB-682 |
| TEST-BB-556 | U | `ShiftHandoffItemsTests.Items_AreTheNonEmptyQueues_UrgentFirst_LinkedToTheirBoards`; `ShiftHandoffItemsTests.Items_AreEmpty_WhenNothingIsOpen`; `ShiftHandoffItemsTests.RetrospectiveCrossmatch_IsUrgentOnlyWhenOverdue` | URS-BB-567 / FRS-BB-683 |
| TEST-BB-557 | U | `DashboardQueueCatalogTests.HandoffNote_NamesTheUrgentItemsOfTheOpenHandoff` | URS-BB-567 / FRS-BB-684 |
| TEST-BB-558 | U | `CompetitorGapRuleTests.Worklist_FailedOnlyWhileLatest_AndExpiredLotsFlagged`; `ReagentLotUseRuleTests.EntryWarning_NamesAnExpiredOpenLot`; `DashboardQueueCatalogTests.ReagentQc_*` (expired note) | URS-BB-568 / FRS-BB-685 |
| TEST-BB-559 | U, I | `ReagentLotRuleTests.Receive_RefusesAnExpiredLot_AndANumberInUse`; `ReagentLotRuleTests.OpenAndQc_RefuseExpiredOrClosedLots`; `ReagentLotRuleTests.ExpiryText_CountsDaysLeft_AndFlagsExpiringSoon`; `CompetitorGapWorkflowTests.ReagentLot_Lifecycle_RefusesExpiredAndDuplicateLots_AndAuditsOpenAndClose` | URS-BB-569 / FRS-BB-686 |
| TEST-BB-560 | U, I | `ReagentLotRuleTests.Worklist_AsksToReplaceAnOpenLotNearExpiry_OnlyWhenNoLaterLotIsOnHand`; `DashboardQueueCatalogTests.ReagentQc_*` (lots to replace); `CompetitorGapWorkflowTests.ReagentLot_NearExpiryWithNoNextLot_AsksToReceiveOne_UntilANextLotIsReceived` | URS-BB-570 / FRS-BB-687 |
| TEST-BB-561 | U | `SpecimenAccessionWaitingTests.Waiting_IsOpenTestOrdersWithoutASpecimen`; `SpecimenAccessionWaitingTests.AccessionType_StartsOnATypeTheWaitingOrdersAccept` | URS-BB-571 / FRS-BB-688 |
| TEST-BB-562 | U | `SpecimenAccessionWaitingTests.LinkableOnAccession_IsTestOrdersOnTheVisitThatAcceptTheType` (link validation and audit: existing `OrderService.LinkSpecimenAsync` tests) | URS-BB-572 / FRS-BB-689 |
| TEST-BB-563 | U | `SpecimenAccessionWaitingTests.AcceptPrompt_NamesTheOrders_AndReportsTheLinks` (order selection as in TEST-BB-562, link validation and audit by the existing `OrderService.LinkSpecimenAsync` tests) | URS-BB-573 / FRS-BB-690 |
| TEST-BB-564 | U, I | `ModificationDeviceRuleTests.Irradiation_RefusesAnUnconfirmedIndicator_EvenWithThePolicyOff`; `ModificationDeviceRuleTests.Irradiation_UnderThePolicy_NeedsTheIrradiatorAndAConfirmedIndicator`; `ModificationDeviceRuleTests.OtherModifications_RecordADeviceWithoutChecks`; `BloodProductModificationServiceTests.Irradiation_RecordsTheIrradiatorAndIndicator_AndRefusesWhatThePolicyRequires` | URS-BB-574 / FRS-BB-691 |
| TEST-BB-565 | U, I | `ThawedExpirationRuleTests.Expiration_IsTheShelfLifeAfterThaw_CappedAtTheFrozenExpiration`; `ThawedExpirationRuleTests.ShelfLife_IsBounded_AndDescribed`; `AutoThawServiceTests.Thaw_UsesTheCodesShelfLife_AndShelfLifeChangesNeedAReason`; `AutoThawServiceTests.Thaw_NeverExtendsPastTheFrozenExpiration` | URS-BB-575 / FRS-BB-692 |
| TEST-BB-566 | U, I | `ReflexNoteTests.NewReflexNote_NamesOnlyReflexLinesThatJustAppeared`; `ReflexNoteTests.ReflexLabel_IsTheTriggerTestAndValue`; `ReflexRulesTests.VerifyPositiveAbsc_AddsAbidLine_AndShowsOnWorklist` | URS-BB-576 / FRS-BB-693 |
| TEST-BB-567 | U, I | `ReflexTriggerChangeRuleTests.StandingTrigger_HasNoNotice`; `ReflexTriggerChangeRuleTests.CorrectedTrigger_NamesTheNewValue`; `ReflexTriggerChangeRuleTests.InvalidatedTrigger_SaysSo`; `ReflexRulesTests.CorrectingTheTrigger_FlagsTheReflexTest_WithoutCancellingIt` | URS-BB-577 / FRS-BB-694 |
| TEST-BB-568 | U, I | `Hl7PatientIdentifierTests.Mrn_IsTheMrTypedRepetition_EvenWhenItIsNotFirst`; `Hl7PatientIdentifierTests.Mrn_WithoutATypedRepetition_IsTheFirst_AsBefore`; `Hl7PatientIdentifierTests.CustomMrnPath_IsReadAsConfigured`; `Phase5Hl7Tests.InboundAdt_TakesTheMrRepetition_AndKeepsTheOthersAsExternalIdentifiers` | URS-BB-578 / FRS-BB-695 |
| TEST-BB-569 | I | `PatientServiceTests.PossibleDuplicatePairs_IncludeChartsSharingAnExternalIdentifier`; `PatientServiceTests.PossibleDuplicatePairs_ListActiveMatches_OlderFirst` (reason); `Phase5Hl7Tests.InboundAdt_TakesTheMrRepetition_AndKeepsTheOthersAsExternalIdentifiers` (second chart with the same enterprise id) | URS-BB-579 / FRS-BB-696 |
| TEST-BB-570 | U, I | `ExternalIdentifierAuthorityTests.AlsoOnMark_ReadsBackTheIssuerAndTheOtherChart`; `ExternalIdentifierAuthorityTests.SameIssuer_IgnoresTheMark`; `PatientMergeServiceTests.Merge_OfChartsSharingAnExternalId_KeepsOneCopyOnTheSurvivor` | URS-BB-580 / FRS-BB-697 |
| TEST-BB-571 | U | `DashboardQueueCatalogTests.PossibleDuplicatesCard_ForMergers_NamesSharedIdentifierPairs` | URS-BB-581 / FRS-BB-698 |
| TEST-BB-572 | U, I | `PossibleDuplicateDismissalTests.StillDismissed_OnlyWhileNoNewReasonAppears`; `PatientServiceTests.DismissPossibleDuplicate_HidesThePair_UntilNewEvidenceLinksThem` | URS-BB-582 / FRS-BB-699 |
| TEST-BB-573 | U, I | `RhigEvaluationRuleTests.Facts_StateWhatIsOnFile`; `RhigEvaluationRuleTests.Complete_NeedsTheDecisionRecorded`; `RhigEvaluationRuleTests.Complete_Passes_WhenTheDecisionIsRecorded`; `RhigEvaluationServiceTests.Evaluation_IsRecorded_Completed_AndThenFixed` | URS-BB-583 / FRS-BB-700 |
| TEST-BB-574 | U, I | `DashboardQueueCatalogTests.OpenRhigCard_ForRecordersAndVerifiers_CountsThoseReadyToComplete`; `RhigEvaluationServiceTests.Evaluation_IsRecorded_Completed_AndThenFixed` (queue) | URS-BB-584 / FRS-BB-701 |
| TEST-BB-575 | U, I | `RhigGivenRuleTests.Given_IsRefused_UntilTheEvaluationAndEntriesAllowIt`; `RhigGivenRuleTests.Difference_IsNotedOnly_WhenTheVialsDiffer`; `DashboardQueueCatalogTests.OpenRhigCard_ForRecordersAndVerifiers_CountsThoseReadyToComplete` (to give); `RhigEvaluationServiceTests.Evaluation_IsRecorded_Completed_AndThenFixed` (given) | URS-BB-585 / FRS-BB-702 |
| TEST-BB-576 | I | `RhigEvaluationServiceTests.Evaluation_IsRecorded_Completed_AndThenFixed` (lot trace and timeline) | URS-BB-586 / FRS-BB-703 |
| TEST-BB-577 | U, I | `ShiftHandoffItemsTests.RhigEvaluations_AreAHandoffItem_WithThoseToGive`; `ShiftHandoffServiceTests.Create_CountsRhigEvaluationsStillNeedingWork` | URS-BB-587 / FRS-BB-704 |
| TEST-BB-578 | I | `DemoRhigSeedTests.RhigDemo_IsConsistent_AndAddedOnce` | URS-BB-583 / FRS-BB-700 (demo data) |
| TEST-BB-579 | I | `RhigEvaluationServiceTests.Evaluation_IsRecorded_Completed_AndThenFixed` (lookup); `UniversalLookupTests.UnknownInput_SaysNothingMatches`; `LookupRecordTypeTests.EveryLookupKind_MapsToTheAuditEntityType`; `DeviationRecordTypesTests.EveryLookupKind_MapsToARecordType` | URS-BB-588 / FRS-BB-705 |
| TEST-BB-580 | U, I | `RhigGivenRuleTests.OutstandingLine_SaysWhatIsLeft`; `DowntimePatientSummaryTests.Summary_CarriesRhigStillNeedingWork` | URS-BB-589 / FRS-BB-706 |
| TEST-BB-581 | U, I | `SpecimenStorageTests.Tube_IsStoredByScan_AndAMoveKeepsWhereItWas`; `SpecimenStorageTests.Rule_BoundsThePlace` | URS-BB-590 / FRS-BB-707 |
| TEST-BB-582 | I | `SpecimenStorageTests.Tube_IsStoredByScan_AndAMoveKeepsWhereItWas` (lookup); `SpecimenStorageTests.Demo_ReactionTube_IsStoredWithItsHistory` | URS-BB-591 / FRS-BB-708 |
| TEST-BB-583 | I | `SpecimenStorageTests.Tube_IsStoredByScan_AndAMoveKeepsWhereItWas` (tubes in a place) | URS-BB-592 / FRS-BB-709 |
| TEST-BB-584 | U, I | `SpecimenStorageTests.Places_MatchIgnoringCaseSpacesAndPunctuation`; `SpecimenStorageTests.Tube_IsStoredByScan_AndAMoveKeepsWhereItWas` (spelling) | URS-BB-593 / FRS-BB-710 |
| TEST-BB-585 | I | `RhigEvaluationServiceTests.Evaluation_IsRecorded_Completed_AndThenFixed` (supervisor queue) | URS-BB-594 / FRS-BB-711 |
| TEST-BB-586 | U | `TubeFinishedTests.TubeFinished_OnlyWhenNoLineIsLeft_AndTheTubeIsNotStored` | URS-BB-595 / FRS-BB-712 |
| TEST-BB-587 | U | `SpecimenDiscardRuleTests.Evaluate_KeepsANeededTube_AndAsksForAReasonWhenEarly`, `SpecimenDiscardRuleTests.KeepUntil_IsExpirationPlusRetentionDays_OrNotSet` | URS-BB-596 / FRS-BB-713 |
| TEST-BB-588 | I | `SpecimenDiscardTests.Tube_IsDiscardedWhenDue_OrEarlyWithAReason_AndKeptWhileStillNeeded` | URS-BB-596 / FRS-BB-713 |
| TEST-BB-589 | U | `DashboardHomeTests.TubesDueForDiscard_IsForTubeStorers_OnTheBench_AndRoutine` | URS-BB-597 / FRS-BB-714 |
| TEST-BB-590 | U | `UnidentifiedPatientRuleTests.TemporaryIdentity_CarriesTheDateAndNumber`, `UnidentifiedPatientRuleTests.Evaluate_RequiresSexAndAge_AndIdentifyNeedsADifferentIdentifiedChart` | URS-BB-598 / FRS-BB-715 |
| TEST-BB-591 | I | `UnidentifiedPatientTests.Unidentified_IsRegisteredInOneStep_AndMergedOnceIdentified` | URS-BB-598 / FRS-BB-715 |
| TEST-BB-592 | U | `UnidentifiedPatientRuleTests.IssueTypeFor_UnidentifiedPatient_IsEmergencyUnlessMtp` | URS-BB-599 / FRS-BB-716 |
| TEST-BB-593 | I | `UnidentifiedPatientTests.Demo_HasOneUnidentifiedPatient` | URS-BB-599 / FRS-BB-716 |
| TEST-BB-594 | U | `DashboardDueCountTests.ReleaseCandidates_LapsedOrExpiredCrossmatchAndSpecimen_NotRequested` | URS-BB-600 / FRS-BB-717 |
| TEST-BB-595 | I | `Phase4IssuingTests.ReleaseBatch_ReleasesEach_AndReportsThoseItCannot` | URS-BB-600 / FRS-BB-717 |
| TEST-BB-596 | U | `ShipOutRuleTests.Evaluate_NeedsAFacility_AndAnUnreservedUnexpiredUnitInStock` | URS-BB-601 / FRS-BB-718 |
| TEST-BB-597 | I | `InventoryServiceTests.ShipOutByScan_ShipsAnUnreservedUnit_AndKeepsTheFacility` | URS-BB-601 / FRS-BB-718 |
| TEST-BB-598 | I | `ComplianceWorkflowTests.RecallByDin_ShippedUnit_NotifiesTheReceivingFacility` | URS-BB-601 / FRS-BB-718 |
| TEST-BB-599 | U | `ShipOutRuleTests.ShipmentKey_FacilityAndReference_OrTheDay` | URS-BB-602 / FRS-BB-719 |
| TEST-BB-600 | I | `InventoryServiceTests.Shipments_AreGroupedByFacilityAndReference_AndFacilitiesOfferedOnce` | URS-BB-602 / FRS-BB-719 |
| TEST-BB-601 | I | `ShipOutDemoTests.Demo_HasOneShipmentOfTwoUnits` | URS-BB-602 / FRS-BB-719 |
| TEST-BB-602 | U | `OutsideAntibodyReportRuleTests.Evaluate_And_SourceLabel` | URS-BB-603 / FRS-BB-720 |
| TEST-BB-603 | I | `Phase3ServicesTests.OutsideAntibody_KeepsTheReportingFacilityAndDate` | URS-BB-603 / FRS-BB-720 |
| TEST-BB-604 | I | `DowntimePatientSummaryTests.AntibodyCard_MarksOutsideReports` | URS-BB-603 / FRS-BB-720 |
| TEST-BB-605 | U | `MotherInfantLinkRuleTests.Evaluate_RefusesWhatCannotBeTheMother` | URS-BB-604 / FRS-BB-721 |
| TEST-BB-606 | I | `MotherInfantTests.Infant_IsLinkedToTheMother_AndTheLinkFollowsAMerge` | URS-BB-604 / FRS-BB-721 |
| TEST-BB-607 | I | `MotherInfantTests.Demo_NewbornIsLinkedToTheRhigMother` | URS-BB-604 / FRS-BB-721 |
| TEST-BB-608 | U | `MotherInfantLinkRuleTests.OfferLink_AndSuggestInfantRh` | URS-BB-605 / FRS-BB-722 |
| TEST-BB-609 | I | `MotherInfantTests.Infant_IsLinkedToTheMother_AndTheLinkFollowsAMerge` (current Rh) | URS-BB-605 / FRS-BB-722 |
| TEST-BB-610 | U | `Hl7MapperTests.AdtMapper_ReadsTheMothersIdentifier` | URS-BB-606 / FRS-BB-723 |
| TEST-BB-611 | I | `Phase5Hl7Tests.InboundAdt_Pid21_LinksTheNewbornToTheMother` | URS-BB-606 / FRS-BB-723 |
| TEST-BB-612 | I | `UniversalLookupTests.ShipmentReference_FindsTheShipment` | URS-BB-607 / FRS-BB-724 |
| TEST-BB-613 | I | `PatientTimelineTests.OutsideAntibody_SaysWhereItWasReported` | URS-BB-607 / FRS-BB-724 |
| TEST-BB-614 | I | `UniversalLookupTests.RecentPatients_AreTheUsersOwnLatestChartOpenings` | URS-BB-608 / FRS-BB-725 |
| TEST-BB-615 | U | `ShiftHandoffItemsTests.UnidentifiedPatientsAndTubesDue_AreHandoffItems` | URS-BB-609 / FRS-BB-726 |
| TEST-BB-616 | I | `ShiftHandoffServiceTests.Create_CountsUnidentifiedPatientsNotYetMerged` | URS-BB-609 / FRS-BB-726 |
| TEST-BB-617 | U | `IssuedUnderEarlierIdentityRuleTests.Applies_AndWarning` | URS-BB-610 / FRS-BB-727 |
| TEST-BB-618 | I | `UnidentifiedPatientTests.Unidentified_IsRegisteredInOneStep_AndMergedOnceIdentified` (units still out) | URS-BB-610 / FRS-BB-727 |
| TEST-BB-619 | U | `IssuedUnderEarlierIdentityRuleTests.EarlierMrn_AndBedsideNotice` | URS-BB-611 / FRS-BB-728 |
| TEST-BB-620 | I | `Phase4IssuingTests.IssuedList_NamesAnEarlierMrn_WhenTheChartChangedSinceIssue` | URS-BB-611 / FRS-BB-728 |
| TEST-BB-621 | U | `BloodOrderPreparationRuleTests.Remaining_AndNextStep` | URS-BB-612 / FRS-BB-729 |
| TEST-BB-622 | I | `BloodOrderWorklistTests.OrdersToPrepare_AreListedWithWhatIsStillNeeded` | URS-BB-612 / FRS-BB-729 |
| TEST-BB-623 | U | `DashboardHomeTests.BloodOrders_IsForAllocators_WithRushAndSpecimenNotes` | URS-BB-612 / FRS-BB-729 |
| TEST-BB-624 | I | `BloodOrderWorklistTests.Demo_HasAStatOrderToPrepare` | URS-BB-612 / FRS-BB-729 |
| TEST-BB-625 | U | `BloodOrderPreparationRuleTests.NextStepHref_ReserveFormOrSpecimens` | URS-BB-613 / FRS-BB-730 |
| TEST-BB-626 | I | `BloodOrderWorklistTests.OrdersToPrepare_AreListedWithWhatIsStillNeeded` (next-step link) | URS-BB-613 / FRS-BB-730 |
| TEST-BB-627 | U | `BloodOrderPreparationRuleTests.TypeAndScreenPending_FinishesItFirst` | URS-BB-613 / FRS-BB-730 |
| TEST-BB-628 | I | `BloodOrderWorklistTests.OrdersToPrepare_AreListedWithWhatIsStillNeeded` (type and screen pending), `BloodOrderWorklistTests.Demo_HasAStatOrderToPrepare` (reserve on ACC0001) | URS-BB-613 / FRS-BB-730 |
| TEST-BB-629 | U | `OrderNeededByRuleTests.Evaluate_AndPassed` | URS-BB-614 / FRS-BB-731 |
| TEST-BB-630 | U | `Hl7MapperTests.OrmMapper_ReadsTheNeededByTime` | URS-BB-614 / FRS-BB-731 |
| TEST-BB-631 | I | `NumericTiterResultTests.Numeric_IsChecked_Flagged_AndSentWithUnitsAndFlag` (setup: needed-by kept, earlier refused) | URS-BB-614 / FRS-BB-731 |
| TEST-BB-632 | I | `BloodOrderWorklistTests.OrdersToPrepare_AreListedWithWhatIsStillNeeded` (needed-by) | URS-BB-614 / FRS-BB-731 |
| TEST-BB-633 | I | `NumericTiterResultTests.NeededBy_IsChangedOrCleared_WithTheEarlierTimeKept` | URS-BB-615 / FRS-BB-732 |
| TEST-BB-634 | U | `ShiftHandoffItemsTests.BloodOrdersToPrepare_AreAHandoffItem_UrgentWhenPastNeededBy` | URS-BB-616 / FRS-BB-733 |
| TEST-BB-635 | I | `BloodOrderWorklistTests.Handoff_CountsBloodOrdersToPrepare` | URS-BB-616 / FRS-BB-733 |
| TEST-BB-636 | U | `BloodOrderPreparationRuleTests.DowntimeLine_SaysWhatAndByWhen` | URS-BB-617 / FRS-BB-734 |
| TEST-BB-637 | I | `BloodOrderWorklistTests.DowntimeSheet_ListsBloodOrdersToPrepare` | URS-BB-617 / FRS-BB-734 |
| TEST-BB-638 | U | `BloodOrderPreparationRuleTests.ReserveProgress_SaysWhatIsLeft` | URS-BB-618 / FRS-BB-735 |
| TEST-BB-639 | I | `BloodOrderWorklistTests.OrdersToPrepare_AreListedWithWhatIsStillNeeded` (progress) | URS-BB-618 / FRS-BB-735 |
| TEST-BB-640 | U | `BloodOrderTurnaroundRuleTests.FirstReady_ReadyByNeededBy_AndMinutes` | URS-BB-619 / FRS-BB-736 |
| TEST-BB-641 | I | `ReportServiceTests.BloodOrderTurnaround_MinutesToFirstUnit_ByPriority` | URS-BB-619 / FRS-BB-736 |
| TEST-BB-642 | I | `OrderTimelineTests.OrderHistory_FromPlacedToTransfused` | URS-BB-620 / FRS-BB-737 |
| TEST-BB-643 | U | `OrderHistoryLinkRuleTests.HistoryToOpen_OnlyForTheOneExactMatch` | URS-BB-621 / FRS-BB-738 |
| TEST-BB-644 | I | `BloodOrderWorklistTests.OrdersToPrepare_AreListedWithWhatIsStillNeeded` (requirements) | URS-BB-622 / FRS-BB-739 |
| TEST-BB-645 | U | `SpecialRequirementDisplayTests.Display_OneWordingForEveryScreen` | URS-BB-623 / FRS-BB-740 |
| TEST-BB-646 | U | `TableLayoutTests.Tables_scroll_inside_their_card` | URS-BB-624 / FRS-BB-741 |
| TEST-BB-647 | U | `OrderNeededByRuleTests.DueSoon_OnlyWithinTheWindow_AndAhead` | URS-BB-625 / FRS-BB-742 |
| TEST-BB-648 | I | `BloodOrderWorklistTests.OrdersToPrepare_AreListedWithWhatIsStillNeeded` (needed soon) | URS-BB-625 / FRS-BB-742 |
| TEST-BB-649 | U | `ShiftHandoffItemsTests.BloodOrdersToPrepare_AreAHandoffItem_UrgentWhenPastNeededBy` (needed soon) | URS-BB-626 / FRS-BB-743 |
| TEST-BB-650 | I | `BloodOrderWorklistTests.Handoff_CountsBloodOrdersToPrepare` (needed soon) | URS-BB-626 / FRS-BB-743 |
| TEST-BB-651 | U | `DashboardDueCountTests.Requested_LeadReadyToIssue_AndAreNamedOnTheCard` (needed-by order) | URS-BB-627 / FRS-BB-744 |
| TEST-BB-652 | I | `Phase4IssuingTests.ListReadyToIssue_ShowsWhenTheOrderIsNeeded_EarliestFirst` | URS-BB-627 / FRS-BB-744 |
| TEST-BB-653 | U | `OrderNeededByRuleTests.ExpiresBeforeNeeded_AndEarliestEnd` | URS-BB-628 / FRS-BB-745 |
| TEST-BB-654 | I | `BloodOrderWorklistTests.OrdersToPrepare_AreListedWithWhatIsStillNeeded` (specimen before needed-by) | URS-BB-628 / FRS-BB-745 |
| TEST-BB-655 | I | `Phase4IssuingTests.ListReadyToIssue_ShowsWhenTheOrderIsNeeded_EarliestFirst` (crossmatch before needed-by) | URS-BB-628 / FRS-BB-745 |
| TEST-BB-656 | U | `BloodOrderPreparationRuleTests.SpecimenExpiresBeforeNeeded_CollectsANewOne` | URS-BB-629 / FRS-BB-746 |
| TEST-BB-657 | I | `BloodOrderWorklistTests.OrdersToPrepare_AreListedWithWhatIsStillNeeded` (new specimen next step) | URS-BB-629 / FRS-BB-746 |
| TEST-BB-658 | I | `BloodOrderWorklistTests.SurgeryDemo_NeedsANewSpecimen` | URS-BB-629 / FRS-BB-746 |
| TEST-BB-659 | I | `UniversalLookupTests.CoolerLabel_FindsTheCoolerInTransit` | URS-BB-630 / FRS-BB-747 |
| TEST-BB-660 | U | `BloodOrdersPageTests.SpecimenCell_SaysOneThing_WithTheNeededByWarningBeside` | URS-BB-628 / FRS-BB-745 |
| TEST-BB-661 | U | `ReadyToIssuePageTests.ReadyRows_ShowRequestNeededByAndExpiry_OnTheRightRow` | URS-BB-627 / FRS-BB-744 |
| TEST-BB-662 | U | `EveryPageRendersTests.Page_RendersWithAnEmptyApi` | URS-BB-631 / FRS-BB-748 |
| TEST-BB-663 | U | `EveryPageRendersTests.RecordPage_RendersWhenTheRecordIsNotFound` (and `RecordRoutes_CoverEveryParameterizedPage`) | URS-BB-631 / FRS-BB-748 |
| TEST-BB-664 | U | `EveryPageRendersTests.ChartTab_RendersForAPatientWithNothingOnFile` | URS-BB-631 / FRS-BB-748 |
| TEST-BB-665 | I | `NumericTiterResultTests.ChartOrders_MarkNeededByPassedOrSoon` | URS-BB-632 / FRS-BB-749 |
| TEST-BB-666 | U | `ChartOrdersTabTests.NeededBy_ReadsAsOnTheWorklists` | URS-BB-632 / FRS-BB-749 |
| TEST-BB-667 | U | `PatientSafetyBannerTests.ChartHeader_NamesAntibodiesAndRequirements` (and `ChartHeader_NoBanners_WhenNothingToWarnAbout`) | URS-BB-633 / FRS-BB-750 |
| TEST-BB-668 | U | `PatientSafetyBannerTests.RequirementsBanner_WarnsWhereUnitsArePicked` | URS-BB-633 / FRS-BB-750 |
| TEST-BB-669 | U | `ActiveAntibodiesLabelTests.OutsideReports_NameTheFacility_FoundHereReadsPlain` | URS-BB-634 / FRS-BB-751 |
| TEST-BB-670 | U | `AntibodyHistoryEntryTests.HistoryEntry_OneWordingForEveryWarning` | URS-BB-635 / FRS-BB-752 |
| TEST-BB-671 | I | `Phase4IssuingTests.ListReadyToIssue_AntibodySummary_NamesOutsideReports` | URS-BB-635 / FRS-BB-752 |
| TEST-BB-672 | U | `AntibodyWordingSourceTests.AntibodyListWording_LivesInOneRule` | URS-BB-635 / FRS-BB-752 |
| TEST-BB-673 | U | `SpecialRequirementMessageNamesTests.HardStops_NameTheRequirement_NotItsCode` | URS-BB-636 / FRS-BB-753 |
| TEST-BB-674 | U | `AntibodyWordingSourceTests.RequirementTypeCodeName_IsNotShown` | URS-BB-636 / FRS-BB-753 |
| TEST-BB-675 | U | `ChartAllocatableOrdersTests.EachOrderOncePerProduct` | URS-BB-637 / FRS-BB-754 |
| TEST-BB-676 | U | `ChartAllocatableOrdersTests.UnitsFor_TheChosenOrdersProduct_AndSaysHowMany` | URS-BB-637 / FRS-BB-754 |
| TEST-BB-677 | U | `DashboardDueCountTests.Requested_LeadReadyToIssue_AndAreNamedOnTheCard` (shared notice) | URS-BB-638 / FRS-BB-755 |
| TEST-BB-678 | U | `ReadyToIssuePageTests.SharedElectronicCrossmatchNotice_IsSaidOnce` (and `DifferingElectronicCrossmatchNotices_StayOnTheirRows`) | URS-BB-638 / FRS-BB-755 |
| TEST-BB-679 | U | `EnumTextTests.EnumText_ReadsAsWords` (and `EnumText_KeepsAcronyms`) | URS-BB-639 / FRS-BB-756 |
| TEST-BB-680 | U | `EnumTextTests.Dropdowns_DoNotShowCodeNames` | URS-BB-639 / FRS-BB-756 |
| TEST-BB-681 | U | `EnumTextTests.BadgesAndStatusCells_DoNotShowCodeNames` | URS-BB-639 / FRS-BB-756 |
| TEST-BB-682 | A | `ReactionInterpretationSuggestionTests.MissingReadings_NamesRequiredReadingsNotEntered` | URS-BB-640 / FRS-BB-757 |
| TEST-BB-683 | A | `ReactionInterpretationSuggestionTests.SuggestAboRh_NoReadingsEntered_ReturnsNull` | URS-BB-640 / FRS-BB-757 |
| TEST-BB-684 | U | `TestResultEntryPanelTests.RequiredReactions_StartBlank` | URS-BB-640 / FRS-BB-757 |
| TEST-BB-685 | U | `TestResultEntryPanelTests.Save_WithReadingsMissing_IsRefusedNamingThem` | URS-BB-640 / FRS-BB-757 |
| TEST-BB-686 | D | `CrossmatchReactionRuleTests.PositiveReactions_NamesCountedPositivesOnly` | URS-BB-641 / FRS-BB-758 |
| TEST-BB-687 | D | `CrossmatchReactionRuleTests.Evaluate_StopsCompatibleWithPositiveReactions` | URS-BB-641 / FRS-BB-758 |
| TEST-BB-688 | I | `TestWorklistTests.XmSave_CompatibleWithPositiveReaction_IsRefused` | URS-BB-641 / FRS-BB-758 |
| TEST-BB-689 | U | `TestResultEntryPanelTests.CrossmatchResult_StartsUnchosen` | URS-BB-641 / FRS-BB-758 |
| TEST-BB-690 | U | `ProductRetypeEntryPanelTests.Retype_StartsUnchosen_NotFromTheLabel` | URS-BB-642 / FRS-BB-759 |
| TEST-BB-691 | U | `ProductRetypeEntryPanelTests.Retype_WithReadingsOrTypeMissing_IsRefused` | URS-BB-642 / FRS-BB-759 |
| TEST-BB-692 | U | `TestResultEntryPanelTests.AboRhInterpretation_StartsUnchosen_AndIsRequired` | URS-BB-642 / FRS-BB-759 |
| TEST-BB-693 | A | `ReactionInterpretationSuggestionTests.SuggestCrossmatch_IgnoresUncountedCheckCells` | URS-BB-642 / FRS-BB-759 |
| TEST-BB-694 | D | `CrossmatchReactionRuleTests.CountsInInterpretation_LeavesOutCheckCells` | URS-BB-642 / FRS-BB-759 |
| TEST-BB-695 | U | `AttestationDefaultTests.Readings_do_not_start_at_a_grade` | URS-BB-642 / FRS-BB-759 |
| TEST-BB-696 | U | `DeliveryReceivePageTests.UnitType_StartsUnchosen_AndIsRequired` | URS-BB-643 / FRS-BB-760 |
| TEST-BB-697 | U | `AttestationDefaultTests.Blood_types_do_not_start_at_a_type` | URS-BB-643 / FRS-BB-760 |
| TEST-BB-698 | I | `AntibodyIdentificationWorkupTests.UnchangedReactions_KeepTheReview_AndChangesAreAudited` (and `ReactionsAfterReview_RequireReinterpretation`, now with a changed grade) | URS-BB-644 / FRS-BB-761 |
| TEST-BB-699 | I | `ElectronicCrossmatchEligibilityTests.Assess_NoCurrentScreen_IsNotEligible` | URS-BB-645 / FRS-BB-762 |
| TEST-BB-700 | I | `Phase4IssuingTests.ElectronicCrossmatch_WithoutScreenOnTheSpecimen_IsBlocked` (eXM fixtures in nine tests now seed the current screen, `ExmScreenSeed`) | URS-BB-645 / FRS-BB-762 |
| TEST-BB-701 | I | `Phase4IssuingTests.Transfusion_WithoutReactionAnswer_IsRefused` | URS-BB-646 / FRS-BB-763 |
| TEST-BB-702 | U | `AttestationDefaultTests.Reaction_questions_are_not_unticked_checkboxes` | URS-BB-646 / FRS-BB-763 |
| TEST-BB-703 | I | `Phase4IssuingTests.Transfusion_WithoutDisposition_IsRefused` | URS-BB-647 / FRS-BB-764 |
| TEST-BB-704 | I | `InventoryServiceTests.ExpireDueUnits_EndsTheReservationOnAnExpiredUnit_AndLeavesOthers` (names unit and patient) | URS-BB-648 / FRS-BB-765 |
| TEST-BB-705 | A | `UnitsExpiredAlertTests.ReservationsEnded_NameUnitsAndPatients_AndOpenBloodOrders` | URS-BB-648 / FRS-BB-765 |
| TEST-BB-706 | I | `BloodOrderWorklistTests.OrdersToPrepare_AreListedWithWhatIsStillNeeded` (expired reservation named) | URS-BB-649 / FRS-BB-766 |
| TEST-BB-707 | A | `DashboardHomeTests.BloodOrders_IsForAllocators_WithRushAndSpecimenNotes` (counts lost reservations) | URS-BB-649 / FRS-BB-766 |
| TEST-BB-708 | U | `BloodOrdersPageTests.ExpiredReservation_IsNamedOnItsRow` | URS-BB-649 / FRS-BB-766 |
| TEST-BB-709 | A | `AllocationTimelineNoteTests.Outcome_ReadsInWords` (and the order timeline test's wording) | URS-BB-650 / FRS-BB-767 |
| TEST-BB-710 | I | `SeederUnlinkedSpecimenTests.Reseed_AfterLinksWereUnlinked_DoesNotFail` | Demo data (startup) |
| TEST-BB-711 | I | `InventoryServiceTests.UnitActivity_NamesThePatientOnAnAllocation` (reservation outcome and expiry reason) | URS-BB-650 / FRS-BB-767 |
| TEST-BB-712 | I | `AlertWorkflowTests.Scanner_RaisesMtpStillOpen_WhenIdle_AndResolvesWhenAUnitIsIssued` | URS-BB-651 / FRS-BB-768 |
| TEST-BB-713 | D | `MtpIdleRuleTests.IdleTime_RunsFromTheLastIssue_AndZeroIsOff` | URS-BB-651 / FRS-BB-768 |
| TEST-BB-714 | I | `ShiftHandoffServiceTests.Create_CountsActiveMassiveTransfusionProtocols` (idle protocols counted and named) | URS-BB-651 / FRS-BB-768 |
| TEST-BB-715 | U | `LocalTimeDisplayTests.Pages_ShowStoredTimesInLocalTime` | URS-BB-652 / FRS-BB-769 |
| TEST-BB-716 | D | `CurrentSpecimenBannerTests.Times_AreShownThroughTheDisplayConversion` | URS-BB-652 / FRS-BB-769 |
| TEST-BB-717 | D | `ClinicalTimeTextTests.Times_AreLocalOnScreen_AndLabelledUtcWhenSaved` | URS-BB-652 / FRS-BB-769 |
| TEST-BB-718 | U | `LocalTimeDisplayTests.ServerMessages_SayLocalOrUtc` | URS-BB-652 / FRS-BB-769 |
| TEST-BB-719 | U | `InventorySearchScopeTests.DefaultSearch_ListsUnitsStillOnAShelf` | URS-BB-653 / FRS-BB-770 |
| TEST-BB-720 | U | `NearExpiryBoardTests.Discard_OffersCodedReasons_AndComesLast` | URS-BB-654 / FRS-BB-771 |
| TEST-BB-721 | U | `RetypeBoardScanTests.Scan_PicksThePendingUnit` | URS-BB-655 / FRS-BB-772 |
| TEST-BB-722 | I | `InventoryServiceTests.TransferByScan_MovesTheScannedUnit_AndRefusesWhatItCannotMove` (a typed 14-character number finds that unit, not a neighbour) | URS-BB-655 / FRS-BB-772 |
| TEST-BB-723 | U | `RetypeBoardFlowTests.AfterARetypeIsRecorded_TheScanFieldTakesTheFocus` | URS-BB-655 / FRS-BB-772 |
| TEST-BB-724 | U | `FinalDispositionBoardTests.OverdueRow_OffersTheNextStep` | URS-BB-656 / FRS-BB-773 |
| TEST-BB-725 | U | `DashboardQueueCatalogTests.DispositionNote_NamesTheOldestPastDue` | URS-BB-657 / FRS-BB-774 |
| TEST-BB-726 | U | `DashboardQueueCatalogTests.DispositionCard_WithOverdueUnits_NeedsAttention` | URS-BB-657 / FRS-BB-774 |
| TEST-BB-727 | U | `DashboardQueueCatalogTests.SecondAboNote_NamesPatientsWithNothingOrdered` | URS-BB-658 / FRS-BB-775 |
| TEST-BB-728 | I | `Phase4IssuingTests.SecondAboWorklist_NamesAnOpenAboRhOrder` | URS-BB-658 / FRS-BB-775 |
| TEST-BB-729 | U | `SecondAboBoardTests.Rows_SayWhetherAnAboRhIsOrdered` | URS-BB-658 / FRS-BB-775 |
| TEST-BB-730 | I | `UnidentifiedPatientTests.UnidentifiedList_FlagsChartsOpenPastTheReminder` | URS-BB-659 / FRS-BB-776 |
| TEST-BB-731 | U | `DashboardQueueCatalogTests.UnidentifiedNote_NamesChartsPastTheReminder` | URS-BB-659 / FRS-BB-776 |
| TEST-BB-732 | U | `TubePullListTests.Group_PutsEachPlaceTogether_OldestPlaceFirst` | URS-BB-660 / FRS-BB-777 |
| TEST-BB-733 | U | `TubePullListTests.StoreTubes_ShowsDueTubesByPlace` | URS-BB-660 / FRS-BB-777 |
| TEST-BB-734 | U | `DashboardQueueCatalogTests.OldestWaitingNote_NamesTheOldestError` | URS-BB-661 / FRS-BB-778 |
| TEST-BB-735 | U | `Hl7ErrorQueueTests.ErrorRows_SayHowLongTheyHaveWaited` | URS-BB-661 / FRS-BB-778 |
| TEST-BB-736 | U | `DashboardQueueCatalogTests.InstrumentFailuresCard_NamesTheOldestWait` | URS-BB-662 / FRS-BB-779 |
| TEST-BB-737 | U | `InstrumentMessagesTests.Messages_ShowTheDate_AndHowLongAnOpenFailureHasWaited` | URS-BB-662 / FRS-BB-779 |
| TEST-BB-738 | U | `ClockTextTests.Short_NamesTheDayWhenItIsNotToday` | URS-BB-663 / FRS-BB-780 |
| TEST-BB-739 | U | `LocalTimeDisplayTests.Pages_DoNotShowATimeWithoutItsDay` | URS-BB-663 / FRS-BB-780 |
| TEST-BB-740 | U | `ClockTextTests.VerificationDeadlineBadge_ShowsTheLocalExpiry` | URS-BB-663 / FRS-BB-780 |
| TEST-BB-741 | U | `ReadyToIssuePageTests.SpecimenBlockedRow_NewSpecimenOpensTheAccessionForm` | URS-BB-664 / FRS-BB-781 |
| TEST-BB-742 | U | `DashboardDueCountTests.StillWanted_NamesAnOpenOrder` | URS-BB-665 / FRS-BB-782 |
| TEST-BB-743 | U | `ReadyToIssuePageTests.ReleaseReview_LeavesOpenOrderUnitsUnticked` | URS-BB-665 / FRS-BB-782 |
| TEST-BB-744 | U | `ScanDeskFocusTests.DeskButton_FocusesUnitNumber` | URS-BB-666 / FRS-BB-783 |
| TEST-BB-745 | U | `ScanDeskFocusTests.ReturnFromARow_LeavesTheFocusAlone` | URS-BB-666 / FRS-BB-783 |
| TEST-BB-746 | U | `ScanDeskFocusTests.AfterAReturn_UnitNumberIsClearAndFocused` | URS-BB-667 / FRS-BB-784 |
| TEST-BB-747 | U | `ScanDeskFocusTests.AfterAWardReceipt_UnitNumberIsClearAndFocused` | URS-BB-667 / FRS-BB-784 |
| TEST-BB-748 | U | `ScanDeskFocusTests.AfterCompletingATransfusion_TheNextScanKeepsTheBedside` | URS-BB-668 / FRS-BB-785 |
| TEST-BB-749 | U | `OptionValueTests.Options_DoNotUseBooleanLiteralValues` | URS-BB-668 / FRS-BB-785 |
| TEST-BB-750 | U | `SelectBindingTests.NullableSelectTypes_Bind` | URS-BB-668 / FRS-BB-785 |
| TEST-BB-751 | U | `SelectBindingTests.BoolSelect_DoesNotBind_TextDoes` | URS-BB-668 / FRS-BB-785 |
| TEST-BB-752 | I | `Phase4IssuingTests.IssuedList_CarriesThePatientsOpenReactionInvestigation` | URS-BB-669 / FRS-BB-786 |
| TEST-BB-753 | U | `ScanDeskFocusTests.TransfusionDesk_WarnsOfAnOpenReactionInvestigation` | URS-BB-669 / FRS-BB-786 |
| TEST-BB-754 | I | `Phase4IssuingTests.ReadyList_CarriesThePatientsOpenReactionInvestigation` | URS-BB-670 / FRS-BB-787 |
| TEST-BB-755 | U | `ReadyToIssuePageTests.ReactionUnderInvestigation_IsSaidBeforeIssue` | URS-BB-670 / FRS-BB-787 |
| TEST-BB-756 | U | `FocusTimingTests.ElementFocus_HappensAfterTheRender` | URS-BB-671 / FRS-BB-788 |
| TEST-BB-757 | U | `SignInCodeFocusTests.PasswordAccepted_CodeFieldTakesTheFocus` | URS-BB-671 / FRS-BB-788 |
| TEST-BB-758 | U | `ShiftHandoffItemsTests.ReactionsWithUnitsOut_MakeTheReactionItemUrgent` | URS-BB-672 / FRS-BB-789 |
| TEST-BB-759 | U | `ShiftHandoffItemsTests.ReactionsWithUnitsOut_CountsEachInvestigationOnce` | URS-BB-672 / FRS-BB-789 |
| TEST-BB-760 | U | `DashboardDueCountTests.ReactionsNote_NamesCasesWithUnitsOut` | URS-BB-673 / FRS-BB-790 |
| TEST-BB-761 | I | `Phase4IssuingTests.ReactionList_CountsThePatientsUnitsOutOrReserved` | URS-BB-673 / FRS-BB-790 |
| TEST-BB-762 | I | `SeederReactionNextUnitTests.ReactionPatient_HasAnotherUnitReserved_Once` | URS-BB-673 / FRS-BB-790 |
| TEST-BB-763 | I | `SeederReactionNextUnitTests.FirstVersionBorrowedUnit_IsGivenBack` | URS-BB-673 / FRS-BB-790 |
| TEST-BB-764 | U | `PatientSafetyBannerTests.ChartHeader_SaysAReactionIsUnderInvestigation` | URS-BB-674 / FRS-BB-791 |
| TEST-BB-765 | I | `Phase4IssuingTests.ReactionList_CountsThePatientsUnitsOutOrReserved` | URS-BB-674 / FRS-BB-791 |
| TEST-BB-766 | U | `LocalTimeDisplayTests.Pages_ConvertUtcMatchedIntoAVariable` | URS-BB-675 / FRS-BB-792 |
| TEST-BB-767 | U | `YesNoSelectTests.StorageTemperatures_ExcursionsOnly_IsTaken` | URS-BB-675 / FRS-BB-792 |
| TEST-BB-768 | I | `Phase4IssuingTests.Issue_RecordsTheReactionUnderInvestigation` | URS-BB-676 / FRS-BB-793 |
| TEST-BB-769 | U | `ProductHistoryReactionTests.IssuedDuringAReaction_IsMarkedOnTheRow` | URS-BB-676 / FRS-BB-793 |
| TEST-BB-770 | U | `ReactionIssuedWhileOpenTests.SelectedCase_ListsUnitsIssuedWhileOpen` | URS-BB-677 / FRS-BB-794 |
| TEST-BB-771 | I | `Phase4IssuingTests.Issue_RecordsTheReactionUnderInvestigation` | URS-BB-677 / FRS-BB-794 |
| TEST-BB-772 | U | `ReactionIssuedWhileOpenTests.Report_ListsUnitsIssuedWhileOpen` | URS-BB-678 / FRS-BB-795 |
| TEST-BB-773 | U | `PendingSpecimenScanFocusTests.ScanField_TakesTheFocus_OnOpenAndModeChange` | URS-BB-679 / FRS-BB-796 |
| TEST-BB-774 | I | `SeederReactionNextUnitTests.TubeAwaitingReceipt_IsSeededOnce` | URS-BB-680 / FRS-BB-797 |
| TEST-BB-775 | U | `PendingSpecimenScanFocusTests.RejectingATube_OffersANewSpecimen` | URS-BB-680 / FRS-BB-797 |
| TEST-BB-776 | U | `PendingSpecimenScanFocusTests.RejectReason_TakesTheFocus` | URS-BB-681 / FRS-BB-798 |
| TEST-BB-777 | U | `AntibodyIdLotDefaultTests.OnlyInDatePanelLot_IsSelected` | URS-BB-682 / FRS-BB-799 |
| TEST-BB-778 | U | `AntibodyIdLotDefaultTests.SeveralPanelLots_LeaveTheChoice` | URS-BB-682 / FRS-BB-799 |
| TEST-BB-779 | U | `AntibodyIdLotDefaultTests.NoPanelLot_SaysWhyAndWhere` | URS-BB-682 / FRS-BB-799 |
| TEST-BB-780 | U | `AntibodyIdRestNegativeTests.RestNegative_FillsOnlyUntestedCellsInThePhase` | URS-BB-683 / FRS-BB-800 |
| TEST-BB-781 | U | `AntibodyIdRestNegativeTests.Saving_ClearsTheOutlines` | URS-BB-683 / FRS-BB-800 |
| TEST-BB-782 | U | `AntibodyIdRestNegativeTests.CompletedWorkup_OffersNoRestNegative` | URS-BB-683 / FRS-BB-800 |
| TEST-BB-783 | I | `SeederAntibodyWorkupDemoTests.KellermanHasAWorkupInProgress` | URS-BB-684 / FRS-BB-801 |
| TEST-BB-784 | I | `SeederAntibodyWorkupDemoTests.SeedingAgain_AddsNothing` | URS-BB-684 / FRS-BB-801 |
| TEST-BB-785 | U | `AntibodyIdTypedSpecificityTests.TypedCatalogName_IsListedAsTheCatalogAntibody` | URS-BB-685 / FRS-BB-802 |
| TEST-BB-786 | U | `AntibodyIdTypedSpecificityTests.UnmatchedOrAmbiguousText_StaysAsTyped` | URS-BB-685 / FRS-BB-802 |
| TEST-BB-787 | U | `AntibodyIdReviewGateTests.NoInterpretation_ReviewWaits` | URS-BB-686 / FRS-BB-803 |
| TEST-BB-788 | U | `AntibodyIdReviewGateTests.OwnInterpretation_CannotBeAccepted` | URS-BB-686 / FRS-BB-803 |
| TEST-BB-789 | U | `AntibodyIdReviewGateTests.OtherSupervisorOrPolicyOff_MayAccept`, `AntibodyIdReviewGateTests.SelfReviewAllowed_TechnologistMayAccept` | URS-BB-686 / FRS-BB-803 |
| TEST-BB-790 | U | `AntibodyIdCompleteGateTests.NoInterpretation_WaitsForInterpretation` | URS-BB-687 / FRS-BB-804 |
| TEST-BB-791 | U | `AntibodyIdCompleteGateTests.Interpreted_WaitsForReview`, `AntibodyIdCompleteGateTests.Rejected_AsksForANewInterpretation` | URS-BB-687 / FRS-BB-804 |
| TEST-BB-792 | U | `AntibodyIdCompleteGateTests.Accepted_OffersComplete`, `AntibodyIdCompleteGateTests.ReviewNotRequired_OffersCompleteAfterInterpretation` | URS-BB-687 / FRS-BB-804 |
| TEST-BB-793 | U | `ShiftHandoffItemsTests.AntibodyWorkups_AreAHandoffItem_WithThoseToReview` | URS-BB-688 / FRS-BB-805 |
| TEST-BB-794 | I | `ShiftHandoffServiceTests.Create_CountsOpenAntibodyWorkupsAndThoseToReview` | URS-BB-688 / FRS-BB-805 |
| TEST-BB-795 | U | `DashboardQueueCatalogTests.Select_AntibodyWorkups_ForImmunoRecordOrOverride` | URS-BB-689 / FRS-BB-806 |
| TEST-BB-796 | U, I | `DashboardQueueCatalogTests.AntibodyWorkupsNote_NamesOnlyWhatNeedsAttention`, `AntibodyIdentificationWorkupTests.ListOpenWorkups_ShowsNextActionAndSummary` | URS-BB-689 / FRS-BB-806 |
| TEST-BB-797 | U | `ModifyScanFocusTests.OpenedWithoutAUnit_SourcePickerTakesTheCursor` | URS-BB-690 / FRS-BB-807 |
| TEST-BB-798 | U | `ModifyScanFocusTests.OpenedOnAUnit_PickerDoesNotTakeTheCursor` | URS-BB-690 / FRS-BB-807 |
| TEST-BB-799 | U | `ModifyScanFocusTests.LaterFocus_OpensTheList` | URS-BB-690 / FRS-BB-807 |
| TEST-BB-800 | U | `CompatibilityScanFocusTests.OpenedForAPatient_CrossmatchUnitTakesTheCursor` | URS-BB-691 / FRS-BB-808 |
| TEST-BB-801 | U | `CompatibilityScanFocusTests.OpenedBareOrWithAUnit_NothingTakesTheCursor` | URS-BB-691 / FRS-BB-808 |
| TEST-BB-802 | U | `BloodOrderPreparationRuleTests.TubeAwaitingReceipt_IsReceivedInsteadOfDrawingAgain` | URS-BB-692 / FRS-BB-809 |
| TEST-BB-803 | I | `BloodOrderWorklistTests.TubeAwaitingReceipt_IsOfferedInsteadOfANewDraw` | URS-BB-692 / FRS-BB-809 |
| TEST-BB-804 | U | `CurrentSpecimenBannerTests.NoCurrentSpecimen_NamesTheTubeOnItsWay` | URS-BB-693 / FRS-BB-810 |
| TEST-BB-805 | U | `CurrentSpecimenBannerTests.ExpiredCurrent_NamesOnlyANewerTube` | URS-BB-693 / FRS-BB-810 |
| TEST-BB-806 | U | `ChartOrdersTabTests.LinkPanel_NamesTheTubeOnItsWay`, `ChartOrdersTabTests.LinkPanel_WithoutATubeOnItsWay_SaysToAccession`, `ChartOrdersTabTests.LinkPanel_ProductOrder_NamesTheTubeAndTheTypeAndScreen` | URS-BB-694 / FRS-BB-811 |
| TEST-BB-807 | U | `CurrentSpecimenBannerTests.TubeOnItsWay_PicksTheNewestInDateTube` | URS-BB-694 / FRS-BB-811 |
| TEST-BB-808 | U | `PatientSafetyBannerTests.ChartHeader_ElectronicCrossmatch_WarnsOnlyAboutThisPatient` | URS-BB-695 / FRS-BB-812 |
| TEST-BB-809 | U | `ElectronicCrossmatchBannerTests.HeaderNotice_AndBadge_SeparateFacilityOffFromThisPatient` | URS-BB-695 / FRS-BB-812 |
| TEST-BB-810 | I | `DuplicateEhrOrderAlertTests.EhrOrderRepeatingAnOpenTest_RaisesAnAlert` | URS-BB-696 / FRS-BB-813 |
| TEST-BB-811 | U | `DuplicateEhrOrderAlertTests.Alert_NamesThePatientAsRecorded` | URS-BB-696 / FRS-BB-813 |
| TEST-BB-812 | U | `LocalTimeDisplayTests.Pages_ConvertUtcMatchedIntoAVariable` (extended: the matched variable used on the next lines) | URS-BB-697 / FRS-BB-814 |
| TEST-BB-813 | U | `AlertInboxViewTests.Rows_GroupAlertsOfOneKindRaisedTogether` | URS-BB-698 / FRS-BB-815 |
| TEST-BB-814 | U | `AlertGroupRowTests.LotsRaisedTogether_AreOneRow` | URS-BB-698 / FRS-BB-815 |
| TEST-BB-815 | U | `AlertGroupRowTests.AcknowledgeAll_AcknowledgesEach_AndSaysWhichFailed` | URS-BB-698 / FRS-BB-815 |
| TEST-BB-816 | U | `SpecimenLabelDesignRulesTests.Check_RefusesWhatCannotPrintOrScan` | URS-BB-699 / FRS-BB-816 |
| TEST-BB-817 | U | `SpecimenLabelDesignRulesTests.Check_WarnsAboutIdentifiersAliquotNumberAndBarcodeFit` | URS-BB-699 / FRS-BB-816 |
| TEST-BB-818 | U | `SpecimenLabelDesignRulesTests.Sizes_AndBarcodeWidth` | URS-BB-699 / FRS-BB-816 |
| TEST-BB-819 | U | `SpecimenLabelDesignRulesTests.Starters_FitTheirLabels` | URS-BB-699 / FRS-BB-816 |
| TEST-BB-820 | U | `SpecimenLabelDesignRulesTests.Normalize_KeepsElementsOnTheLabel` | URS-BB-699 / FRS-BB-816 |
| TEST-BB-821 | I | `SpecimenLabelDesignTests.Create_StartersCopiesAndRefusals` | URS-BB-699 / FRS-BB-816 |
| TEST-BB-822 | I | `SpecimenLabelDesignTests.Save_ChecksTheDesignAndRecordsTheChange` | URS-BB-699 / FRS-BB-816 |
| TEST-BB-823 | I | `SpecimenLabelDesignTests.Default_AndActive_AndPermission` | URS-BB-699 / FRS-BB-816 |
| TEST-BB-824 | I | `SpecimenLabelDesignTests.TubeLabel_PrintsOnTheChosenDesign` | URS-BB-700 / FRS-BB-818 |
| TEST-BB-825 | I | `SpecimenLabelDesignTests.AliquotLabels_OnePerAliquot` | URS-BB-700 / FRS-BB-818 |
| TEST-BB-826 | I | `SpecimenLabelDesignTests.Seed_AddsTheStartingDesignsOnce` | URS-BB-699 / FRS-BB-816 |
| TEST-BB-827 | U | `SpecimenLabelDesignerTests.List_ShowsDesignsAndTheirActions` | URS-BB-699 / FRS-BB-817 |
| TEST-BB-828 | U | `SpecimenLabelDesignerTests.Design_OpensOnItsCanvas` | URS-BB-699 / FRS-BB-817 |
| TEST-BB-829 | U | `SpecimenLabelDesignerTests.Keyboard_MovesAndRemovesTheSelectedElement` | URS-BB-699 / FRS-BB-817 |
| TEST-BB-830 | U | `SpecimenLabelDesignerTests.Design_IsCheckedAsItIsLaidOut` | URS-BB-699 / FRS-BB-817 |
| TEST-BB-831 | U | `SpecimenLabelDesignerTests.Printing_OffersDesignsAndAliquotCount` | URS-BB-700 / FRS-BB-818 |
| TEST-BB-832 | I | `SpecimenLabelTestPrintTests.TestPrint_RendersTheLayoutWithSampleData` | URS-BB-701 / FRS-BB-819 |
| TEST-BB-833 | I | `SpecimenLabelTestPrintTests.TestPrint_ToAPrinter_IsAuditedAndChecked` | URS-BB-701 / FRS-BB-819 |
| TEST-BB-834 | U | `SpecimenLabelDesignerTests.TestPrint_ShowsTheLabel` | URS-BB-701 / FRS-BB-819 |
| TEST-BB-835 | U | `SpecimenLabelDesignRulesTests.Check_WarnsAboutOverlapsAndTextOffTheEdge` | URS-BB-702 / FRS-BB-820 |
| TEST-BB-836 | U | `SpecimenLabelDesignerTests.Overlap_IsOutlinedUntilMovedClear` | URS-BB-702 / FRS-BB-820 |
| TEST-BB-837 | I | `Hl7OutboundWaitingTests.NoInterface_MessagesWaitForOne` | URS-BB-703 / FRS-BB-821 |
| TEST-BB-838 | I | `Hl7OutboundWaitingTests.WithAnInterface_SaysWhyEachWaits` | URS-BB-703 / FRS-BB-821 |
| TEST-BB-839 | U | `DashboardQueueCatalogTests.Hl7OutboundWaiting_CardAndNote` | URS-BB-703 / FRS-BB-821 |
| TEST-BB-840 | U | `Hl7OutboundWaitingPageTests.WaitingMessages_AreListedWithWhy` | URS-BB-703 / FRS-BB-821 |
| TEST-BB-841 | U | `ShiftHandoffItemsTests.Hl7OutboundNotSent_IsAHandoffItem` | URS-BB-704 / FRS-BB-822 |
| TEST-BB-842 | I | `ShiftHandoffServiceTests.Create_CountsOutboundMessagesNotSent` | URS-BB-704 / FRS-BB-822 |
| TEST-BB-843 | U | `DowntimeEpisodeRuleTests.PaperTime_IsCheckedAgainstRecordedOutages`, `DowntimeEpisodeRuleTests.Validate_AllowsAdjacentOutages` | URS-BB-705 / FRS-BB-823 |
| TEST-BB-844 | I | `DowntimeEpisodeTests.Record_ThenEnd_IsAudited` | URS-BB-705 / FRS-BB-823 |
| TEST-BB-845 | I | `DowntimeEpisodeTests.Record_RefusesWhatCannotBeTrue` | URS-BB-705 / FRS-BB-823 |
| TEST-BB-846 | I | `DowntimeEpisodeTests.List_CountsBackEntriesInsideEachOutage` | URS-BB-705 / FRS-BB-823 |
| TEST-BB-847 | U | `DowntimeOutagePageTests.DowntimePage_ShowsAndRecordsOutages` | URS-BB-705 / FRS-BB-823 |
| TEST-BB-848 | U | `Phase4IssuingTests.Downtime_FilesAnIssueAndTransfusionAtThePaperTime_EvenAfterTheUnitExpired` | URS-BB-705 / FRS-BB-823 |
| TEST-BB-849 | U | `DashboardQueueCatalogTests.OutageOpen_CardAndNote` | URS-BB-706 / FRS-BB-824 |
| TEST-BB-850 | U | `ShiftHandoffItemsTests.OutageOpen_IsAnUrgentHandoffItem` | URS-BB-706 / FRS-BB-824 |
| TEST-BB-851 | I | `ShiftHandoffServiceTests.Create_CountsOutagesStillOpen` | URS-BB-706 / FRS-BB-824 |
| TEST-BB-852 | I | `SpecimenLabelDesignTests.TubeLabel_RefusedOnADesignWithOneIdentifier` | URS-BB-707 / FRS-BB-825 |
| TEST-BB-853 | U | `SpecimenLabelDesignRulesTests.Check_TubeNeedsTwoIdentifiers` | URS-BB-707 / FRS-BB-825 |
| TEST-BB-854 | I | `Phase4IssuingTests.Downtime_KeepsARefusedForm_AndAnUnsafeIssueIsNeverFiled` | URS-BB-708 / FRS-BB-826 |
| TEST-BB-855 | U | `ReactionUnderInvestigationRuleTests.Warns_OnlyAfterTheReactionWasReported` | URS-BB-709 / FRS-BB-827 |
| TEST-BB-856 | I | `Phase4IssuingTests.ReactionUnderInvestigation_IssueAndBedsideStart_NeedAnOverride` | URS-BB-709 / FRS-BB-827 |
| TEST-BB-857 | U | `ThawedShelfLifeForTests.ShelfLifeFor_PicksTheApplicableSetting` | URS-BB-710 / FRS-BB-828 |
| TEST-BB-858 | I | `AutoThawServiceTests.Thaw_OpenSystemAndPooledShelfLives` | URS-BB-710 / FRS-BB-828 |
| TEST-BB-859 | I | `InventoryServiceTests.ShipOutByScan_RecordsThePackingDetails` | URS-BB-711 / FRS-BB-829 |
| TEST-BB-860 | U | `ShipOutDetailsRuleTests.EvaluateDetails_NamesWhatIsMissing` | URS-BB-711 / FRS-BB-829 |
| TEST-BB-861 | U | `ShipOutDetailsPageTests.ScanWaitsForThePackingDetails` | URS-BB-711 / FRS-BB-829 |
| TEST-BB-862 | I | `Phase3ServicesTests.OutsideAntibody_IsDocumented_ThenConfirmedHere` | URS-BB-712 / FRS-BB-830 |
| TEST-BB-863 | U | `OutsideAntibodyReportRuleTests.Documentation_And_Confirmation` | URS-BB-712 / FRS-BB-830 |
| TEST-BB-864 | U | `OutsideAntibodyChartTests.OutsideReports_ShowDocumentationAndConfirmation` | URS-BB-712 / FRS-BB-830 |
| TEST-BB-865 | U | `DashboardQueueCatalogTests.OutsideAntibodies_CardAndNote` | URS-BB-713 / FRS-BB-831 |
| TEST-BB-866 | I | `Phase3ServicesTests.OutsideAntibodiesToConfirm_ListsOnlyUnconfirmedOutsideReports` | URS-BB-713 / FRS-BB-831 |
| TEST-BB-867 | U | `OutsideAntibodyWorklistTests.OutsideReports_AreListedToConfirm` | URS-BB-713 / FRS-BB-831 |
| TEST-BB-868 | U | `RhigDoseRuleTests.Calculate_UsesTheFacilitySettings`, `RhigDoseRuleTests.Suggest_FromTheFactsOnFile` | URS-BB-714 / FRS-BB-832 |
| TEST-BB-869 | I | `RhigSuggestionTests.Evaluation_SuggestsAndCalculates_AndCompletionKeepsThem` | URS-BB-714 / FRS-BB-832 |
| TEST-BB-870 | U | `RhigSuggestionTabTests.Tab_ShowsSuggestionAndDose` | URS-BB-714 / FRS-BB-832 |
| TEST-BB-871 | I | `NeonatalSpecimenTests.InfantSpecimen_IsValidForTheAdmission_UntilDischarge` | URS-BB-715 / FRS-BB-833 |
| TEST-BB-872 | U | `NeonatalTestingRuleTests.AdmissionDating` | URS-BB-715 / FRS-BB-833 |
| TEST-BB-873 | U | `NeonatalTestingRuleTests.AdmissionTypeStands_WhileTheAdmissionSpecimenIsValid` | URS-BB-716 / FRS-BB-834 |
| TEST-BB-874 | I | `Phase4IssuingTests.Infant_AdmissionType_StandsWithoutASecondDetermination` | URS-BB-716 / FRS-BB-834 |
| TEST-BB-875 | U | `NeonatalTypeHeaderTests.InfantAdmissionType_HasNoSecondTypeNotice` | URS-BB-716 / FRS-BB-834 |
| TEST-BB-876 | U | `NeonatalTestingRuleTests.NoCrossmatch_OnlyForGroupORedCellsWithANegativeScreen` | URS-BB-717 / FRS-BB-835 |
| TEST-BB-877 | I | `Phase4IssuingTests.Infant_NegativeScreen_GroupO_IssuedWithoutCrossmatch` | URS-BB-717 / FRS-BB-835 |
| TEST-BB-878 | U | `RhigDoseRuleTests.Suggest_TreatsWeakAndPartialDAsRhNegative` | URS-BB-718 / FRS-BB-836 |
| TEST-BB-879 | I | `RhigSuggestionTests.WeakD_Patient_IsSuggestedACandidate` | URS-BB-718 / FRS-BB-836 |
| TEST-BB-880 | I | `Phase3ServicesTests.RhDVariant_IsRecordedWithAReason_AndAudited` | URS-BB-718 / FRS-BB-836 |
| TEST-BB-881 | U | `OutsideAntibodyChartTests.OutsideReports_ShowDocumentationAndConfirmation` | URS-BB-718 / FRS-BB-836 |
| TEST-BB-882 | U | `IssueEntryNotesTests.Notes_SayHowTheIssueWasEntered` | URS-BB-719 / FRS-BB-837 |
| TEST-BB-883 | I | `Phase4IssuingTests.Infant_NegativeScreen_GroupO_IssuedWithoutCrossmatch` | URS-BB-719 / FRS-BB-837 |
| TEST-BB-884 | U | `ProductHistoryReactionTests.EntryNotes_AreShownOnTheIssueRow` | URS-BB-719 / FRS-BB-837 |
| TEST-BB-885 | U | `FacilityPolicyAwaitsEntryTests.AwaitsEntry_OnlyForDecidedSettingsStillAtTheirDefault` | URS-BB-720 / FRS-BB-838 |
| TEST-BB-886 | U | `DashboardQueueCatalogTests.SettingsToEnter_CardAndNote` | URS-BB-720 / FRS-BB-838 |
| TEST-BB-887 | U | `SettingsToEnterPageTests.SettingsToEnter_AreNamedMarkedAndFiltered` | URS-BB-720 / FRS-BB-838 |
| TEST-BB-888 | I | `AntibodyIdentificationWorkupTests.CompletedWorkup_ConfirmsTheMatchingOutsideReport` | URS-BB-721 / FRS-BB-839 |
| TEST-BB-889 | U | `ShiftHandoffItemsTests.DispositionOverdue_AndOutsideAntibodies_AreHandoffItems` | URS-BB-722 / FRS-BB-840 |
| TEST-BB-890 | I | `ShiftHandoffServiceTests.Create_CountsOutsideAntibodiesToConfirm` | URS-BB-722 / FRS-BB-840 |
| TEST-BB-891 | I | `PatientTimelineTests.Confirmation_InfantSpecimen_AndIssueEntry_AreOnTheTimeline` | URS-BB-723 / FRS-BB-841 |
| TEST-BB-892 | U | `RhigQueueSuggestionTests.Queue_ShowsTheSuggestion` | URS-BB-724 / FRS-BB-842 |
| TEST-BB-893 | U | `UnitShipPackingTests.ShippedUnit_ShowsPackingAndReceivingContact` | URS-BB-725 / FRS-BB-843 |
| TEST-BB-894 | I | `ComplianceWorkflowTests.RecallByDin_ShippedUnit_NotifiesTheReceivingFacility` | URS-BB-725 / FRS-BB-843 |
| TEST-BB-895 | U | `ShipmentPackingListTests.PackingList_ShowsTheNamedShipment` | URS-BB-726 / FRS-BB-844 |
| TEST-BB-896 | U | `ShipmentPackingListTests.PackingList_OlderShipment_AndNoMatch` | URS-BB-726 / FRS-BB-844 |
| TEST-BB-897 | U | `ShipmentPackingListTests.ShipUnits_RecentShipment_LinksToItsPackingList` | URS-BB-726 / FRS-BB-844 |
| TEST-BB-898 | U | `ThawedExpirationRuleTests.TimesToEnter_NamesWhatIsNotSet` | URS-BB-727 / FRS-BB-845 |
| TEST-BB-899 | U | `ThawShelfLivesToEnterTests.Describe_NamesActiveCodesWaiting` | URS-BB-727 / FRS-BB-845 |
| TEST-BB-900 | U | `ThawShelfLivesToEnterTests.FacilityPolicies_NamesThawCodesWaiting` | URS-BB-727 / FRS-BB-845 |
| TEST-BB-901 | U | `ThawShelfLivesToEnterTests.AutoThawProducts_FilteredToCodesWaiting` | URS-BB-727 / FRS-BB-845 |
| TEST-BB-902 | U | `AutoThawPreviewTests.Preview_FollowsTheBox_AndThePool` | URS-BB-728 / FRS-BB-846 |
| TEST-BB-903 | I | `AutoThawServiceTests.Thaw_OpenSystemAndPooledShelfLives` | URS-BB-728 / FRS-BB-846 |
| TEST-BB-904 | U | `AutoThawDialogTests.OpenSystemNotSet_RefusesBeforeYes` | URS-BB-728 / FRS-BB-846 |
| TEST-BB-905 | U | `AutoThawDialogTests.Pool_StatesThePooledTime_OrRefuses` | URS-BB-728 / FRS-BB-846 |
| TEST-BB-906 | I | `InventoryServiceTests.SupplierReturns_GroupByReasonAndDay` | URS-BB-729 / FRS-BB-847 |
| TEST-BB-907 | U | `SupplierReturnListTests.ReturnList_ShowsTheNamedReturn` | URS-BB-729 / FRS-BB-847 |
| TEST-BB-908 | U | `SupplierReturnListTests.ReturnList_NoMatch` | URS-BB-729 / FRS-BB-847 |
| TEST-BB-909 | U | `SupplierReturnListTests.ReturnToSupplier_RecentReturns_LinkToTheirList` | URS-BB-729 / FRS-BB-847 |
| TEST-BB-910 | I | `ShipOutDemoTests.Demo_HasOneSupplierReturnOfTwoUnits` | URS-BB-729 / FRS-BB-847 |
| TEST-BB-911 | I | `ComplianceWorkflowTests.RecallByDin_RecallsTheShelf_WhenAnotherComponentCannotBeRecalled` | URS-BB-730 / FRS-BB-848 |
| TEST-BB-912 | U | `LookbackRecallRuleTests.WhyNotRecalled_NamesWhatCannotBeRecalled` | URS-BB-730 / FRS-BB-848 |
| TEST-BB-913 | U | `LookbackNotRecalledTests.Recall_NamesTheComponentsNotRecalled` | URS-BB-730 / FRS-BB-848 |
| TEST-BB-914 | U | `DashboardHomeTests.RecalledToPull_IsForStockKeepers_AndNeedsAttentionAboveZero` | URS-BB-731 / FRS-BB-849 |
| TEST-BB-915 | I | `InventoryServiceTests.Recalled_ListsUnitsNotYetPulled` | URS-BB-731 / FRS-BB-849 |
| TEST-BB-916 | U | `InventoryRecalledBoardTests.RecalledBoard_ListsUnitsToPull` | URS-BB-731 / FRS-BB-849 |
| TEST-BB-917 | U | `ShiftHandoffItemsTests.RecalledToPull_IsAnUrgentHandoffItem` | URS-BB-732 / FRS-BB-850 |
| TEST-BB-918 | I | `InventoryServiceTests.Recalled_ListsUnitsNotYetPulled` | URS-BB-732 / FRS-BB-850 |
| TEST-BB-919 | I | `InventoryServiceTests.PullRecalledByScan_QuarantinesTheFoundUnit` | URS-BB-733 / FRS-BB-851 |
| TEST-BB-920 | U | `InventoryRecalledBoardTests.RecalledBoard_ScanQuarantinesTheFoundUnit` | URS-BB-733 / FRS-BB-851 |
| TEST-BB-921 | I | `ShipOutDemoTests.Demo_HasOneRecalledUnitToPull` | URS-BB-733 / FRS-BB-851 |
| TEST-BB-922 | I | `Phase4IssuingTests.RecalledWhileIssued_IsNotTransfused_AndReturnsToQuarantine` | URS-BB-734 / FRS-BB-852 |
| TEST-BB-923 | U | `IssuedRecalledBadgeTests.IssuedUnits_FlagARecalledUnit` | URS-BB-734 / FRS-BB-852 |
| TEST-BB-924 | I | `Phase4IssuingTests.RecalledInTransit_IsFlagged_AndNotReceived` | URS-BB-735 / FRS-BB-853 |
| TEST-BB-925 | U | `IssuedRecalledBadgeTests.InTransit_FlagsARecalledUnit` | URS-BB-735 / FRS-BB-853 |
| TEST-BB-926 | I | `InventoryServiceTests.Recalled_ListsUnitsNotYetPulled` | URS-BB-736 / FRS-BB-854 |
| TEST-BB-927 | I | `Phase4IssuingTests.QuarantinedWhileIssued_StaysInQuarantine_OnReturn` | URS-BB-736 / FRS-BB-854 |
| TEST-BB-928 | I | `Phase4IssuingTests.ReportedWhileIssued_DoesNotReturnToStock` | URS-BB-737 / FRS-BB-855 |
| TEST-BB-929 | I | `InterfaceTransfusionAuthorizationTests.Document_UnitNoLongerIssued_IsRecordedAndFlagged` | URS-BB-743 / FRS-BB-861 |
| TEST-BB-930 | U | `UnitStatusNoteTests.For_NamesTheReason`, `UnitStatusNoteTests.For_NoReason_OrALongOne` | URS-BB-739 / FRS-BB-857 |
| TEST-BB-931 | I | `UniversalLookupTests.RecalledUnit_HitNamesTheRecall` | URS-BB-739 / FRS-BB-857 |
| TEST-BB-932 | I | `Phase4IssuingTests.IssueGate_RefusesAStatusThatCannotBeIssued` | URS-BB-740 / FRS-BB-858 |
| TEST-BB-933 | U | `IssueGateTests.NotIssuableMessage_SaysWhatToDo`, `IssueGateTests.NotIssuableMessage_OtherStatus_EndsAtTheStatus` | URS-BB-740 / FRS-BB-858 |
| TEST-BB-934 | U | `DashboardHomeTests.RecalledToPullNote_SaysOldestAndOnTheWard` | URS-BB-741 / FRS-BB-859 |
| TEST-BB-935 | U | `ChartLookbackBannerTests.OpenNotification_ShowsOnTheChart` | URS-BB-742 / FRS-BB-860 |
| TEST-BB-936 | U | `ChartLookbackBannerTests.NoNotification_NoBanner` | URS-BB-742 / FRS-BB-860 |
| TEST-BB-937 | I | `InterfaceTransfusionAuthorizationTests.Document_DiscardedUnit_IsStillRefused` | URS-BB-738 / FRS-BB-856 |
| TEST-BB-938 | I | `InterfaceTransfusionAuthorizationTests.ReportedTransfusion_IsReviewedOnTheSupervisorQueue` | URS-BB-743 / FRS-BB-861 |
| TEST-BB-939 | I | `InventoryServiceTests.Recalled_ListsUnitsNotYetPulled` | URS-BB-743 / FRS-BB-861 |
| TEST-BB-940 | U | `TransfusionReportReviewPageTests.ReportedTransfusion_IsReviewedInPlace` | URS-BB-743 / FRS-BB-861 |
| TEST-BB-941 | U | `DashboardQueueCatalogTests.SupervisorNote_NamesTheItemsWithADeadlineOrAReview` | URS-BB-744 / FRS-BB-862 |
| TEST-BB-942 | I | `PatientTimelineTests.ReportedTransfusion_ReadsSoOnTheTimeline` | URS-BB-744 / FRS-BB-862 |
| TEST-BB-943 | U | `TransfusionReportNoteTests.For_ReadsTheReportAndItsReview` | URS-BB-744 / FRS-BB-862 |
| TEST-BB-944 | I | `InterfaceTransfusionAuthorizationTests.ReportedTransfusion_IsReviewedOnTheSupervisorQueue` | URS-BB-744 / FRS-BB-862 |
| TEST-BB-945 | I | `ComplianceWorkflowTests.RecallByDin_ReportedTransfusedUnit_NotifiesItsRecipient` | URS-BB-745 / FRS-BB-863 |
| TEST-BB-946 | I | `InventoryServiceTests.ReportedTransfusedUnit_KeepsItsStatus` | URS-BB-746 / FRS-BB-864 |
| TEST-BB-947 | U | `ReportedTransfusionRuleTests.Evaluate_StopsAReportedUnit` | URS-BB-746 / FRS-BB-864 |
| TEST-BB-948 | I | `InterfaceTransfusionAuthorizationTests.ReportedTransfusion_IsReviewedOnTheSupervisorQueue` | URS-BB-747 / FRS-BB-865 |
| TEST-BB-949 | U | `AntigramImportTests.Parse_ReadsAManufacturerSheet` | URS-BB-748 / FRS-BB-866 |
| TEST-BB-950 | U | `AntigramImportTests.Parse_Problems_StopTheImport` | URS-BB-748 / FRS-BB-866 |
| TEST-BB-951 | U | `AntigramImportTests.Export_ReadsBack` | URS-BB-748 / FRS-BB-866 |
| TEST-BB-952 | U | `AntigramImportPageTests.CsvAntigram_FillsTheCells` | URS-BB-748 / FRS-BB-866 |
| TEST-BB-953 | U | `AntigramImportPageTests.BadAntigram_IsNotUsed` | URS-BB-748 / FRS-BB-866 |
| TEST-BB-954 | U | `AntigramImportPageTests.ExcelAntigram_FillsTheCells` | URS-BB-748 / FRS-BB-866 |
| TEST-BB-955 | U | `AntigramImportPageTests.Template_OpensADownload` | URS-BB-748 / FRS-BB-866 |
| TEST-BB-956 | I | `AntibodyPanelLotAdminTests.Create_FromAnImportedAntigram_RecordsTheFile` | URS-BB-748 / FRS-BB-866 |
| TEST-BB-957 | U | `AntigramImportPageTests.LotAntigram_Downloads` | URS-BB-748 / FRS-BB-866 |
| TEST-BB-958 | U | `AntibodyPanelLotAdminRuleTests.CorrectDraft_InUse_NoReason_OrBadCells_IsHardStop` | URS-BB-749 / FRS-BB-867 |
| TEST-BB-959 | I | `AntibodyPanelLotAdminTests.CorrectAntigram_BeforeAnyWorkup_ReplacesTheCells` | URS-BB-749 / FRS-BB-867 |
| TEST-BB-960 | I | `AntibodyPanelLotAdminTests.CorrectAntigram_InUse_NoReason_OrNoPermission_IsRefused` | URS-BB-749 / FRS-BB-867 |
| TEST-BB-961 | U | `AntigramImportPageTests.CorrectAntigram_PrefillsAndSaves` | URS-BB-749 / FRS-BB-867 |
| TEST-BB-962 | U | `AntigramImportPageTests.LotInUse_CannotBeCorrected` | URS-BB-749 / FRS-BB-867 |
| TEST-BB-963 | U | `AntibodyPanelLotSupplyRuleTests.Review_ExpiringLots_NeedActionWithoutAReplacement` | URS-BB-750 / FRS-BB-868 |
| TEST-BB-964 | U | `AntibodyPanelLotSupplyRuleTests.Review_NoCurrentLotOfAKind_NeedsAction` | URS-BB-750 / FRS-BB-868 |
| TEST-BB-965 | U | `DashboardQueueCatalogTests.PanelLotsCard_CountsWhatNeedsAction` | URS-BB-750 / FRS-BB-868 |
| TEST-BB-966 | I | `AntibodyPanelLotAdminTests.ListSupply_NamesALotExpiringWithoutAReplacement` | URS-BB-750 / FRS-BB-868 |
| TEST-BB-967 | U | `AntigramImportPageTests.PanelLotsPage_ShowsLotsToReplace` | URS-BB-750 / FRS-BB-868 |
| TEST-BB-968 | U | `EquipmentCheckRuleTests.Evaluate_DueFromTheLastPass` | URS-BB-751 / FRS-BB-869 |
| TEST-BB-969 | U | `EquipmentCheckRuleTests.Validation_RefusesIncompleteEntries` | URS-BB-751 / FRS-BB-869 |
| TEST-BB-970 | I | `EquipmentServiceTests.Register_Schedule_AndRecord_MakeTheCheckCurrent` | URS-BB-751 / FRS-BB-869 |
| TEST-BB-971 | I | `EquipmentServiceTests.Failure_OutOfService_AndRefusals` | URS-BB-751 / FRS-BB-869 |
| TEST-BB-972 | I | `EquipmentServiceTests.Demo_ShowsEachState` | URS-BB-751 / FRS-BB-869 |
| TEST-BB-973 | U | `EquipmentPageTests.DueCheck_IsRecorded` | URS-BB-751 / FRS-BB-869 |
| TEST-BB-974 | U | `EquipmentPageTests.OutOfService_ShowsWhy_AndWarnsOnReturn` | URS-BB-751 / FRS-BB-869 |
| TEST-BB-975 | U | `EquipmentCheckRuleTests.ModificationDevice_MustBeInService` | URS-BB-752 / FRS-BB-870 |
| TEST-BB-976 | I | `BloodProductModificationServiceTests.Modification_OnRegisteredEquipmentOutOfService_IsRefused` | URS-BB-752 / FRS-BB-870 |
| TEST-BB-977 | U | `DashboardQueueCatalogTests.EquipmentChecksCard_NamesFailedAndOverdue` | URS-BB-752 / FRS-BB-870 |
| TEST-BB-978 | U | `ShiftHandoffItemsTests.Equipment_IsHandedOver` | URS-BB-753 / FRS-BB-871 |
| TEST-BB-979 | I | `ShiftHandoffServiceTests.Handoff_CountsEquipment` | URS-BB-753 / FRS-BB-871 |
| TEST-BB-980 | U | `EquipmentPageTests.History_ShowsRecords_AndDownloadsTheLog` | URS-BB-754 / FRS-BB-872 |
| TEST-BB-981 | I | `EquipmentServiceTests.Edit_EquipmentAndCheck_WithAReason` | URS-BB-755 / FRS-BB-873 |
| TEST-BB-982 | U | `EquipmentPageTests.Edit_IsPrefilled_AndNeedsAReason` | URS-BB-755 / FRS-BB-873 |
| TEST-BB-983 | U | `ReagentRegisterRuleTests.Register_Rules` | URS-BB-756 / FRS-BB-874 |
| TEST-BB-984 | I | `ReagentLotTraceabilityTests.Register_DuplicateRenameRetireRestore` | URS-BB-756 / FRS-BB-874 |
| TEST-BB-985 | U | `ReagentRegisterPageTests.Retire_NeedsAReason_AndRetiredAreHiddenUntilShown` | URS-BB-756 / FRS-BB-874 |
| TEST-BB-986 | U | `ReagentRegisterRuleTests.LotCorrection_Rules` | URS-BB-757 / FRS-BB-875 |
| TEST-BB-987 | I | `ReagentLotTraceabilityTests.CorrectLot_WithAReason` | URS-BB-757 / FRS-BB-875 |
| TEST-BB-988 | U | `ReagentRegisterPageTests.CorrectLot_IsPrefilled_AndNeedsAReason` | URS-BB-757 / FRS-BB-875 |
| TEST-BB-989 | I | `EquipmentServiceTests.Retire_AndRestore_WithAReason` | URS-BB-758 / FRS-BB-876 |
| TEST-BB-990 | U | `EquipmentPageTests.RetireAndStop_NeedAReason_AndRetiredOffersRestore` | URS-BB-758 / FRS-BB-876 |
| TEST-BB-991 | U | `EquipmentPageTests.RetiredEquipment_OffersRestore` | URS-BB-758 / FRS-BB-876 |
| TEST-BB-992 | I | `EquipmentServiceTests.Upcoming_ListsChecksDueWithinTheWindow` | URS-BB-759 / FRS-BB-877 |
| TEST-BB-993 | U | `EquipmentPageTests.ComingUp_SaysWhenNothingFallsDue` | URS-BB-759 / FRS-BB-877 |
| TEST-BB-994 | U | `EquipmentPageTests.ComingUp_ListsChecksDueSoon` | URS-BB-759 / FRS-BB-877 |
| TEST-BB-995 | U | `ResultValueTextTests.For_ReadsPanelsAsStaffDo` | URS-BB-760 / FRS-BB-878 |
| TEST-BB-996 | I | `CrossmatchSettingsTests.RepeatCrossmatch_AfterExpiry_OnALinkedSpecimen` | URS-BB-761 / FRS-BB-879 |
| TEST-BB-997 | U | `BloodOrderPreparationRuleTests.TypeAndScreenNotOrdered_SaysToOrderItOnTheTube` | URS-BB-761 / FRS-BB-879 |
| TEST-BB-998 | U | `TransfusionVitalsTests.Vitals_AreCheckedDescribedAndCompared` | URS-BB-762 / FRS-BB-880 |
| TEST-BB-999 | I | `Phase4IssuingTests.Bedside_RecordsVitalsBeforeAndAfter_AndRefusesATypo` | URS-BB-762 / FRS-BB-880 |
| TEST-BB-1000 | U | `InstrumentInterfaceTests.RuleEngine_GradesStayAsSent_AndAScoreConvertsOnce` | URS-BB-763 / FRS-BB-881 |
| TEST-BB-1001 | U | `RuleExpressionEvaluatorTests.NonNumericText_DoesNotCompareWithANumber` | URS-BB-763 / FRS-BB-881 |
| TEST-BB-1002 | I | `InstrumentInterfaceTests.EchoGrades_PostAsSent_AndDiscordantAntiD_IsFlagged` | URS-BB-763 / FRS-BB-881 |
| TEST-BB-1003 | U | `RhigLotRuleTests.Receive_AndUse` | URS-BB-764 / FRS-BB-882 |
| TEST-BB-1004 | I | `RhigLotServiceTests.Register_ChecksTheLotGiven` | URS-BB-764 / FRS-BB-882 |
| TEST-BB-1005 | I | `InterfaceTestCodeTranslationTests.NoEndpoint_TranslationsForAllInterfacesStillApply` | URS-BB-765 / FRS-BB-883 |
| TEST-BB-1006 | U | `ReagentRegisterPageTests.QcRun_ListsOpenLots_AndCountsRowsToRecord` | URS-BB-766 / FRS-BB-884 |
| TEST-BB-1007 | I | `ProductRetypeServiceTests.Receive_ScannedDin_IsStoredAsTheDin` | URS-BB-767 / FRS-BB-885 |
| TEST-BB-1008 | I | `InventoryServiceTests.Scan_DinThenProductCode_PicksTheDivision` | URS-BB-768 / FRS-BB-886 |
| TEST-BB-1009 | I | `InventoryServiceTests.Receive_RefusesALocationThatDoesNotTakeTheComponent` | URS-BB-769 / FRS-BB-887 |
| TEST-BB-1010 | U | `CrossmatchStatusNoticeTests.CrossmatchStatusNotice_NamesTheStatus` | URS-BB-770 / FRS-BB-888 |
| TEST-BB-1011 | U | `EnumTextTests.AntigenText_WritesAntigensAsWritten`, `EnumTextTests.EnumText_KeepsAcronyms` | URS-BB-771 / FRS-BB-889 |
| TEST-BB-1012 | U | `AntibodyIdentificationAssistEvaluatorTests.PatternProbability_IsFishersExact`, `AntibodyIdentificationAssistEvaluatorTests.Possible_StatesTheCellsAndProbability` | URS-BB-772 / FRS-BB-890 |
| TEST-BB-1013 | U | `DatElutionWorkupRuleTests.Grades_MustAgreeWithTheResult` | URS-BB-773 / FRS-BB-891 |
| TEST-BB-1014 | I | `EluateFindingTests.DatGrades_AreKept_AndMustMatchTheResult` | URS-BB-773 / FRS-BB-891 |
| TEST-BB-1015 | U | `ChartDatElutionTabTests.Tab_WithWorkups_RendersTheGrades` | URS-BB-774 / FRS-BB-892 |
| TEST-BB-1016 | I | `InventoryServiceTests.CoolerCheck_CatchesWrongAndUnissuedUnits_AndFinishingIsAudited` | URS-BB-775 / FRS-BB-893 |
| TEST-BB-1017 | I | `InstrumentInterfaceTests.PatientIdNotTheSpecimensPatient_IsNotPosted` | URS-BB-776 / FRS-BB-894, URS-BB-777 / FRS-BB-895 |
| TEST-BB-1018 | U, I | `ResultReleaseRuleTests.FinalResults_FollowTheFacilitySetting`, `ResultEhrUpdateTests.VerifyingAFirstResult_QueuesItAsFinal_UnlessTheFacilityTurnsItOff` | URS-BB-778 / FRS-BB-896 |
| TEST-BB-1019 | I | `ReportServiceTests.CrossmatchesAndTransfusionsByMonth_RunsAndTheViewHasTheMonth` | URS-BB-779 / FRS-BB-897 |
| TEST-BB-1020 | U | `ChartLookbackBannerTests.MergeOutcome_ShowsAfterThePanelCloses` | URS-BB-782 / FRS-BB-900 |
| TEST-BB-1021 | I | `DowntimePatientSummaryTests.AntibodyCard_StatesTheAntigenNegativeRequirement` | URS-BB-781 / FRS-BB-899 |
| TEST-BB-1022 | I | `BloodProductModificationServiceTests.Thaw_FromAFreezer_NeedsARefrigeratorForTheResult` | URS-BB-783 / FRS-BB-901 |
| TEST-BB-1023 | U | `CompatibleUnitSummaryTests.Note_NamesTheProducts` | URS-BB-784 / FRS-BB-902 |
| TEST-BB-1024 | I | `SupplierOrderTests.SpecialOrder_TakesAPatientSpecificLine` | URS-BB-785 / FRS-BB-903 |
| TEST-BB-1025 | I | `SeederTests.Seed_ProductsCarryTheAttributesTheirNamesState` | URS-BB-786 / FRS-BB-904 |
| TEST-BB-1026 | I | `CrossmatchSettingsTests.Crossmatch_ForAReservationWithoutAnOrder_JoinsTheOpenOrderOrSaysWhatToDo` | URS-BB-787 / FRS-BB-905 |
| TEST-BB-1027 | I | `ReactionInvestigationServiceTests.CultureSupplierAndSameDonationUnits_AreRecordedAndListed` | URS-BB-789 / FRS-BB-907 |
| TEST-BB-1028 | I | `ComplianceWorkflowTests.FindByDin_NamesProductAndLocation` | URS-BB-790 / FRS-BB-908 |
| TEST-BB-1029 | U | `ShiftHandoffItemsTests.WardRequests_AreHandedOverAsUrgent` | URS-BB-791 / FRS-BB-909 |
| TEST-BB-1030 | U, I | `RhigEvaluationRuleTests.GiveBy_FollowsTheFacilityWindow`, `RhigEvaluationServiceTests.Queue_ShowsGiveBy_FromTheFacilityWindow` | URS-BB-792 / FRS-BB-910 |
| TEST-BB-1031 | I | `ComplianceWorkflowTests.Deviations_NameTheirRelatedRecords` | URS-BB-794 / FRS-BB-912 |
| TEST-BB-1032 | I | `StorageTemperatureServiceTests.Excursion_SaysWhenUnitsWillBeQuarantined` | URS-BB-795 / FRS-BB-913 |
| TEST-BB-1033 | U | `ResultValueTextTests.For_ReadsPlainAboRhAsItsType` | URS-BB-797 / FRS-BB-915 |
| TEST-BB-1034 | U | `ReagentLotUseRuleTests.ReviewWindows_SurviveAPassingRepeat` | URS-BB-797 / FRS-BB-915 |
| TEST-BB-1035 | I | `AlertWorkflowTests.PassingRepeatQc_KeepsTheResultsToReview` | URS-BB-797 / FRS-BB-915 |
| TEST-BB-1036 | I | `Phase5Hl7Tests.OrmCancel_RefusedWhileUnitsReserved_KeepsReason_AndVerifiedLines` | URS-BB-798 / FRS-BB-916 |
| TEST-BB-1037 | U | `QuarantineReleaseRuleTests.LocationStillOutOfRange_WaitsForAnInRangeReading` | URS-BB-799 / FRS-BB-917 |
| TEST-BB-1038 | I | `InventoryServiceTests.QuarantineRelease_WaitsForTheLocationToBeInRange` | URS-BB-799 / FRS-BB-917 |
| TEST-BB-1039 | I | `InventoryServiceTests.QuarantineRelease_KeepsAReservedUnitReserved` | URS-BB-801 / FRS-BB-919 |
| TEST-BB-1040 | U | `ResultValueTextTests.For_ReadsPhasedCellsAsCellAndPhase` | URS-BB-802 / FRS-BB-920 |
| TEST-BB-1041 | U | `AstmParserTests.Simulator_PutsTheResultTimeAndInstrumentWhereTheEchoDoes` | URS-BB-803 / FRS-BB-921 |
| TEST-BB-1042 | I | `InstrumentInterfaceTests.InboundGroupResult_PostsInstrumentPendingVerification` | URS-BB-804 / FRS-BB-922 |
| TEST-BB-1043 | U | `AstmParserTests.InstrumentRun_ReadsAsAnalyzerAndCompletionTime` | URS-BB-804 / FRS-BB-922 |
| TEST-BB-1044 | I | `OverrideReviewTests.PendingOverride_NamesTheUnitAndPatient` | URS-BB-805 / FRS-BB-923 |
| TEST-BB-1045 | I | `Phase6PrintingTests.PrintSpecimenLabel_CreatesPrintedJobWithZplAndPayload`, `Phase6PrintingTests.PrintCompatibilityTag_BuildsPtagFromIssueRecord` | URS-BB-806 / FRS-BB-924 |
| TEST-BB-1046 | I | `DowntimePatientSummaryTests.DowntimeSheet_NamesAnUnverifiedTypeThatDisagrees` | URS-BB-807 / FRS-BB-925 |
| TEST-BB-1047 | I | `BloodOrderWorklistTests.Demo_HasAStatOrderToPrepare` | URS-BB-808 / FRS-BB-926 |
| TEST-BB-1048 | U | `CompetitorGapRuleTests.Worklist_CountsQcOnTheFacilityDay` | URS-BB-809 / FRS-BB-927 |
| TEST-BB-1049 | I | `EquipmentServiceTests.DueDates_CountTheFacilityDays` | URS-BB-809 / FRS-BB-927 |
| TEST-BB-1050 | U | `RhigLotRuleTests.Use_CountsTheExpiryDateOnTheFacilityCalendar` | URS-BB-810 / FRS-BB-928 |
| TEST-BB-1051 | I | `FacilityTimeZoneTests.FacilityDay_IsTheLocalCalendarDate` | URS-BB-810 / FRS-BB-928 |
| TEST-BB-1052 | I | `UniversalLookupTests.ReagentLot_IsFound_AndOpensReagentQc` | URS-BB-811 / FRS-BB-929 |
| TEST-BB-1053 | I | `ReactionWorkupServiceTests.PostTransfusionTube_TakesTheLabelIdentifiers` | URS-BB-812 / FRS-BB-930 |
| TEST-BB-1054 | I | `ExpiredSpecimenOrderTests.ReactionWorkup_OnAnExpiredTube_StaysOpenAndLinked` | URS-BB-813 / FRS-BB-931 |
| TEST-BB-1055 | U | `TubeFinishedTests.NextToEnter_PrefersTheSameTube_ThenTheSamePatient` | URS-BB-814 / FRS-BB-932 |
| TEST-BB-1056 | C | `TestLineCommentEditorTests.SaveComment_OnlyWhenTheTextChanged` | URS-BB-815 / FRS-BB-933 |
| TEST-BB-1057 | I | `StorageTemperatureServiceTests.OpenExcursion_SaysWhenBackInRange_AndTheDashboardCountsOnlyOngoing` | URS-BB-816 / FRS-BB-934 |
| TEST-BB-1058 | U | `ReadyToIssueFormCueTests.Notices_RepeatTheReadyToIssueMarks` | URS-BB-817 / FRS-BB-935 |
| TEST-BB-1059 | I | `Phase5Hl7Tests.AdtDateOfBirthChange_IsRaised_WithTheCurrentTubes` | URS-BB-818 / FRS-BB-936 |
| TEST-BB-1060 | I | `PatientServiceTests.Update_DateOfBirthChange_NeedsAReason_AndIsAlerted` | URS-BB-819 / FRS-BB-937 |
| TEST-BB-1061 | I | `SupplierOrderTests.SubmittedOrder_PastItsArrivalWindow_IsOverdue` | URS-BB-821 / FRS-BB-939 |
| TEST-BB-1062 | I | `Phase4IssuingTests.RecalledInTransit_IsFlagged_AndNotReceived` | URS-BB-822 / FRS-BB-940 |
| TEST-BB-1063 | I | `PatientServiceTests.PossibleDuplicatesOf_NamesTheOtherChart` | URS-BB-823 / FRS-BB-941 |
| TEST-BB-1064 | U | `VisualReportCompilerTests.DateRange_CountsWholeLocalDays_AndShowsLocalTimes` | URS-BB-826 / FRS-BB-944 |
| TEST-BB-1065 | I | `ReportServiceTests.MonthText_IsTheFacilityMonth` | URS-BB-827 / FRS-BB-945 |
| TEST-BB-1066 | U, I | `RhigEvaluationRuleTests.AgeText_HoursThenDays`, `RhigEvaluationServiceTests.Queue_ShowsGiveBy_FromTheFacilityWindow` | URS-BB-828 / FRS-BB-946 |
| TEST-BB-1067 | U | `InstrumentMessagesTests.SessionLog_HidesListenerStarts_KeepsProblems` | URS-BB-829 / FRS-BB-947 |
| TEST-BB-1068 | U | `InventoryDiscardExpiredTests.SecondVerifier_RequiredIsSaid_AndAScanWithoutOneIsNotSent`, `InventoryDiscardExpiredTests.SecondVerifier_NotRequired_IsSaid` | URS-BB-830 / FRS-BB-948 |
| TEST-BB-1069 | U | `DashboardHomeTests.ExpiredOnShelfNote_SaysOldestAndWhere` | URS-BB-831 / FRS-BB-949 |
| TEST-BB-1070 | U | `DashboardDueCountTests.CountHeldByWardRequest_LapsedOrExpiredButRequested` | URS-BB-832 / FRS-BB-950 |
| TEST-BB-1071 | U | `LocalTimeDisplayTests.Forms_TakeTimesInLocalTime` | URS-BB-833 / FRS-BB-951 |
| TEST-BB-1072 | U | `ReactionWorkupCompletenessRuleTests.Outstanding_ListsEveryStepStillDue` | URS-BB-834 / FRS-BB-952 |
| TEST-BB-1073 | I | `Phase5Hl7Tests.InboundAdt_VisitOfAnotherPatient_IsRefused` | URS-BB-835 / FRS-BB-953 |
| TEST-BB-1074 | I | `Phase5Hl7Tests.InboundOrm_OrderOfAnotherPatient_IsRefused` | URS-BB-836 / FRS-BB-954 |
| TEST-BB-1075 | U, I | `Hl7MapperTests.BpamMapper_TimestampsHonourTheOffsetAndSeconds`, `Phase5Hl7Tests.InboundRas_MergedMrn_RecordsOnTheSurvivingChart` | URS-BB-837 / FRS-BB-955 |
| TEST-BB-1076 | U | `ReagentQcResultBlockTests.KindText_ReadsAsWords` | URS-BB-839 / FRS-BB-957 |
| TEST-BB-1077 | U | `LookbackNotifyRuleTests.NotifyBy_FollowsTheFacilityDays` | URS-BB-841 / FRS-BB-959 |
| TEST-BB-1078 | U | `LookbackTraceTests.Trace_UnitsWithoutDin_AreNamed_NotReportedAsNoneFound` | URS-BB-842 / FRS-BB-960 |
| TEST-BB-1079 | U | `LocalTimeDisplayTests.DisplayServices_ShowLocalTime` | URS-BB-843 / FRS-BB-961 |
| TEST-BB-1080 | I | `RhigLotServiceTests.Receive_UsesTheFacilityDay` | URS-BB-844 / FRS-BB-962 |
| TEST-BB-1081 | U | `ShiftHandoffItemsTests.ReagentQcToDoAndToReview_AreHandedOver` | URS-BB-845 / FRS-BB-963 |
| TEST-BB-1082 | U | `ShiftHandoffItemsTests.SecondAboAndSupervisorQueue_AreHandedOver` | URS-BB-846 / FRS-BB-964 |
| TEST-BB-1083 | I | `InventoryServiceTests.CoolerCheck_CatchesWrongAndUnissuedUnits_AndFinishingIsAudited` | URS-BB-847 / FRS-BB-965 |
| TEST-BB-1084 | I | `DeviationServiceTests.UpdateStatus_RecordsRootCauseAndFdaReportability` | URS-BB-848 / FRS-BB-966 |
| TEST-BB-1085 | U | `EquipmentTestNoticeTests.For_NamesOutOfServiceAndOverdueEquipmentForListedTests` | URS-BB-849 / FRS-BB-967 |
| TEST-BB-1086 | I | `ReagentLotTraceabilityTests.ManualResult_RecordsEquipmentUsed_AndWarnsWhenOutOfService` | URS-BB-850 / FRS-BB-968 |
| TEST-BB-1087 | U | `LocalTimeDisplayTests.Today_IsNeverTheUtcDate` | URS-BB-852 / FRS-BB-970 |
| TEST-BB-1088 | I | `ReportServiceTests.ViewMonth_IsTheLocalMonth` | URS-BB-853 / FRS-BB-971 |
| TEST-BB-1089 | I | `Phase7BillingTests.CaptureForTransfusion_Completed_CreatesChargeFromCatalogAndRule` | URS-BB-854 / FRS-BB-972 |
| TEST-BB-1090 | U | `AntibodyCardFacilityTests.Card_NamesTheBloodBank_OrSaysItIsNotConfigured`, `AntibodyCardFacilityTests.Card_WithoutFacility_SaysItIsNotConfigured` | URS-BB-855 / FRS-BB-973 |
| TEST-BB-1091 | U | `Hl7MapperTests.FacilityLocalInterface_ReadsAndWritesLocalTimes` | URS-BB-856 / FRS-BB-974 |
| TEST-BB-1092 | I | `SeederTests.Seed_LookbackNotifyWithin_NotSetBecomes84`, `FacilityPolicyAwaitsEntryTests.AwaitsEntry_OnlyForDecidedSettingsStillAtTheirDefault` | URS-BB-857 / FRS-BB-975 |
| TEST-BB-1093 | I | `DeviationServiceTests.Close_MajorOrCritical_NeedsReportabilityDetermined` | URS-BB-858 / FRS-BB-976 |
| TEST-BB-1094 | U | `EquipmentTestNoticeTests.ForDevice_NamesChecksNeedingAction` | URS-BB-859 / FRS-BB-977 |
| TEST-BB-1095 | U, I | `ShipOutDetailsRuleTests.OutsideContainerRange_NamesTheRange`, `InventoryServiceTests.ShipOutByScan_OutsideTheContainerRange_IsRefused` | URS-BB-860 / FRS-BB-978 |
| TEST-BB-1096 | U, I | `DeliveryCompletionRuleTests.Evaluate_NeedsANoteOnlyWhenTheDeliveryDiffers`, `DeliveryServiceTests.Receive_RequiresOpenDeliveryLine_AndCountsUnits`, `DeliveryCompletionPageTests.ShortDelivery_NeedsANote_AndCompletedShowsIt`, `DeliveryCompletionPageTests.CompletedDelivery_ShowsTheDifferenceAndNote` | URS-BB-861 / FRS-BB-979 |
| TEST-BB-1097 | U, I | `InstrumentQcSampleTests.IsQc_MatchesTheInstrumentsPrefixes`, `InstrumentInterfaceTests.QcSample_IsFiledAsQc_NotAFailure` | URS-BB-862 / FRS-BB-980 |
| TEST-BB-1098 | U, I | `ResultTestedTimeRuleTests.Evaluate_KeepsTheTimeBetweenCollectionAndNow`, `TestWorklistTests.Save_TestedEarlier_KeepsTheTimeTested` | URS-BB-863 / FRS-BB-981 |
| TEST-BB-1099 | I | `ReactionInvestigationServiceTests.ImputabilityAndHemovigilanceReport_AreRecorded` | URS-BB-864 / FRS-BB-982 |
| TEST-BB-1100 | U, I | `ExpiredSpecimenBackEntryRuleTests.Evaluate_PatientTestsNeedAnOutage_CrossmatchesDoNot`, `TestWorklistTests.ExpiredSpecimen_PatientTest_BackEntered_OnlyForARecordedOutage`, `PatientAllocationTests.Crossmatch_PerformedEarlier_OnASinceExpiredSpecimen_IsRecordedAtThatTime`, `Phase4IssuingTests.Downtime_FilesAnIssueAndTransfusionAtThePaperTime_EvenAfterTheUnitExpired`, `TestResultEntryPanelTests.ExpiredSpecimenOnly_OffersBackEntry_WithTimeAndReason` | URS-BB-865 / FRS-BB-983 |
| TEST-BB-1101 | U, I | `TemperatureReadingDueRuleTests.IsDue_OnlyWithAnIntervalAndARange`, `StorageTemperatureServiceTests.Locations_MarkAReadingDue_UnderTheFacilityInterval`, `FacilityPolicyAwaitsEntryTests.AwaitsEntry_OnlyForDecidedSettingsStillAtTheirDefault` | URS-BB-866 / FRS-BB-984 |
| TEST-BB-1102 | I | `InventoryServiceTests.Quarantine_SaysHowLongHeld_AndWhenItExpires`, `SupervisorQueueServiceTests.List_WithInventoryRelease_IncludesQuarantineUnit` | URS-BB-867 / FRS-BB-985 |
| TEST-BB-1103 | U | `WrongStorageRuleTests.WrongStorage_NamesAComponentTheShelfDoesNotTake` | URS-BB-868 / FRS-BB-986 |
| TEST-BB-1104 | I | `SupervisorQueueServiceTests.List_WithInventoryRelease_IncludesMissingUnit_UntilLocated` | URS-BB-869 / FRS-BB-987 |
| TEST-BB-1105 | U | `CompatibleUnitSummaryTests.Note_CountsUnitsNotConfirmedAntigenNegativeApart`, `CrossmatchUnitOfferTests.Offer_IsReservedPlusCompatible_CountedOnce`, `CrossmatchUnitOfferTests.Offer_Wording_ForOneAndNone` | URS-BB-870 / FRS-BB-988 |
| TEST-BB-1106 | I | `InventoryServiceTests.Search_AntigenNegative_FindsOnlyUnitsTypedNegative` | URS-BB-871 / FRS-BB-989 |
| TEST-BB-1107 | I | `CompetitorGapWorkflowTests.ReagentQc_WithControls_NeedsEachControlEachDay` | URS-BB-872 / FRS-BB-990 |
| TEST-BB-1108 | U | `ExcursionQuarantineAlertTests.Now_CountsUnitsStillHeld_AndClearsWhenNone` | URS-BB-873 / FRS-BB-991 |
| TEST-BB-1109 | U | `ExpiredUnitsAlertTests.Now_CountsUnitsStillToRemove_AndClosesWhenNone` | URS-BB-874 / FRS-BB-992 |
| TEST-BB-1110 | I | `Hl7MessageSearchTests.Filter_FindsByTextTypeDirectionAndStatus` | URS-BB-875 / FRS-BB-993 |
| TEST-BB-1111 | I | `InstrumentMessageSearchTests.Filter_FindsBySpecimenPatientOrMessageText` | URS-BB-876 / FRS-BB-994 |
| TEST-BB-1112 | U, I | `DashboardQueueCatalogTests.Deviations_ForManagers_CountOpenAndNameCritical`, `DeviationServiceTests.OwnerAndDueDate_AreKept` | URS-BB-877 / FRS-BB-995 |
| TEST-BB-1113 | U | `PatientSearchTests.MatchesSearch_NameAsWritten_AndDateOfBirth` | URS-BB-878 / FRS-BB-996 |
| TEST-BB-1114 | I | `UniversalLookupTests.NameAndDateOfBirth_FindTheOnePatient`, `PatientSearchTests.MatchesSearch_NameAsWritten_AndDateOfBirth` | URS-BB-879 / FRS-BB-997 |
| TEST-BB-1115 | I | `Phase7BillingTests.IssueCharge_UnitReturnedUnused_IsFlaggedForReview` | URS-BB-880 / FRS-BB-998 |
| TEST-BB-1116 | I | `Phase6PrintingTests.ComponentLabel_NotForUnitsExpiredOrOutOfStock` | URS-BB-881 / FRS-BB-999 |
| TEST-BB-1117 | U | `ShiftHandoffItemsTests.StorageTemperature_AndOverdueDeviations_AreHandoffItems` | URS-BB-882 / FRS-BB-1000 |
| TEST-BB-1118 | I | `DowntimePatientSummaryTests.Sheet_CarriesPriorReactions_AndAnOpenWorkup` | URS-BB-883 / FRS-BB-1001 |
| TEST-BB-1119 | U | `MinimumStockRuleTests.GroupText_AndCovers_IncludeRh` | URS-BB-884 / FRS-BB-1002 |
| TEST-BB-1120 | I | `MinimumStockOpenOrdersTests.Minimum_ForORhNegative_CountsOnlyThoseUnits` | URS-BB-884 / FRS-BB-1002 |
| TEST-BB-1121 | U | `RushTurnaroundRuleTests.Notice_OnlyForUnverifiedRushTestsPastASetTarget` | URS-BB-885 / FRS-BB-1003 |
| TEST-BB-1122 | I | `TestWorklistTests.PendingWorklist_MarksRushTestsPastTheTurnaroundTarget` | URS-BB-885 / FRS-BB-1003 |
| TEST-BB-1123 | U | `PatientDeathRuleTests.Indicator_ReadsPid30_ThenPid29` | URS-BB-886 / FRS-BB-1004 |
| TEST-BB-1124 | I | `Phase5Hl7Tests.AdtDeath_IsRecorded_AndRaisedWithTheReservedUnits` | URS-BB-886 / FRS-BB-1004 |
| TEST-BB-1125 | U | `PatientPickerLabelTests.PickerLabel_MarksADeceasedPatient` | URS-BB-887 / FRS-BB-1005 |
| TEST-BB-1126 | U | `InstrumentQcSampleSummaryTests.Results_ReadEachResultRecord` | URS-BB-888 / FRS-BB-1006 |
| TEST-BB-1127 | I | `MotherInfantTests.Infant_IsOfferedTheMothersAntigenNegativeRequirements` | URS-BB-889 / FRS-BB-1007 |
| TEST-BB-1128 | U | `DashboardDueCountTests.ReactionsNote_SaysHowLongTheOldestHasBeenOpen` | URS-BB-891 / FRS-BB-1009 |
| TEST-BB-1129 | I | `SupplierOrderTests.SpecialOrder_TakesAPatientSpecificLine` | URS-BB-892 / FRS-BB-1010 |
| TEST-BB-1130 | I | `InventoryServiceTests.Receive_RefusesAnUnknownType` | URS-BB-893 / FRS-BB-1011 |
| TEST-BB-1131 | I | `Phase4IssuingTests.StartTransfusion_NeedsConsentConfirmation_WhenTheFacilityRequiresIt` | URS-BB-894 / FRS-BB-1012 |
| TEST-BB-1132 | U | `TransfusionConsentRuleTests.Evaluate_BlocksOnlyWhenRequiredAndNotConfirmed` | URS-BB-894 / FRS-BB-1012 |
| TEST-BB-1133 | U | `ShiftHandoffItemsTests.LookbackNotifications_AreAHandoffItem_AndAHomeCard` | URS-BB-895 / FRS-BB-1013 |
| TEST-BB-1134 | U | `UrgencyStatementRuleTests.Outstanding_AndValidate` | URS-BB-896 / FRS-BB-1014 |
| TEST-BB-1135 | I | `Phase4IssuingTests.UrgencyStatement_IsListedUntilRecorded` | URS-BB-896 / FRS-BB-1014 |
| TEST-BB-1136 | U | `RequestedVolumeRuleTests.Validate`, `RequestedVolumeRuleTests.Label_NamesTheVolume` | URS-BB-897 / FRS-BB-1015 |
| TEST-BB-1137 | I | `BloodOrderWorklistTests.OrdersToPrepare_AreListedWithWhatIsStillNeeded` | URS-BB-897 / FRS-BB-1015 |
| TEST-BB-1138 | U | `ProductOrderQuantityRuleTests.Read` | URS-BB-898 / FRS-BB-1016 |
| TEST-BB-1139 | I | `Phase5Hl7Tests.OrmForABloodProduct_CreatesABloodOrder` | URS-BB-898 / FRS-BB-1016 |
| TEST-BB-1140 | I | `ReportServiceTests.OverridesReport_SaysWhetherThePhysicianStatementWasReceived` | URS-BB-899 / FRS-BB-1017 |
| TEST-BB-1141 | I | `ReportServiceTests.RhigReport_ListsEvaluationsAndDoses` | URS-BB-900 / FRS-BB-1018 |
| TEST-BB-1142 | I | `ResultLifecycleTests.VerifiedNeonatalType_RecordsThePatientsType` | URS-BB-901 / FRS-BB-1019 |
| TEST-BB-1143 | I | `ResultLifecycleTests.VerifiedNeonatalType_RecordsThePatientsType` | URS-BB-902 / FRS-BB-1020 |
| TEST-BB-1144 | U | `PatientTypingTestRuleTests.Is` | URS-BB-902 / FRS-BB-1020 |
| TEST-BB-1145 | I | `MotherInfantTests.Merge_MovesLookbackAndMtp_AndUnmergeMovesThemBack` | URS-BB-903 / FRS-BB-1021 |
| TEST-BB-1146 | I | `MotherInfantTests.Merge_MovesLookbackAndMtp_AndUnmergeMovesThemBack` | URS-BB-904 / FRS-BB-1022 |
| TEST-BB-1147 | U | `StorageLocationStatusTests.WithStatus` | URS-BB-905 / FRS-BB-1023 |
| TEST-BB-1148 | U | `ExcursionQuarantineAlertTests.NowOncePerLocation_KeepsOneAlertPerLocation` | URS-BB-906 / FRS-BB-1024 |
| TEST-BB-1149 | U | `OnScreenMessageTimeTests.OnScreenRuleMessages_UseLocalTime` | URS-BB-907 / FRS-BB-1025 |
| TEST-BB-1150 | U | `OutboundMessageRouteTests.Carries` | URS-BB-908 / FRS-BB-1026 |
| TEST-BB-1151 | I | `Hl7OutboundWaitingTests.ResultsInterfaceOnly_DoesNotTakeCharges` | URS-BB-908 / FRS-BB-1026 |
| TEST-BB-1152 | I | `Hl7OutboundWaitingTests.DisabledInterface_StopsSending` | URS-BB-909 / FRS-BB-1027 |
| TEST-BB-1153 | U | `EquipmentTestNoticeTests.ForResult_LeavesOutOfServiceEquipmentOut` | URS-BB-910 / FRS-BB-1028 |
| TEST-BB-1154 | U | `RetypeQueueOrderTests.Sort_PutsSoonestExpiringFirst_AndOutdatedLast`, `RetypeQueueOrderTests.Notes_SayTimeLeftAndTimeWaiting` | URS-BB-911 / FRS-BB-1029 |
| TEST-BB-1155 | U | `CompetitorGapRuleTests.Worklist_SaysWhatEachUnreviewedQcWas_AndWhenTheLotLastHadQc` | URS-BB-912 / FRS-BB-1030 |
| TEST-BB-1156 | U | `IssuedUnitWhereaboutsTests.Text_SaysWhereTheUnitWent_AndWhetherTheWardReceivedIt` | URS-BB-913 / FRS-BB-1031 |
| TEST-BB-1157 | I | `SpecimenStorageTests.ReceivedTubes_NotYetStored_AreListedUntilStored` | URS-BB-914 / FRS-BB-1032 |
| TEST-BB-1158 | I | `InventoryServiceTests.ListOnHold_SurfacesProductAndHoldReason` | URS-BB-915 / FRS-BB-1033 |
| TEST-BB-1159 | I, U | `SupervisorQueueServiceTests.List_WithInventoryRelease_IncludesUnitOnHold_UntilReleased`, `DashboardQueueCatalogTests.SupervisorNote_NamesTheItemsWithADeadlineOrAReview`, `SupervisorQueueRuleTests.KindSortOrder_PutsAntibodyReviewFirst` | URS-BB-916 / FRS-BB-1034 |
| TEST-BB-1160 | U, I | `RecentPregnancyRuleTests.Evaluate_AllowsAPastDate_RefusesFutureOrBeforeBirth`, `RecentPregnancyRuleTests.ToUtc_IsNowForToday_AndTheStartOfAnEarlierLocalDay`, `PatientServiceTests.Update_RecordsThePregnancyDate_AndRefusesAnImpossibleOne` | URS-BB-917 / FRS-BB-1035 |
| TEST-BB-1161 | I | `ReportServiceTests.ReagentQcReport_ListsEveryReading` | URS-BB-918 / FRS-BB-1036 |
| TEST-BB-1162 | I | `ReportServiceTests.EquipmentCheckReport_ListsEveryCheck` | URS-BB-919 / FRS-BB-1037 |
| TEST-BB-1163 | U | `InstrumentFailureRowsTests.Rows_GiveTheReason_AndNameARepeatedFailure` | URS-BB-920 / FRS-BB-1038 |
| TEST-BB-1164 | U | `OpenDeliveryStatusTests.Text_SaysWhatIsLeft_OrThatItIsReadyToComplete` | URS-BB-921 / FRS-BB-1039 |
| TEST-BB-1165 | U | `ShiftHandoffItemsTests.UnitsToRetype_AreAHandoffItem_AndAHomeCard` | URS-BB-922 / FRS-BB-1040 |
| TEST-BB-1166 | U | `ShiftHandoffItemsTests.DeliveriesToComplete_AreAHandoffItem_AndOpenDeliveriesAHomeCard` | URS-BB-923 / FRS-BB-1041 |
| TEST-BB-1167 | U | `ShiftHandoffItemsTests.TubesToStore_AreAHandoffItem_AndAHomeCard` | URS-BB-924 / FRS-BB-1042 |
| TEST-BB-1168 | U | `MaternalDeliveryRuleTests.Unrecorded_NamesALinkedBirthWithNoPregnancyRecorded` | URS-BB-925 / FRS-BB-1043 |
| TEST-BB-1169 | I | `InterfaceTestCodeTranslationTests.LisOwnOrderCode_FilesAsItCame_AndIsNotListedAsUnmapped` | URS-BB-926 / FRS-BB-1044 |
| TEST-BB-1170 | U, I | `InstrumentInterpretationValueTests.IsLocal_RecognisesLisInterpretations`, `InstrumentInterfaceTests.ScreenInterpretation_InLisForm_IsNotListedAsUnmapped` | URS-BB-927 / FRS-BB-1045 |
| TEST-BB-1171 | U | `IssueRunTests.UnitAwaitingRetype_IsNotOfferedForRoutineIssue_AndSaysWhy` | URS-BB-928 / FRS-BB-1046 |
| TEST-BB-1172 | I | `ProductRetypeServiceTests.PendingRetype_ReservedUnit_SaysForWhom_AndComesFirst` | URS-BB-929 / FRS-BB-1047 |
| TEST-BB-1173 | U | `RetypeListParityTests.RetypeList_ShowsReservedPatient_Expiry_AndWaiting` | URS-BB-930 / FRS-BB-1048 |
| TEST-BB-1174 | U | `ShiftHandoffItemsTests.UnitsToRetype_AreAHandoffItem_AndAHomeCard` | URS-BB-931 / FRS-BB-1049 |
| TEST-BB-1175 | U | `ShiftHandoffItemsTests.SupplierOrders_NotSentOrLate_AreAHomeCard` | URS-BB-932 / FRS-BB-1050 |
| TEST-BB-1176 | U | `UntypedPatientAllocationRuleTests.Evaluate_AllowsOnlyUnitsThatSuitAnyRecipient` | URS-BB-933 / FRS-BB-1051 |
| TEST-BB-1177 | I, U | `PatientAllocationTests.ListCompatibleUnits_UntypedPatient_OffersGroupORedCellsOnly`, `CompatibleUnitSummaryTests.Note_UntypedPatient_SaysTheUnitsSuitAnyRecipient` | URS-BB-934 / FRS-BB-1052 |
| TEST-BB-1178 | I | `PatientAllocationTests.ListCompatibleUnits_OmitsUnitStillReservedForAnotherPatient` | URS-BB-935 / FRS-BB-1053 |
| TEST-BB-1179 | U | `BloodUnitSupplierLabelTests.WithReservation_NamesThePatient` | URS-BB-936 / FRS-BB-1054 |
| TEST-BB-1180 | I | `DowntimePatientSummaryTests.ReservedUnit_AwaitingRetype_IsMarkedOnTheSheet` | URS-BB-937 / FRS-BB-1055 |
| TEST-BB-1181 | U | `ShiftHandoffItemsTests.UnitsToRetype_AreAHandoffItem_AndAHomeCard` | URS-BB-938 / FRS-BB-1056 |
| TEST-BB-1182 | I | `Phase4IssuingTests.ReactionList_CountsThePatientsUnitsOutOrReserved` | URS-BB-939 / FRS-BB-1057 |
| TEST-BB-1183 | U | `ExpirationPlausibilityRuleTests.Evaluate_RefusesAnImplausibleYear`, `ExpirationPlausibilityRuleTests.LabelExpiration_ResolvingToTheLastCentury_IsRefused` | URS-BB-940 / FRS-BB-1058 |
| TEST-BB-1184 | U | `ExpirationProductParserTests.Expiration_CenturyDigit_ZeroIs2000s_NineIs1900s`, `ExpirationProductParserTests.RepairStoredEncoding_RewritesCenturyTwoAndTheDemoForm`, `ExpirationPlausibilityRuleTests.LabelExpiration_ReadWithTheIccbbaCentury_IsPlausible` | URS-BB-941 / FRS-BB-1059 |
| TEST-BB-1185 | U | `ReactionWorkupProgressTests.Text_ListsWhatIsRecordedAndWhatIsLeft` | URS-BB-942 / FRS-BB-1060 |
| TEST-BB-1186 | I | `ReactionInvestigationServiceTests.ListDtos_NoTypeOnFile_ChecksTheRepeatPatientTypeAgainstTheUnit` | URS-BB-943 / FRS-BB-1061 |
| TEST-BB-1187 | I | `RhigEvaluationServiceTests.Evaluation_IsRecorded_Completed_AndThenFixed` | URS-BB-944 / FRS-BB-1062 |
| TEST-BB-1188 | I | `InventoryServiceTests.CoolerCheck_CatchesWrongAndUnissuedUnits_AndFinishingIsAudited` | URS-BB-945 / FRS-BB-1063 |
| TEST-BB-1189 | U | `InstrumentMessagePatientTextTests.For_QcSampleIsNotShownAsAPatient` | URS-BB-946 / FRS-BB-1064 |
| TEST-BB-1190 | U | `BloodOrderWaitTextTests.Text_SaysHowLongTheOrderHasWaited` | URS-BB-947 / FRS-BB-1065 |
| TEST-BB-1191 | U | `BloodOrderWaitTextTests.Text_SaysHowLongTheOrderHasWaited` | URS-BB-948 / FRS-BB-1066 |
| TEST-BB-1192 | U | `LoadingStateSourceTests.MinimumStock_SaysLoadingBeforeSayingNoneConfigured` | URS-BB-949 / FRS-BB-1067 |
| TEST-BB-1193 | U | `LoadingStateSourceTests.IssuingWorklists_DoNotShowEmptyBeforeTheyAreRead` | URS-BB-950 / FRS-BB-1068 |
| TEST-BB-1194 | U | `LoadingStateSourceTests.EmptyBoards_SayLoadingBeforeNone` | URS-BB-951 / FRS-BB-1069 |
| TEST-BB-1195 | U | `LoadingStateSourceTests.InventoryBoards_DoNotShowEmptyBeforeTheyAreRead` | URS-BB-952 / FRS-BB-1070 |
| TEST-BB-1196 | U | `LoadingStateSourceTests.QualityAndSupplyLists_SayLoadingOrFailedBeforeNone` | URS-BB-953 / FRS-BB-1071 |
| TEST-BB-1197 | U | `CrossmatchMethodOptionTests.For_ElectronicIsUnavailableWhenTheFacilityHasItOff` | URS-BB-954 / FRS-BB-1072 |
| TEST-BB-1198 | U | `ReadablePolicyKeysTests.EveryPolicyThePagesRead_IsReadable` | URS-BB-955 / FRS-BB-1073 |
| TEST-BB-1199 | I | `Hl7OutboundWaitingTests.BillingQueue_SaysWhyAChargesDftHasNotGone` | URS-BB-956 / FRS-BB-1074 |
| TEST-BB-1200 | I | `SupervisorQueueReagentQcTests.FailedAndUnreviewedQc_WaitOnTheSupervisorQueue`, `SupervisorQueueKindQueryTests.KindFromQuery_MatchesAKnownKind_AnyCase` | URS-BB-957 / FRS-BB-1075 |
| TEST-BB-1201 | U | `DashboardQueueCatalogTests.SupervisorNote_NamesTheItemsWithADeadlineOrAReview`, `DashboardQueueCatalogTests.ReagentQc_ForResultEntry_NamesFailedAndOverdue` | URS-BB-958 / FRS-BB-1076 |
| TEST-BB-1202 | U | `ShiftHandoffItemsTests.ResultsTestedWhileQcWasFailing_StayAfterTheQcPasses` | URS-BB-959 / FRS-BB-1077 |
| TEST-BB-1203 | U | `DashboardQueueCatalogTests.ReagentQc_ForResultEntry_NamesFailedAndOverdue`, `ShiftHandoffItemsTests.ResultsTestedWhileQcWasFailing_StayAfterTheQcPasses` | URS-BB-960 / FRS-BB-1078 |
| TEST-BB-1204 | U, I | `QcReviewTextTests.AboRh_NamesTheLotUnderReview`, `AlertWorkflowTests.PassingRepeatQc_KeepsTheResultsToReview` | URS-BB-961 / FRS-BB-1079 |
| TEST-BB-1205 | I | `AlertWorkflowTests.PassingRepeatQc_KeepsTheResultsToReview` | URS-BB-962 / FRS-BB-1080 |
| TEST-BB-1206 | I | `DowntimeReconciliationTests.GetSnapshot_CountsOpenWorkAndReportsChain` | URS-BB-963 / FRS-BB-1081 |
| TEST-BB-1207 | U | `LoadingStateSourceTests.OutsideAntibodyReports_SayLoadingBeforeNone` | URS-BB-964 / FRS-BB-1082 |
| TEST-BB-1208 | I | `SpecimenStorageTests.ReceivedTubes_NotYetStored_AreListedUntilStored` | URS-BB-965 / FRS-BB-1083 |
| TEST-BB-1209 | U | `VisualReportCompilerTests.AggregateColumn_IsHeadedFromItsAlias` | URS-BB-966 / FRS-BB-1084 |
| TEST-BB-1210 | I | `ReactionInvestigationServiceTests.PatientList_FlagsAReactionUnderInvestigation` | URS-BB-967 / FRS-BB-1085 |
| TEST-BB-1211 | I | `ReactionInvestigationServiceTests.PatientList_FlagsAReactionUnderInvestigation` | URS-BB-968 / FRS-BB-1086 |
| TEST-BB-1212 | U | `AlertLocalTimeTests.AlertMessages_GiveLocalTimes` | URS-BB-969 / FRS-BB-1087 |
| TEST-BB-1213 | U | `UnitQuarantineReasonTextTests.QuarantineReason_IsShownInWords` | URS-BB-970 / FRS-BB-1088 |
| TEST-BB-1214 | U | `EnumWordsOnScreenTests.StatusAndKindColumns_ShowWords` | URS-BB-971 / FRS-BB-1089 |
| TEST-BB-1215 | I, U | `PatientAllocationTests.Allocate_Rbc_OrdersCxm_AndListsReserved`, `CrossmatchCueLinkTests.ReservedUnitCrossmatchCue_LinksWhereToGo` | URS-BB-972 / FRS-BB-1090 |
| TEST-BB-1216 | U | `CrossmatchCueLinkTests.ReservedUnitCrossmatchCue_LinksWhereToGo` | URS-BB-973 / FRS-BB-1091 |
| TEST-BB-1217 | U | `ElapsedTextTests.FromMinutes_ReadsAtAGlance` | URS-BB-974 / FRS-BB-1092 |
| TEST-BB-1218 | U | `MtpIdleRuleTests.IdleTime_RunsFromTheLastIssue_AndZeroIsOff` | URS-BB-975 / FRS-BB-1093 |
| TEST-BB-1219 | U | `ReactionDatTextTests.For_ListsThePatientsReactionDats` | URS-BB-976 / FRS-BB-1094 |
| TEST-BB-1220 | U | `AntibodyCardQcReviewTests.AntibodyCard_WarnsWhenTheTypeIsUnderQcReview` | URS-BB-977 / FRS-BB-1095 |
| TEST-BB-1221 | I | `AlertWorkflowTests.PassingRepeatQc_KeepsTheResultsToReview` | URS-BB-978 / FRS-BB-1096 |
| TEST-BB-1222 | U | `TestHistoryQcReviewTests.TestHistory_MarksAResultUnderQcReview` | URS-BB-979 / FRS-BB-1097 |
| TEST-BB-1223 | U | `AuditEntityTypeWordsTests.AuditEntityTypes_AreShownInWords` | URS-BB-980 / FRS-BB-1098 |
| TEST-BB-1224 | U | `LocalTimeSourceTests.RemainingStaffTexts_GiveLocalTime` | URS-BB-981 / FRS-BB-1099 |
| TEST-BB-1225 | U | `MessageRawTextTests.ForDisplay_PutsEachSegmentOnItsOwnLine` | URS-BB-982 / FRS-BB-1100 |
| TEST-BB-1226 | I | `UnmappedAlreadyLisCodeTests.OpenOrderCodeThatIsAnLisCode_IsMarked` | URS-BB-983 / FRS-BB-1101 |
| TEST-BB-1227 | U | `DashboardQueueCatalogTests.UnmappedNote_NamesThoseAlreadyLisCodes` | URS-BB-984 / FRS-BB-1102 |
| TEST-BB-1228 | U | `ExmChecklistFoldTests.ExmChecklist_IsFoldedWhileTheFacilityHasItOff` | URS-BB-985 / FRS-BB-1103 |
| TEST-BB-1229 | U | `InfantNoMotherNoteTests.InfantChart_SaysNoMotherIsLinked` | URS-BB-986 / FRS-BB-1104 |
| TEST-BB-1230 | I | `DowntimePatientSummaryTests.InfantRow_NamesTheMothersAntibodies` | URS-BB-987 / FRS-BB-1105 |
| TEST-BB-1231 | I | `PatientListFlagsTests.PatientList_ShowsTheMothersAntibodiesOnTheInfant` | URS-BB-988 / FRS-BB-1106 |
| TEST-BB-1232 | I | `PatientListFlagsTests.PatientList_ShowsTheMothersAntibodiesOnTheInfant` | URS-BB-989 / FRS-BB-1107 |
| TEST-BB-1233 | I | `BloodOrderWorklistTests.InfantOrder_ShowsTheMothersAntibodies` | URS-BB-990 / FRS-BB-1108 |
| TEST-BB-1234 | D | `WrongStorageRuleTests.WrongStorageSummary_SaysToDiscardExpiredUnits` | URS-BB-991 / FRS-BB-1109 |
| TEST-BB-1235 | I | `CompetitorGapWorkflowTests.ReagentQc_ReviewerMustDiffer_AndWorklistClearsAfterReview` | URS-BB-992 / FRS-BB-1110 |
| TEST-BB-1236 | I | `Phase4IssuingTests.ListReadyToIssue_ShowsTheMothersAntibodiesForAnInfant` | URS-BB-993 / FRS-BB-1111 |
| TEST-BB-1237 | U | `InstrumentFailureNextStepTests.For_NamesTheNextStepAndWhereToDoIt` | URS-BB-994 / FRS-BB-1112 |
| TEST-BB-1238 | D | `LookbackRecallRuleTests.StillInStock_NamesUnheldComponentsOnAShelf` | URS-BB-995 / FRS-BB-1113 |
| TEST-BB-1239 | I | `SeederTests.Seed_PendingRetypeWorklist_IncludesRetDemoUnits` | URS-BB-996 / FRS-BB-1114 |
| TEST-BB-1240 | U | `UnitLookbackNotificationsTests.OpenFor_ListsOpenNotificationsForTheUnitsDonation` | URS-BB-997 / FRS-BB-1115 |
| TEST-BB-1241 | U | `Hl7OutboundWaitingPageTests.WaitingMessages_AreListedWithWhy` | URS-BB-998 / FRS-BB-1116 |
| TEST-BB-1242 | U | `AntibodyWorkupOpenForTests.OpenWorkups_SayHowLongTheyHaveBeenOpen` | URS-BB-999 / FRS-BB-1117 |
| TEST-BB-1243 | U | `SupplierOrderArrivalTextTests.Line_SaysHowLateAnOverdueArrivalIs` | URS-BB-1000 / FRS-BB-1118 |
| TEST-BB-1244 | U | `RhigEventAgeTextTests.For_SaysHowLongAgoTheEventWasWhileRhigIsDue` | URS-BB-1001 / FRS-BB-1119 |
| TEST-BB-1245 | U | `StorageReadingTextTests.LastReading_SaysItsAgeAndFlagsStorageNeverRead` | URS-BB-1002 / FRS-BB-1120 |
| TEST-BB-1246 | I | `SupervisorQueueReagentQcTests.FailedAndUnreviewedQc_WaitOnTheSupervisorQueue` | URS-BB-1003 / FRS-BB-1121 |
| TEST-BB-1247 | U | `SpecimenChoiceTextTests.For_WordsExpiredAndUsableTubes` | URS-BB-1004 / FRS-BB-1122 |
| TEST-BB-1248 | U | `AppBreadcrumbIdTests.IdPages_NameWhatTheyAre` | URS-BB-1005 / FRS-BB-1123 |
| TEST-BB-1249 | D | `VerificationDeadlineRuleTests.AnEnteredResult_FromBeforeExpiry_IsAllowedAnExpiredSpecimen` | URS-BB-1006 / FRS-BB-1124 |
| TEST-BB-1250 | I | `TestWorklistTests.PendingWorklist_ResultEnteredInDate_VerifiesAfterExpiry` | URS-BB-1006 / FRS-BB-1124 |
| TEST-BB-1251 | I | `ExpiredSpecimenOrderTests.UnverifiedResult_KeepsTheOrderOpen` | URS-BB-1006 / FRS-BB-1124 |
| TEST-BB-1252 | I | `DowntimeEpisodeTests.List_CountsPaperResultsTestedInsideTheOutage` | URS-BB-1007 / FRS-BB-1125 |
| TEST-BB-1253 | A | `ExpiredUnitsAlertTests.Now_MovesTheOldLinkToDiscardExpired` | URS-BB-1008 / FRS-BB-1126 |
| TEST-BB-1254 | U | `OverdueTextTests.Badge_SaysHowLongOverdue` | URS-BB-1009 / FRS-BB-1127 |
| TEST-BB-1255 | I | `MinimumStockOpenOrdersTests.OpenOrders_LeaveOutLinesCoveredByReservedOrIssuedUnits` | URS-BB-1010 / FRS-BB-1128 |
| TEST-BB-1256 | U | `ReservationEndedTextTests.For_SaysWhenAReservationHasEnded` | URS-BB-1011 / FRS-BB-1129 |
| TEST-BB-1257 | I | `PatientTimelineTests.AboRhResult_DisagreeingWithTheTypeOnFile_NeedsAttention` | URS-BB-1012 / FRS-BB-1130 |
| TEST-BB-1258 | I | `SpecimenTimelineTests.DisagreeingAboRh_NeedsAttention_OnTheSpecimenHistory` | URS-BB-1013 / FRS-BB-1131 |
| TEST-BB-1259 | U | `WardReceiptTimingTextTests.For_SaysWhenIssuedAndHowLate` | URS-BB-1014 / FRS-BB-1132 |
| TEST-BB-1260 | U | `WardReceiptTimingTextTests.BeforeStart_SaysWhenIssuedAndReceived` | URS-BB-1015 / FRS-BB-1133 |
| TEST-BB-1261 | U | `PregnancySectionTests.RecentPregnancy_IsNotOfferedOnAnInfantsChart` | URS-BB-1016 / FRS-BB-1134 |
| TEST-BB-1262 | U | `RhigInfantChartTests.InfantChart_OffersOnlyOtherExposure` | URS-BB-1017 / FRS-BB-1135 |
| TEST-BB-1263 | U | `InstrumentAdminListSourceTests.InstrumentList_NamesFieldMapsAndTranslations` | URS-BB-1018 / FRS-BB-1136 |
| TEST-BB-1264 | U | `Hl7SetupEmptyTests.NoInterfaces_SaysWhatIsWaiting` | URS-BB-1019 / FRS-BB-1137 |
| TEST-BB-1265 | I | `UnmappedAlreadyLisCodeTests.OpenValueNowTranslated_SaysWhatItTranslatesTo` | URS-BB-1020 / FRS-BB-1138 |
| TEST-BB-1266 | D | `UnitOnlyTestRuleTests.IsUnitOnly_NamesUnitTests` | URS-BB-1021 / FRS-BB-1139 |
| TEST-BB-1267 | A | `VisualReportCompilerTests.CodeNameColumn_ReadsInWords_AfterFilteringOnTheStoredValue` | URS-BB-1022 / FRS-BB-1140 |
| TEST-BB-1268 | A | `VisualReportCompilerTests.CodeNameColumn_ReadsInWords_AfterFilteringOnTheStoredValue` | URS-BB-1023 / FRS-BB-1141 |
| TEST-BB-1269 | I | `ReportServiceTests.OverridesReport_SaysWhetherThePhysicianStatementWasReceived` | URS-BB-1024 / FRS-BB-1142 |
| TEST-BB-1270 | I | `ReportServiceTests.LookbackReport_NamesTheUnitAndOpenedDate` | URS-BB-1025 / FRS-BB-1143 |
| TEST-BB-1271 | I | `ReportServiceTests.DeviationsReport_NamesTheRelatedRecordAndFollowUp` | URS-BB-1026 / FRS-BB-1144 |
| TEST-BB-1272 | A | `PossibleDuplicateFlagsTests.EachChartInAPair_NamesTheOther`, `PossibleDuplicateFlagsTests.LinkText_CountsThePairs` | URS-BB-1027 / FRS-BB-1145 |
| TEST-BB-1273 | U | `TubePullListTests.NotStoredTube_CanBePickedToDiscard` | URS-BB-1028 / FRS-BB-1146 |
| TEST-BB-1274 | D | `IssueAuthorizerTextTests.OverrideAuthorizer_ThenMtpCaller_ThenNothing` | URS-BB-1029 / FRS-BB-1147 |
| TEST-BB-1275 | I | `DemoTransfusionConsistencyTests.MtpIssueWithoutOverride_NamesThePhysicianWhoCalledTheProtocol` | URS-BB-1029 / FRS-BB-1147 |
| TEST-BB-1276 | I | `ReportServiceTests.OverridesReport_SaysWhoAuthorized` | URS-BB-1030 / FRS-BB-1148 |
| TEST-BB-1277 | A | `DashboardQueueCatalogTests.EquipmentCard_CountsAndNamesEquipmentOutOfService` | URS-BB-1031 / FRS-BB-1149 |
| TEST-BB-1278 | I | `BloodOrderWorklistTests.OrdersToPrepare_AreListedWithWhatIsStillNeeded` | URS-BB-1032 / FRS-BB-1150 |
| TEST-BB-1279 | A | `InstrumentRuleTraceViewTests.Rows_ReadTheTrace_AndCountRepeats`, `InstrumentRuleTraceViewTests.Rows_AreEmpty_ForNoTraceOrUnexpectedText` | URS-BB-1033 / FRS-BB-1151 |
| TEST-BB-1280 | A | `WorklistSpecimenExpiryTextTests.Note_OnlyForAnExpiredSpecimenWithNothingEntered` | URS-BB-1034 / FRS-BB-1152 |
| TEST-BB-1281 | A | `WorklistSpecimenExpiryTextTests.Note_ReactionWorkup_MayUseTheExpiredTube` | URS-BB-1034 / FRS-BB-1152 |
| TEST-BB-1282 | A | `WorklistSpecimenExpiryTextTests.PhasedScreenPanel_ReadsAsReadings` | URS-BB-1035 / FRS-BB-1153 |
| TEST-BB-1284 | A | `TimeOutBoardTextTests.BoardText_SaysWhatTheWindowMeans` | URS-BB-1036 / FRS-BB-1154 |
| TEST-BB-1285 | I | `InventoryServiceTests.Quarantine_SaysHowLongHeld_AndWhenItExpires` | URS-BB-1037 / FRS-BB-1155 |
| TEST-BB-1286 | I | `InventoryServiceTests.ListDiscrepancy_NamesTheStorageLocation` | URS-BB-1038 / FRS-BB-1156 |
| TEST-BB-1287 | U | `ExpectedInboundOverdueTests.OverdueUnit_SaysHowLong` | URS-BB-1039 / FRS-BB-1157 |
| TEST-BB-1288 | I | `UtilizationServiceTests.ByProduct_CountsIssuesTransfusionsReturnsAndDiscards` | URS-BB-1040 / FRS-BB-1158 |
| TEST-BB-1289 | I | `UniversalLookupTests.DeviationReference_OpensTheDeviation` | URS-BB-1041 / FRS-BB-1159 |
| TEST-BB-1290 | I | `UniversalLookupTests.InstrumentSampleWithNoSpecimen_OpensItsMessages` | URS-BB-1042 / FRS-BB-1160 |
| TEST-BB-1291 | I | `UniversalLookupTests.PackingListAndInboundShipment_AreFound` | URS-BB-1043 / FRS-BB-1161 |
| TEST-BB-1292 | I | `UniversalLookupTests.Hl7ControlId_OpensTheMessages` | URS-BB-1044 / FRS-BB-1162 |
| TEST-BB-1293 | I | `UniversalLookupTests.EquipmentAndStorageCodes_AreFound` | URS-BB-1045 / FRS-BB-1163 |
| TEST-BB-1294 | U | `ReservationEndedTextTests.For_SaysWhenAReservationHasEnded` | URS-BB-1046 / FRS-BB-1164 |
| TEST-BB-1295 | I | `PatientTimelineTests.PanelResult_ReadsAsReadings_AndStatusInWords` | URS-BB-1047 / FRS-BB-1165 |
| TEST-BB-1296 | I | `PatientTimelineTests.SafetyEvents_AreCritical_AndChangedRecords_NeedAttention` | URS-BB-1048 / FRS-BB-1166 |
| TEST-BB-1297 | D | `LookbackLocationTextTests.Location_OnlyForUnitsInStorage` | URS-BB-1049 / FRS-BB-1167 |
| TEST-BB-1298 | U | `LookbackTraceTests.Trace_IssueAndTransfusion_ReadInWords` | URS-BB-1050 / FRS-BB-1168 |
| TEST-BB-1299 | U | `LinkedDeviationsStatusTests.LinkedDeviation_StatusReadsInWords` | URS-BB-1051 / FRS-BB-1169 |
| TEST-BB-1300 | U | `AntigenResultTextTests.AntigenResult_ReadsInWords` | URS-BB-1052 / FRS-BB-1170 |
| TEST-BB-1301 | U | `SupplierOrderArrivalTextTests.Line_SaysHowLateAnOverdueArrivalIs` | URS-BB-1053 / FRS-BB-1171 |
| TEST-BB-1302 | U | `UnmappedMessageLinkTests.Href_OpensTheMessageWhereItCameIn` | URS-BB-1054 / FRS-BB-1172 |
| TEST-BB-1303 | I | `ReportServiceTests.IssuedAndTransfusedReport_ShowsTheIssueStatus` | URS-BB-1055 / FRS-BB-1173 |
| TEST-BB-1304 | I | `ReportServiceTests.TestTurnaround_StoredTube_CountsFromTheOrder` | URS-BB-1056 / FRS-BB-1174 |
| TEST-BB-1305 | D, I | `BloodOrderTurnaroundRuleTests.FirstReady_ReadyByNeededBy_AndMinutes`, `ReportServiceTests.BloodOrderTurnaround_MinutesToFirstUnit_ByPriority` | URS-BB-1057 / FRS-BB-1175 |
| TEST-BB-1306 | U | `BlockReasonVisibleTests.BlockedLine_ShowsWhy` | URS-BB-1058 / FRS-BB-1176 |
| TEST-BB-1307 | A | `ReadyToIssueFormCueTests.Reasons_ListTheBadgesNotices` | URS-BB-1059 / FRS-BB-1177 |
| TEST-BB-1308 | U | `BlockReasonVisibleTests.AboRhDiscrepancy_ShowsTheDetail` | URS-BB-1060 / FRS-BB-1178 |
| TEST-BB-1309 | U | `QcReviewHeaderDetailTests.UnderQcReview_NamesTheLotInView` | URS-BB-1061 / FRS-BB-1179 |
| TEST-BB-1310 | U | `InstrumentFailureNextStepTests.NotOrdered_OnAnExpiredSpecimen_SaysToResolve` | URS-BB-1062 / FRS-BB-1180 |
| TEST-BB-1311 | I | `ProductRetypeServiceTests.PendingList_UnitWithNoRetypeRow_NamesTheTestToUse` | URS-BB-1063 / FRS-BB-1181 |
| TEST-BB-1312 | U | `Hl7ErrorQueueTests.ErroredCopy_SaysWhichMessageApplied` | URS-BB-1064 / FRS-BB-1182 |
| TEST-BB-1313 | U | `CrossmatchMissingTextTests.Missing_JoinsWithAnd_AndNamesTheLatestExpiredSpecimen` | URS-BB-1065 / FRS-BB-1183 |
| TEST-BB-1314 | U | `SupervisorQueueRuleTests.FirstBadge_SaysWhyForTheKind` | URS-BB-1066 / FRS-BB-1184 |
| TEST-BB-1315 | I | `AlertWorkflowTests.PassingRepeatQc_KeepsTheResultsToReview` | URS-BB-1066 / FRS-BB-1184 |
| TEST-BB-1316 | U | `ReactionBedsideReportTextTests.For_JoinsWhatWasDoneAndSeen` | URS-BB-1067 / FRS-BB-1185 |
| TEST-BB-1317 | U | `CoolerCheckNoteTextTests.For_WritesOutWhatTheCheckFound` | URS-BB-1068 / FRS-BB-1186 |
| TEST-BB-1318 | U | `CountPartsTextTests.Summary_LeavesOutZeroCounts` | URS-BB-1069 / FRS-BB-1187 |
| TEST-BB-1319 | I | `DowntimePatientSummaryTests.Sheet_SaysAMassiveTransfusionProtocolIsActive` | URS-BB-1070 / FRS-BB-1188 |
| TEST-BB-1320 | I | `SpecimenStorageTests.NotStoredList_SaysWhichTubesAreKept` | URS-BB-1071 / FRS-BB-1189 |
| TEST-BB-1321 | I | `MinimumStockOpenOrdersTests.OnHand_LeavesOutUnitsReservedForPatients` | URS-BB-1072 / FRS-BB-1190 |
| TEST-BB-1322 | U | `SupplierOrderDraftTextTests.Draft_SaysNotSent_HowLong_AndForWhom` | URS-BB-1073 / FRS-BB-1191 |
| TEST-BB-1323 | U | `DashboardHomeTests.ZeroCount_WithANote_IsNotClear` | URS-BB-1074 / FRS-BB-1192 |
| TEST-BB-1324 | U | `AvailableStockTextTests.ReservedNote_CountsUnitsReservedForPatients` | URS-BB-1075 / FRS-BB-1193 |
| TEST-BB-1325 | I | `ReportServiceTests.ReactionsReport_CarriesWhatHemovigilanceNeeds` | URS-BB-1076 / FRS-BB-1194 |
| TEST-BB-1326 | U | `SpecialRequirementCategoryRuleTests.MetUnitRequirements_NamesTheOnesTheUnitMeets` | URS-BB-1077 / FRS-BB-1195 |
| TEST-BB-1327 | I | `Phase4IssuingTests.ListReadyToIssue_MarksUnmetSpecialRequirementWithoutOfferingIssue` | URS-BB-1078 / FRS-BB-1196 |
| TEST-BB-1328 | U | `MotherCandidatesTests.From_OffersPossibleMothersByName` | URS-BB-1079 / FRS-BB-1197 |
| TEST-BB-1329 | U | `SavedTimeTextTests.Local_ShowsSavedUtcTimesInLocalTime` | URS-BB-1080 / FRS-BB-1198 |
| TEST-BB-1330 | U | `CountVerbTests.For_AgreesWithTheCount` | URS-BB-1081 / FRS-BB-1199 |
| TEST-BB-1331 | U | `AntibodyIdentificationAssistEvaluatorTests.Possible_SaysWhetherThePatientIsTypedForTheAntigen` | URS-BB-1082 / FRS-BB-1200 |
| TEST-BB-1332 | I | `AntibodyIdentificationWorkupTests.PatientTyping_RefreshesOpenWorkupAssistance` | URS-BB-1083 / FRS-BB-1201 |
| TEST-BB-1333 | I | `AntibodyIdentificationWorkupTests.OpeningWorkup_AfterPatientTyped_RefreshesAssistance` | URS-BB-1084 / FRS-BB-1202 |
| TEST-BB-1334 | U | `UnitProductTextTests.For_NamesTheProduct` | URS-BB-1085 / FRS-BB-1203 |
| TEST-BB-1335 | U | `InstrumentLastMessageTextTests.For_SaysWhenTheLastMessageArrived` | URS-BB-1086 / FRS-BB-1204 |
| TEST-BB-1336 | U | `SpecimenWindowBannerTests.For_SaysWhyAndForHowLong` | URS-BB-1087 / FRS-BB-1205, URS-BB-1088 / FRS-BB-1206 |
| TEST-BB-1337 | I | `SpecimenWindowTests.Window_NamesARecentTransfusion` | URS-BB-1088 / FRS-BB-1206 |
| TEST-BB-1338 | U | `ProductHistoryReactionTests.DocumentTransfusion_OnlyWhileTheIssueIsOut` | URS-BB-1089 / FRS-BB-1207 |
| TEST-BB-1339 | U | `CoolerMissingTextTests.For_NamesTheMissingUnitOnItsRow` | URS-BB-1090 / FRS-BB-1208 |
| TEST-BB-1340 | U | `IssuedRecalledBadgeTests.IssuedUnits_ShowTheCoolerCheck_AndTheMissingUnit` | URS-BB-1091 / FRS-BB-1209 |
| TEST-BB-1341 | U | `TemplateTests.LabelTimes_AreLocalWithTheirZone` | URS-BB-1092 / FRS-BB-1210 |
| TEST-BB-1342 | I | `Phase4IssuingTests.UrgencyStatement_IsListedUntilRecorded` | URS-BB-1093 / FRS-BB-1211 |
| TEST-BB-1343 | I | `PatientTimelineTests.MassiveTransfusionProtocol_IsOnTheTimeline` | URS-BB-1094 / FRS-BB-1212 |
| TEST-BB-1344 | U | `MtpChartBannerTests.For_SaysTheProtocolIsOpen` | URS-BB-1095 / FRS-BB-1213 |
| TEST-BB-1345 | I | `PatientServiceTests.PossibleDuplicatePairs_SayWhatEachChartHolds` | URS-BB-1096 / FRS-BB-1214 |
| TEST-BB-1346 | U | `ShiftHandoffItemsTests.UnreviewedFailedQc_IsNamedAndUrgent` | URS-BB-1097 / FRS-BB-1215 |
| TEST-BB-1347 | I | `ComplianceWorkflowTests.ListOpenNotifications_IncludesPending_AndOmitsCompleted` | URS-BB-1098 / FRS-BB-1216 |
| TEST-BB-1348 | U | `AntibodyWordingSourceTests.ScreenTimes_AreNotLabelledUtc` | URS-BB-1099 / FRS-BB-1217 |
| TEST-BB-1349 | I | `AlertWorkflowTests.PassingRepeatQc_KeepsTheResultsToReview` | URS-BB-1100 / FRS-BB-1218 |
| TEST-BB-1350 | U, I | `StorageReadingTextTests.IntervalNotSet_IsSaid`, `StorageTemperatureServiceTests.Locations_MarkAReadingDue_UnderTheFacilityInterval` | URS-BB-1101 / FRS-BB-1219 |
| TEST-BB-1351 | I | `TestWorklistTests.PendingWorklist_MarksRushTestsPastTheTurnaroundTarget` | URS-BB-1102 / FRS-BB-1220 |
| TEST-BB-1352 | U | `MedicalDirectorSettingsTests.Decision_IsAFacilitySetting_DefaultingToTheDecisionMade` | URS-BB-1103 / FRS-BB-1221 |
| TEST-BB-1353 | U | `MedicalDirectorSettingsTests.FdaReportability_FollowsTheSetting` | URS-BB-1103 / FRS-BB-1221 |
| TEST-BB-1354 | U | `MedicalDirectorSettingsTests.ReactionUnderInvestigation_FollowsTheSetting` | URS-BB-1103 / FRS-BB-1221 |
| TEST-BB-1356 | U | `MedicalDirectorSettingsTests.ExpiredSpecimenAllowances_FollowTheSettings` | URS-BB-1103 / FRS-BB-1221 |
| TEST-BB-1357 | U | `EmergencyPreSpecimenRuleTests.Gate_EmergencyBeforeSpecimen_Off_KeepsTheSpecimenHardStop` | URS-BB-1103 / FRS-BB-1221 |
| TEST-BB-1358 | I | `DeviationServiceTests.Close_FollowsTheFacilityReportabilitySetting` | URS-BB-1103 / FRS-BB-1221 |
| TEST-BB-1359 | U | `MedicalDirectorSettingsTests.ListSettings_AreCheckedAndUsed` | URS-BB-1103 / FRS-BB-1221 |
| TEST-BB-1360 | U | `MedicalDirectorSettingsTests.ReceiptRangeAndExpiredIdentification_FollowTheSettings` | URS-BB-1103 / FRS-BB-1221 |
| TEST-BB-1361 | U | `MedicalDirectorSettingsTests.InactivePatient_FollowsTheSetting` | URS-BB-1103 / FRS-BB-1221 |
| TEST-BB-1362 | U | `MedicalDirectorSettingsTests.PaperResultsAndReceivedSpecimens_FollowTheSettings` | URS-BB-1103 / FRS-BB-1221 |
| TEST-BB-1363 | I | `InterfaceTransfusionAuthorizationTests.Document_UnitNoLongerIssued_IsHeldWhenTheFacilityChooses` | URS-BB-1103 / FRS-BB-1221 |
| TEST-BB-1364 | U | `ReadyToIssueFormCueTests.Reasons_IncludeASecondAboStillDue` | URS-BB-1104 / FRS-BB-1222 |
| TEST-BB-1365 | I | `CompetitorGapWorkflowTests.OverdueDisposition_LeavesOutAUnitRecordedMissing` | URS-BB-1105 / FRS-BB-1223 |
| TEST-BB-1366 | I | `SupervisorQueueServiceTests.List_WithInventoryRelease_IncludesMissingUnit_UntilLocated` | URS-BB-1106 / FRS-BB-1224 |
| TEST-BB-1367 | I | `ReportServiceTests.AntibodiesReport_ListsThePatientAntibodyRecord` | URS-BB-1107 / FRS-BB-1225 |
| TEST-BB-1368 | I | `ReportServiceTests.SpecialRequirementsReport_ListsEachRequirement` | URS-BB-1108 / FRS-BB-1226 |
| TEST-BB-1369 | U | `IssuedRecalledBadgeTests.DocumentTransfusionLink_ForAUnitNotReceived_OpensWardReceipt` | URS-BB-1109 / FRS-BB-1227 |
| TEST-BB-1370 | I | `BloodOrderWorklistTests.OpenReaction_IsNamedOnTheOrder` | URS-BB-1110 / FRS-BB-1228 |
| TEST-BB-1371 | I | `InventoryServiceTests.Transfer_RefusesAThawedUnitIntoAFreezer` | URS-BB-1111 / FRS-BB-1229 |
| TEST-BB-1372 | U | `WrongStorageRuleTests.ThawedUnitInAFreezer_IsWrongStorage` | URS-BB-1112 / FRS-BB-1230 |
| TEST-BB-1373 | U | `DashboardHomeTests.TemperatureReadings_NotTracked_IsNotClear` | URS-BB-1113 / FRS-BB-1231 |
| TEST-BB-1374 | U | `DashboardHomeTests.TubesDueForDiscard_NotTracked_IsNotClear` | URS-BB-1114 / FRS-BB-1232 |
| TEST-BB-1375 | U, I | `SpecimenDiscardRuleTests.Evaluate_KeepsANeededTube_AndAsksForAReasonWhenEarly`, `SpecimenStorageTests.NotStoredList_SaysWhichTubesAreKept` | URS-BB-1115 / FRS-BB-1233 |
| TEST-BB-1376 | U, I | `SpecimenDiscardRuleTests.Evaluate_KeepsANeededTube_AndAsksForAReasonWhenEarly`, `SpecimenStorageTests.NotStoredList_SaysWhichTubesAreKept` | URS-BB-1116 / FRS-BB-1234 |
| TEST-BB-1377 | I | `SpecimenDiscardTests.KeptTube_IsNotDueForDiscard` | URS-BB-1117 / FRS-BB-1235 |
| TEST-BB-1378 | U | `ReactionWorkupCompletenessRuleTests.Outstanding_ListsEveryStepStillDue`, `ReactionWorkupRulesTests.CloseGate_NamesTheNextMissingStep_InOrder` | URS-BB-1118 / FRS-BB-1236 |
| TEST-BB-1379 | I | `ReactionInvestigationServiceTests.PatientList_FlagsAReactionUnderInvestigation` | URS-BB-1119 / FRS-BB-1237 |
| TEST-BB-1380 | U | `RhigQueueSuggestionTests.Queue_ShowsTheSuggestion` | URS-BB-1120 / FRS-BB-1238 |
| TEST-BB-1381 | U, I | `UtilizationRuleTests.AboveCtTarget_FollowsTheTarget`, `UtilizationServiceTests.Report_CarriesTheCtRatioTarget`, `UtilizationTargetTests.Row_MarksAboveTarget` | URS-BB-1121 / FRS-BB-1239 |
| TEST-BB-1382 | U | `ReagentRegisterPageTests.UnlinkedReagents_AreNamed` | URS-BB-1122 / FRS-BB-1240 |
| TEST-BB-1383 | I, U | `SeederTests.Seed_PopulatesReferenceAndDemoData_AndIsIdempotent`, `IsbtReceiveDefaultsTests.ManualEntry_PrefillsNoCodes` | URS-BB-1123 / FRS-BB-1241 |
| TEST-BB-1384 | U | `EnumTextTests.EnumText_KeepsAcronyms` | URS-BB-1124 / FRS-BB-1242 |
| TEST-BB-1385 | U, I | `OrderActionAttachableTests.IsOrderAttachable_CoversPatientOrderedModifications`, `BloodProductModificationServiceTests.ApplySingle_HappyPath_RetiresSourceAndCreatesResult` | URS-BB-1125 / FRS-BB-1243 |
| TEST-BB-1386 | U | `AdminNavMenuTests.AdminMenu_IsGroupedByTask_AndLinksEveryAdminPage` | URS-BB-1126 / FRS-BB-1244 |
| TEST-BB-1387 | U | `AdminProductsListTests.ProductList_ReadsInWords` | URS-BB-1127 / FRS-BB-1245 |
| TEST-BB-1388 | U | `EnumTextTests.EnumText_ReadsAsWords` | URS-BB-1128 / FRS-BB-1246 |
| TEST-BB-1389 | U | `EnumTextTests.EnumText_ReadsAsWords` | URS-BB-1129 / FRS-BB-1247 |
| TEST-BB-1390 | U | `OptionWordingSourceTests.PageOptions_AreNotCodeNames` | URS-BB-1130 / FRS-BB-1248 |
| TEST-BB-1391 | U | `AdminCopyTests.CopyProduct_OpensAPrefilledNewDraft`, `AdminCopyTests.CopyRule_OpensAPrefilledNewDraft` | URS-BB-1131 / FRS-BB-1249 |
| TEST-BB-1392 | U | `ModificationExpirationRuleTests.Freeze_IsNotCappedAtTheLiquidExpiration_OthersAre` | URS-BB-1132 / FRS-BB-1250 |
| TEST-BB-1393 | U | `ReflexTriggerValuesTests.Known_AndWarning` | URS-BB-1133 / FRS-BB-1251 |
| TEST-BB-1394 | U | `StandardGradesTests.StandardGrades_IncludeMixedField` | URS-BB-1134 / FRS-BB-1252 |
| TEST-BB-1395 | U | `MissingStandardGradesTests.MissingStandardGrades_NamesOnlyWhatIsLacking`, `SubtestMissingGradesTests.List_NamesMissingStandardGrades_AndAddKeepsExistingChoices` | URS-BB-1135 / FRS-BB-1253 |
| TEST-BB-1396 | U | `IsbtOneCodeTests.AddOneCode_ImportsASingleLicensedRow` | URS-BB-1136 / FRS-BB-1254 |
| TEST-BB-1397 | U, I | `PoolComponentsTests.Components_RoundTrip_Summarize_AndDetectMixed`, `BloodProductModificationServiceTests.Pool_HappyPath_CreatesSingleResultAndRetiresAllSources` | URS-BB-1137 / FRS-BB-1255 |
| TEST-BB-1398 | U | `FreezeDatingWordingTests.BuilderPages_SayAFreezeIsNotCapped` | URS-BB-1138 / FRS-BB-1256 |
| TEST-BB-1399 | U | `BuilderLinkTests.BuilderPage_LinksItsBuildingBlocks` | URS-BB-1139 / FRS-BB-1257 |
| TEST-BB-1400 | U | `ModificationResultStorageRuleTests.Problem_FollowsWhetherTheResultIsFrozen` | URS-BB-1140 / FRS-BB-1258 |
| TEST-BB-1401 | U | `ReflexTriggerValuesTests.AboRhKeys_AreSuggestedAsMatched` | URS-BB-1141 / FRS-BB-1259 |
| TEST-BB-1402 | U, I | `TestRetirementImpactRuleTests.Warnings_NameEachUse`, `AdminConfigTests.Deactivate_NamesWhatStillUsesTheTest` | URS-BB-1142 / FRS-BB-1260 |
| TEST-BB-1403 | U, I | `ProductRetirementImpactRuleTests.Warnings_NameEachUse`, `ProductCatalogAuthorizationTests.Deactivate_NamesWhatStillUsesTheProduct` | URS-BB-1143 / FRS-BB-1261 |
| TEST-BB-1404 | U, I | `PanelPartRetirementImpactRuleTests.Warnings_NameThePanelsUsingIt`, `SubtestAndGrouperAdminTests.Subtest_Deactivate_NamesThePanelsUsingIt` | URS-BB-1144 / FRS-BB-1262 |
| TEST-BB-1405 | I | `AdminCatalogTests.SpecimenType_Deactivate_NamesTestsPreferringIt` | URS-BB-1145 / FRS-BB-1263 |
| TEST-BB-1406 | I | `AdminCatalogTests.BloodAttribute_Deactivate_NamesTestsAndRequirementsUsingIt` | URS-BB-1146 / FRS-BB-1264 |
| TEST-BB-1407 | U | `OptionWordingSourceTests.PageMarkup_DoesNotPrintEnumFieldsRaw` | URS-BB-1147 / FRS-BB-1265 |
| TEST-BB-1408 | U | `AdminHomeGroupsTests.Cards_AreGroupedLikeTheMenu` | URS-BB-1148 / FRS-BB-1266 |
| TEST-BB-1409 | U | `TestGrouperMemberPickerTests.MemberPicker_NamesTests_AndTogglesAsButtons` | URS-BB-1149 / FRS-BB-1267 |
| TEST-BB-1410 | U | `ProductAttributePickerTests.AttributePicker_NamesAttributes_AndTogglesAsButtons`, `ClickableElementSourceTests.ClickHandlers_AreOnButtonsOrLinks` | URS-BB-1150 / FRS-BB-1268 |
| TEST-BB-1411 | U | `OrderActionWordingTests.EveryAttachableType_IsNamed` | URS-BB-1151 / FRS-BB-1269 |
| TEST-BB-1412 | U | `ModifyProductsWordingTests.Introduction_NamesEveryModificationType` | URS-BB-1152 / FRS-BB-1270 |
| TEST-BB-1413 | U | `TestValueTypeHelpTests.Help_ExplainsEveryValueType` | URS-BB-1153 / FRS-BB-1271 |
| TEST-BB-1414 | I | `ReactionWorkupServiceTests.Attach_RefusesTheWrongTube_AnUnchosenGroup_AndAClosedCase` | URS-BB-1154 / FRS-BB-1272 |
| TEST-BB-1415 | I | `BloodProductModificationServiceTests.Pool_MixedAbo_AllowedOnlyWhenTheCryoTargetAllowsIt` | URS-BB-1155 / FRS-BB-1273 |
| TEST-BB-1416 | U | `MixedAboPoolCompatibilityTests.MixedPool_IsCheckedAgainstEachComponent_AndFailsClosedWithoutThem`, `MixedAboPoolCompatibilityTests.PoolGroup_AndEligibility_FollowTheSetting`, `MixedAboPoolCompatibilityTests.Mixed_IsNotATypingChoice`, `IssueGateTests.MixedPool_IsCheckedByComponent_AndFailsClosedEvenInAnEmergency`, `AboCheckRoutingSourceTests.UnitChecks_UseEvaluateUnit` | URS-BB-1156 / FRS-BB-1274 |
| TEST-BB-1417 | U | `PoolMixNoteTests.PoolMixNote_NamesTheMixAndTheResult` | URS-BB-1157 / FRS-BB-1275 |
| TEST-BB-1418 | U | `ExceptionOverrideCodesSourceTests.EveryOverrideLookup_IsListedInOverrideCodes` | URS-BB-1158 / FRS-BB-1276 |
| TEST-BB-1419 | U | `ModificationRuleListSourceTests.RuleList_ShowsProductNamesUnderCodes` | URS-BB-1159 / FRS-BB-1277 |
| TEST-BB-1420 | U | `ComboBoxNoMatchSourceTests.NoMatch_IsShownForClearableLists_AndTheUnitPickerNamesItsScope` | URS-BB-1160 / FRS-BB-1278 |
| TEST-BB-1421 | U | `ModifyChoiceSourceTests.ModificationChoice_NamesTheTargetProduct` (choice list and step 3's New product) | URS-BB-1161 / FRS-BB-1279 |
| TEST-BB-1422 | U | `IrradiatorChoiceSourceTests.IrradiatorField_SuggestsOnlyIrradiators` | URS-BB-1162 / FRS-BB-1280 |
| TEST-BB-1423 | I | `BloodProductModificationServiceTests.Reason_IsRequiredByDefault_AndOptionalWhenTheFacilityTurnsItOff` | URS-BB-1163 / FRS-BB-1281 |
| TEST-BB-1425 | U | `SubtestMissingGradesTests.List_NamesMissingStandardGrades_AndAddKeepsExistingChoices` (summary and Add to all) | URS-BB-1165 / FRS-BB-1283 |
| TEST-BB-1426 | U | `PhaseAndInterpretationTests.CheckCell_ValidatingAnUnknownPhase_IsWarned` | URS-BB-1166 / FRS-BB-1284 |
| TEST-BB-1427 | U | `ProductIsbtCodeSourceTests.ProductIsbtCode_SuggestsTheLoadedCatalog_AndNamesTheMatch` (Products in tick 62, Product Billing in tick 65) | URS-BB-1167 / FRS-BB-1285 |
| TEST-BB-1428 | U | `ProductNotesSourceTests.ProductNoteFields_AreLabelledAsNotes_AndNothingReadsThem` (ticks 63–64) | URS-BB-1168 / FRS-BB-1286 |
| TEST-BB-1429 | D, I | `SpecimenExpirationOverrideRuleTests.Extension_IsApprovedOrRefused_AndAnUnchangedExpirationNeedsNoNewOverride`, `SpecimenExpirationExtensionTests.Extension_NeedsTheMedicalDirector_AndIsRefusedWhenTheFacilityTurnsItOff`, `SpecimenExpirationExtensionTests.ExpiredTube_CanBeExtendedByTheMedicalDirector_AndGoesBackToReceived` | URS-BB-1169 / FRS-BB-1287 |
| TEST-BB-1430 | I | `SpecimenDiscardTests.AutoDiscard_RecordsDueTubesAsDiscarded_OnlyWhenTheFacilityTurnsItOn` | URS-BB-1169 / FRS-BB-1287 |
| TEST-BB-1431 | A | `FacilityPolicyDescriptionTests.PolicyRow_ShowsTheCatalogDescription_NotTheStoredCopy` (loop 3 tick 71) | URS-BB-1170 / FRS-BB-1288 |
| TEST-BB-1432 | D | `FacilityPolicyCategoryTests.EachCategory_IsSpelledOneWay` (loop 3 tick 72) | URS-BB-1171 / FRS-BB-1289 |
| TEST-BB-1433 | D, I | `TransportContainerRuleTests.Packing_OutOfRange_IsRefused_AndQuarantinesTheUnits`, `Phase4IssuingTests.MtpPack_OutOfRangeTemperature_IsRefused_AndTheUnitsAreQuarantined`, `InventoryServiceTests.ShipOutByScan_OutOfRangePackingTemperature_IsRefused_AndQuarantinesTheUnit` | URS-BB-1172 / FRS-BB-1290 |
| TEST-BB-1434 | U | `OrderCancellationSystemReasonTests.SystemReason_IsMarked_OnlyOnItsRow` | URS-BB-1173 / FRS-BB-1291 |
| TEST-BB-1435 | U | `BloodSuppliersIntroTests.Intro_ReadsPlainly` | URS-BB-1174 / FRS-BB-1292 |
| TEST-BB-1436 | D | `IsbtFrozenStorageRuleTests.MayBeFrozen_ReadsTheStatedStorage` | URS-BB-1175 / FRS-BB-1293 |
| TEST-BB-1437 | D, I | `TransportContainerRuleTests.Packing_ContainerWithNoRange_IsRefused`, `InventoryServiceTests.ShipOutByScan_ContainerNotSetUpOrWithoutRange_IsRefused_AndTheUnitStays` | URS-BB-1176 / FRS-BB-1294 |
| TEST-BB-1438 | U | `ReactionCatalogEmptyNoteTests.EmptyList_IsNamed_OnlyOnItsTab` | URS-BB-1177 / FRS-BB-1295 |
| TEST-BB-1439 | I | `SeederTests.Seed_ModificationChargeCodes_CarryMatchingCpt_AndCorrectTheEarlierSeed` | URS-BB-1178 / FRS-BB-1296 |
| TEST-BB-1440 | U | `ChargeRulesPageTests.Page_LinksEveryBillingMap_AndExplainsTheFallback` | URS-BB-1179 / FRS-BB-1297 |
| TEST-BB-1441 | U | `SingleTriggerBillingTests.SingleTriggerMaps_HaveNoTriggerColumn` | URS-BB-1180 / FRS-BB-1298 |
| TEST-BB-1442 | U | `SingleTriggerBillingTests.ProductBilling_IntroNamesBothTriggers` | URS-BB-1181 / FRS-BB-1299 |
| TEST-BB-1443 | U | `InventoryLocationsEditReasonTests.EditForm_HasTheReason_AndSatelliteIsSaidOnce` | URS-BB-1182 / FRS-BB-1300 |
| TEST-BB-1444 | U | `ValidatedConfigEditReasonTests.EditForms_HaveTheReason` | URS-BB-1183 / FRS-BB-1301 |
| TEST-BB-1445 | I | `OrderingLocationHl7Tests.InboundCode_KeepsTheNameAndMapping_AndAnUnknownCodeAddsABlankNamedLocation` | URS-BB-1184 / FRS-BB-1302 |
| TEST-BB-1446 | U | `ReferencePanelTests.ReferencePanels_AreNamedApartFromHelp_AndTheInstrumentOneScrollsIntoView` | URS-BB-1185 / FRS-BB-1303 |
| TEST-BB-1447 | U | `RolesAndSqlReferenceTests.SecurityLevel_IsExplained_AndTheSqlReferenceScrollsIntoView` | URS-BB-1186 / FRS-BB-1304 |
| TEST-BB-1448 | U | `ExceptionsReferenceOnlyTests.ReferenceOnlyStop_HasNoLevelOrOverrideSetting` | URS-BB-1187 / FRS-BB-1305 |
| TEST-BB-1450 | I | `SeederTests.Seed_BaseCompatibilityRow_IsDescribedInWords_AndOnlyTheEarlierSeedTextIsReworded` | URS-BB-1189 / FRS-BB-1307 |
| TEST-BB-1451 | U | `CrossmatchSettingsValidatorTests.Validate_ElectronicTestUsedAsSerologicDefault_IsHardStop` | URS-BB-1190 / FRS-BB-1308 |
| TEST-BB-1452 | U | `CrossmatchSettingsChoicesTests.SerologicAndElectronicLists_LeaveEachOtherOut` | URS-BB-1190 / FRS-BB-1309 |
| TEST-BB-1453 | U | `PtagLayoutTitleTests.PtagPage_IsHeadedLikeItsMenuEntry` | URS-BB-1191 / FRS-BB-1310 |
| TEST-BB-1454 | I | `AntibodyPanelLotAdminTests.UpdateDetails_OnALotInUse_CorrectsNameAndExpiry_WithAReason` | URS-BB-1192 / FRS-BB-1311 |
| TEST-BB-1455 | U | `AntigramImportPageTests.EditDetails_OpensNameExpiryAndReason` | URS-BB-1192 / FRS-BB-1311 |
| TEST-BB-1456 | U | `AntibodyPanelLotAdminRuleTests.EditDetails_NeedsNameReasonAndPermission` | URS-BB-1192 / FRS-BB-1311 |
| TEST-BB-1457 | I | `AntibodyPanelLotAdminTests.RenameManufacturer_KeepsCode_AndLotsShowTheNewName` | URS-BB-1193 / FRS-BB-1312 |
| TEST-BB-1458 | U | `AntibodyPanelManufacturerAdminRuleTests.Rename_NeedsNameAndReason` | URS-BB-1193 / FRS-BB-1312 |
| TEST-BB-1459 | U | `AntigramImportPageTests.RenameManufacturer_OpensNameAndReason` | URS-BB-1193 / FRS-BB-1312 |
| TEST-BB-1460 | U | `ConfigHistoryPanelTitleTests.SpecimenTypeHistory_NamesTheType_AndScrollsIntoView` | URS-BB-1194 / FRS-BB-1313 |
| TEST-BB-1461 | U | `PhasesHelpTests.PhasesHowItWorks_ExplainsTheSettings` | URS-BB-1195 / FRS-BB-1314 |
| TEST-BB-1462 | U | `BlankNameNotesRemovedTests.BuilderPage_HasNoBlankNameNote` | URS-BB-1196 / FRS-BB-1315 |
| TEST-BB-1463 | U | `SubtestsHelpTests.SubtestsHowItWorks_PointsToTestsForPhases` | URS-BB-1197 / FRS-BB-1316 |
| TEST-BB-1464 | I | `BloodProductModificationServiceTests.ApplySingle_HappyPath_RetiresSourceAndCreatesResult` (PathogenReduction case) | URS-BB-1198 / FRS-BB-1317 |
| TEST-BB-1465 | U | `ModificationRulesTypesTests.NewRule_OffersPathogenReduction` | URS-BB-1198 / FRS-BB-1317 |
| TEST-BB-1466 | U | `ShelfLifeDaysTests.HoursAsDays_ReadsInDaysAndHours` | URS-BB-1199 / FRS-BB-1318 |
| TEST-BB-1467 | U | `ModifyUnitIsbtCodeTests.UnitIsbtCode_FallsBackToTheProduct` | URS-BB-1200 / FRS-BB-1319 |
| TEST-BB-1468 | U | `InterfaceSetupWordingTests.InterfaceSetup_AcronymsAndOneSetOfNotes` | URS-BB-1201 / FRS-BB-1320 |
| TEST-BB-1469 | U | `ConfigHistoryEntityLabelTests.EntityLabel_MatchesTheFilterNames` | URS-BB-1202 / FRS-BB-1321 |
| TEST-BB-1470 | U | `MinimumStockIntroTests.MinimumStock_ShortIntroAndHowItWorks` | URS-BB-1203 / FRS-BB-1322 |
| TEST-BB-1471 | U | `IsbtReceiveDeliveryOptionTests.DeliveryOptionText_NamesTheDeliveryWithoutItsId` | URS-BB-1204 / FRS-BB-1323 |
| TEST-BB-1472 | U | `BloodOrdersIntroTests.BloodOrders_ShortIntroAndHowItWorks` | URS-BB-1205 / FRS-BB-1324 |
| TEST-BB-1473 | U | `SpecimenTypeCompatibilityRuleTests.EvaluateOverride_NeedsReasonAndAuthorizer_UnlessOff` | URS-BB-1206 / FRS-BB-1325 |
| TEST-BB-1474 | I | `TestWorklistTests.SpecimenTypeMismatch_SavedAndVerifiedWithAnOverride` | URS-BB-1206 / FRS-BB-1325 |
| TEST-BB-1475 | I | `TestWorklistTests.SpecimenTypeMismatch_RefusedWhenOverridesAreOff` | URS-BB-1206 / FRS-BB-1325 |
| TEST-BB-1476 | U | `TestResultEntryPanelTests.SpecimenTypeMismatch_AsksForReasonAndAuthorizer` | URS-BB-1206 / FRS-BB-1325 |
| TEST-BB-1477 | U | `LookbackRecallNeedsTests.RecallNeeds_NamesWhatIsMissing` | URS-BB-1207 / FRS-BB-1326 |
| TEST-BB-1478 | U | `ReactionReportDueTests.Board_ShowsReportDueOnlyWhenDue` | URS-BB-1208 / FRS-BB-1327 |
| TEST-BB-1479 | U | `DeviationDescriptionPreviewTests.DescriptionPreview_CutsLongDescriptionsAtAWord` | URS-BB-1209 / FRS-BB-1328 |
| TEST-BB-1480 | U | `CodeNameAcronymTests.CodeNameText_KeepsBloodBankSpelling` | URS-BB-1210 / FRS-BB-1329 |
| TEST-BB-1481 | U | `DowntimeAuditChainWordingTests.Snapshot_SaysWhetherTheAuditTrailIsIntact` | URS-BB-1211 / FRS-BB-1330 |
| TEST-BB-1482 | U | `BillingSharedDftReasonTests.SharedWaitingReason_OnlyWhenEveryUnsentDftWaitsForTheSameReason` | URS-BB-1212 / FRS-BB-1331 |
| TEST-BB-1483 | U | `PrintingNeedsHintTests.PrintButtons_WaitForTheirField` | URS-BB-1213 / FRS-BB-1332 |
| TEST-BB-1484 | U | `Hl7SharedWaitingReasonTests.WaitingMessages_SharedReasonShownOnce` | URS-BB-1214 / FRS-BB-1333 |
| TEST-BB-1485 | U | `CrossmatchExpiredSpecimenChoiceTests.ExpiredSpecimens_AreNotOffered_UnlessTheRetrospectiveExceptionIsOn` | URS-BB-1215 / FRS-BB-1334 |
| TEST-BB-1486 | U | `IssueMissingTextTests.IssueMissingText_NamesWhatIsMissing` | URS-BB-1216 / FRS-BB-1335 |
| TEST-BB-1487 | U | `AntibodyWorklistRowLinksTests.WorkupRow_LinksInPlace_OneButton` | URS-BB-1217 / FRS-BB-1336 |
| TEST-BB-1488 | U | `RhigQueueIntroTests.RhigQueue_ShortIntro_DetailsCollapsed` | URS-BB-1218 / FRS-BB-1337 |
| TEST-BB-1489 | U | `ReagentFieldsHelpTests.ReagentCard_FieldNotesCollapsed` | URS-BB-1219 / FRS-BB-1338 |
| TEST-BB-1490 | U | `StoreTubesIntroTests.StoreTubes_ShortIntro_DetailsCollapsed` | URS-BB-1220 / FRS-BB-1339 |
| TEST-BB-1491 | U | `WorklistSharedBlockReasonTests.SharedBlockReason_ShownOnce` | URS-BB-1221 / FRS-BB-1340 |
| TEST-BB-1492 | U | `PatientListRowTests.PatientList_OnlyNonActiveStatusShown_NoPerRowLookback` | URS-BB-1222 / FRS-BB-1341 |
| TEST-BB-1493 | U | `UnitsExpiredAlertTests.ExpiredAlert_CountedWords_NotUnitParens` | URS-BB-1223 / FRS-BB-1342 |
| TEST-BB-1494 | U | `DashboardHomeTests.StartHereCard_NotRepeatedBelow` | URS-BB-1224 / FRS-BB-1343 |
| TEST-BB-1495 | U | `ReportCatalogMarksTests.Catalog_UniformMarksHidden_MixedShown` | URS-BB-1225 / FRS-BB-1344 |
| TEST-BB-1496 | U | `SupervisorOwnQcNoteTests.OwnQcNote_SaidOnce` | URS-BB-1226 / FRS-BB-1345 |
| TEST-BB-1497 | U | `BuilderLinkTests.AdminTests_RelatedSetupIsOneLine_NotHeaderButtons` | URS-BB-1227 / FRS-BB-1346 |
| TEST-BB-1498 | U | `AdminProductsRetypeTestsTests.RetypeTests_ShownBeneathOnlyWhenOneIsNotSet` | URS-BB-1228 / FRS-BB-1347 |
| TEST-BB-1499 | U | `ExpiredSpecimenBackEntryRuleTests.Crossmatch_DefaultRefused_SaysExtendFirst` | URS-BB-1229 / FRS-BB-1348 |
| TEST-BB-1500 | U | `BuilderLinkTests.AdminHeaders_HoldNoOpenButtons` | URS-BB-1230 / FRS-BB-1349 |
| TEST-BB-1501 | U | `IsbtSharedColumnsTests.SharedStatusAndVersion_SaidOnce` | URS-BB-1231 / FRS-BB-1350 |
| TEST-BB-1502 | U | `ModifyIntroTests.Intro_IsOneLine_TypesUnderHowItWorks` | URS-BB-1232 / FRS-BB-1351 |
| TEST-BB-1503 | U | `SpecimenAccessionWaitingTests.MismatchWarning_SaysOverride_NotBlocked` | URS-BB-1234 / FRS-BB-1353 |
| TEST-BB-1504 | I | `ExpirationCodeSeedTests.CommonOffsets_AreSeededOnce` | URS-BB-1235 / FRS-BB-1354 |
| TEST-BB-1505 | U | `ExpirationCodeOrderTests.InTimeOrder_ShortestFirst_ModificationBeforeCollection` | URS-BB-1235 / FRS-BB-1354 |
| TEST-BB-1506 | U | `SubtestSharedTypeTests.SharedResultType_SaidOnce` | URS-BB-1236 / FRS-BB-1355 |
| TEST-BB-1507 | U | `TestGrouperMemberPickerTests.DraftTests_NamedUnderPicker` | URS-BB-1237 / FRS-BB-1356 |
| TEST-BB-1508 | U | `DraftTestNoteTests.LeftOut_IsDraftsNotOffered` | URS-BB-1238 / FRS-BB-1357 |
| TEST-BB-1509 | U | `DraftTestNoteTests.AdminPickersOfActiveTests_NameLeftOutDrafts` | URS-BB-1239 / FRS-BB-1358 |
| TEST-BB-1510 | U | `AdminPlainWordsTests.Screens_DoNotSayHardStops` | URS-BB-1240 / FRS-BB-1359 |
| TEST-BB-1511 | U | `AntibodyWorklistRowLinksTests.CountLinks_AreSpaced` | URS-BB-1242 / FRS-BB-1361 |
| TEST-BB-1512 | U | `TableButtonSpacingTests.Stylesheet_SpacesNeighbouringRowButtons` | URS-BB-1243 / FRS-BB-1362 |
| TEST-BB-1513 | U | `TestBuilderPresetTests.AboRhSubtestPresets_OnlyForAboRhTests` | URS-BB-1244 / FRS-BB-1363 |
| TEST-BB-1514 | U | `SubtestSharedTypeTests.PickList_ClearsUntouchedGradePreset` | URS-BB-1245 / FRS-BB-1364 |
| TEST-BB-1515 | U | `AdminPlainWordsTests.RuleMessages_DoNotSayHardStops` | URS-BB-1246 / FRS-BB-1365 |
| TEST-BB-1516 | U | `AdminIntroTests.AdminPages_HaveIntroLine` | URS-BB-1247 / FRS-BB-1366 |
| TEST-BB-1517 | I | `ProductCatalogAuthorizationTests.CreateAttribute_AddsToCatalog_RefusesDuplicatesAndNeedsPermission` | URS-BB-1248 / FRS-BB-1367 |
| TEST-BB-1518 | U | `AdminProductsNewAttributeTests.NewAttribute_OpensBox_AddNeedsCodeAndName` | URS-BB-1248 / FRS-BB-1367 |
| TEST-BB-1519 | D | `ProductAttributeRuleTests.Validate_ChecksCodeNameAndDuplicates` | URS-BB-1248 / FRS-BB-1367 |
| TEST-BB-1520 | U | `SpecialRequirementAttributeLinkTests.AttributePicker_LinksToWhereAttributesAreAdded` | URS-BB-1249 / FRS-BB-1368 |
| TEST-BB-1521 | U | `AdminHeadingMatchesMenuTests.AdminHeadings_MatchMenuCapitalisation` | URS-BB-1250 / FRS-BB-1369 |
| TEST-BB-1522 | I | `OrderServiceAuthorizationTests.Cancel_ReasonRequiringComment_NeedsAndKeepsTheComment` | URS-BB-1251 / FRS-BB-1370 |
| TEST-BB-1523 | U | `OrderCancellationSystemReasonTests.Reasons_ShowAndEditCommentRequired` | URS-BB-1251 / FRS-BB-1370 |
| TEST-BB-1524 | U | `AutoThawCryoCodesTests.ThawableClasses_ArePlasmaAndCryo` | URS-BB-1252 / FRS-BB-1371 |
| TEST-BB-1525 | U | `TransfusionCriteriaWordingTests.Comparison_ReadsInWords_AndPolicyIsLinked` | URS-BB-1253 / FRS-BB-1372 |
| TEST-BB-1526 | U | `TestHistoryCorrectTests.Correct_OnlyOnCurrentVerified_AndHandsTheRowBack` | URS-BB-1254 / FRS-BB-1373 |
| TEST-BB-1424 | U | `AllowedValuesFieldSourceTests.AllowedValues_ShownOnlyWhereUsed` | URS-BB-1164 / FRS-BB-1282 |
| TEST-BB-1609 | I | `Hl7OutboundWaitingTests.SendingLeftUnfinished_StillWaits_AndIsSentLater`; `ConcurrentAtomicUpdateTests.ParallelBackgroundAndManualSends_TransmitMessageExactlyOnce`; `ConcurrentAtomicUpdateTests.StaleSendingClaim_IsReclaimed_FreshClaimIsLeftAlone` | URS-BB-703 / FRS-BB-821 |
| TEST-BB-1610 | I | `SupplierOrderTests.Order_FromMinimumStockShortfall_EditSubmitReceive`; `ConcurrentAtomicUpdateTests.ParallelConsume_ConsumesSignatureExactlyOnce` | URS-BB-411 / FRS-BB-603 |
| TEST-BB-1611 | I | `ConcurrentAtomicUpdateTests.ParallelFailedSignIns_CountEveryAttemptAndLockOnce` | URS-BB-148 / FRS-BB-182 / RISK-BB-255 |
| TEST-BB-1612 | I | `AuditHashChainTests.ParallelSaves_OnSeparateContexts_ExtendOneChainWithoutForks`; `DevelopmentSqliteBootstrapTests.InitializeAsync_AddsAuditChainHeadAtTheExistingTip` | URS-BB-1285 / FRS-BB-1404 |
| TEST-BB-1613 | API | `ResultOverrideSignatureApiTests.Verify_UsesTheSignatureOnce_AndRecordsTheOneThatWasChecked`; `ResultOverrideSignatureApiTests.Verify_AtTheSameMoment_OneSignatureOverridesOneResult`; `ResultOverrideSignatureApiTests.Verify_RefusesASignatureMadeForAnotherAction`; `ResultOverrideSignatureApiTests.Save_ChecksTheSignature_AndUsesItOnce` | URS-BB-203 / FRS-BB-238 |
| TEST-BB-1614 | I | `BenchWorkflowTests.Batch_RefusesATestThatNeedsItsOwnScreen_AndAnExistingResult` | URS-BB-203 / FRS-BB-238 |
| TEST-BB-1615 | Web, D | `ShellTests.StarredScreens_ComeFirstInTheMenu_AndCanBeRemoved`; `ShellTests.Menu_WithNothingStarred_ShowsNoStarredGroup_AndEverySectionHasAnIcon`; `ShellTests.NotFound_SaysNothingChanged_AndOffersAWayOn` | URS-BB-1337 / FRS-BB-1456 |
| TEST-BB-1616 | Web, E2E | `SignInKeeperTests.Ticket_WorksOnce`; `SignInKeeperTests.Cookie_HidesTheSession_AndAChangedOrForeignOneIsRefused`; `SignInKeeperTests.RestoredWhileLocked_HoldsThePageUntilUnlocked`; `BrowserTests.Reload_StaysSignedIn_LockedStaysLocked_AndSignOutEndsIt` | URS-BB-1338 / FRS-BB-1457 |
| TEST-BB-1617 | API, Web, E2E | `MenuCountApiTests.MenuCounts_CountOnlyMyTasks_AndUnreadAnnouncements`; `SignInKeeperTests.NextSteps_ShowAfterSuccessOnly`; `SignInKeeperTests.ListMemory_KeepsTheNewestLists`; `BrowserTests.CommandBox_OpensAScreen_AndBackPutsTheFilterBack` | URS-BB-1339 / FRS-BB-1458 |
| TEST-BB-1618 | D, API, E2E | `EntryDraftRuleTests.ResultsScansAndPasswords_AreNeverKept`; `EntryDraftRuleTests.Draft_NeedsAnAddressAndEntries_AndEndsAfterADay`; `MenuCountApiTests.Draft_IsSeenOnlyByItsAuthor_AndIsDeletedWhenDroppedOrADayOld`; `BrowserTests.UnsavedEntries_ComeBack_AndLeavingAsksFirst` | URS-BB-1340 / FRS-BB-1459 |
| TEST-BB-1619 | API, E2E | `MenuCountApiTests.Task_EndedByMistake_IsReopenedOnlyByThatPerson_AndOnlyForAWhile`; `BrowserTests.TemporaryPassword_IsReplacedAtSignIn`; `BrowserTests.UnsavedEntries_ComeBack_AndLeavingAsksFirst` | URS-BB-1341 / FRS-BB-1460 |
| TEST-BB-1620 | E2E | `BrowserTests.Lists_ColumnsStayUnderTheirHeadings_PreviewOpens_AndPhonesShowCards` | URS-BB-1342 / FRS-BB-1461 |
| TEST-BB-1621 | API, E2E | `MenuCountApiTests.Glance_ShowsTypeAndAlerts_AndCountsAsChartAccess`; `BrowserTests.Lists_ColumnsStayUnderTheirHeadings_PreviewOpens_AndPhonesShowCards` | URS-BB-1343 / FRS-BB-1462 |
| TEST-BB-1622 | D, page | `AlertAreaTests.OnlySystemAlerts_FallUnderSystem`; `AlertGroupRowTests.PickedAlerts_AreAcknowledgedTogether` | URS-BB-1344 / FRS-BB-1463 |
| TEST-BB-1623 | E2E | `BrowserTests.Forms_TimesPickersAndLastChoices` | URS-BB-1345, 1346, 1348 / FRS-BB-1464, 1465, 1467 |
| TEST-BB-1624 | E2E | `BrowserTests.Issue_GoesStepByStep_AndEmergencyShowsTheWholeForm` | URS-BB-1347 / FRS-BB-1466 |
| TEST-BB-1625 | E2E | `BrowserTests.KeyScreens_PatientBand_SplitWorklist_AndStockGrid` | URS-BB-1349 / FRS-BB-1468 |
| TEST-BB-1626 | Unit / API / E2E | `UnitLifeRuleTests.EveryStatus_HasAPlace_AndOnlyAFinishedUnitHasNothingNext`; `UnitLifeRuleTests.TheUsualPath_IsInOrder`; `UnitLifeRuleTests.AUnitSetAside_IsOffThePath`; `SecurityUpkeepApiTests.StockGrid_CountsReadyUnits_AndSeparatesReserved`; `BrowserTests.KeyScreens_PatientBand_SplitWorklist_AndStockGrid` | URS-BB-1350 / FRS-BB-1469 |
| TEST-BB-1627 | Component | `PolicyTextTests.EveryPolicy_KeepsItsWords_AndItsExpertMark`; `PolicyTextTests.Page_OpensOneSectionAndOneSetting`; `SettingsToEnterPageTests.SettingsToEnter_AreNamedMarkedAndFiltered` | URS-BB-1351 / FRS-BB-1470 |
| TEST-BB-1628 | Unit / E2E | `DashboardHomeTests.Personal_OrdersAndHidesQueues_ButNeverUrgentWork`; `BrowserTests.Dashboard_IsArranged_AndTheTourAndLegendOpen` | URS-BB-1352 / FRS-BB-1471 |
| TEST-BB-1629 | E2E | `BrowserTests.Dashboard_IsArranged_AndTheTourAndLegendOpen` | URS-BB-1353 / FRS-BB-1472 |

Layers: D = Domain.Tests, A = Application.Tests, I = Integration.Tests (including `tests/safety_regression`).
