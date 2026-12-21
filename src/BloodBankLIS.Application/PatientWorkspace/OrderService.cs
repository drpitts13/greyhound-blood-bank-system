using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Application.Common;
using BloodBankLIS.Application.Compatibility;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Entities.Configuration;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Application.Rules;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Domain.Rules.Config;
using BloodBankLIS.Domain.Rules.PatientWorkspace;
using BloodBankLIS.Domain.ValueObjects;

namespace BloodBankLIS.Application.PatientWorkspace;

public sealed class OrderService
{
    /// <summary>Order.CancellationReason column length; the reason text plus any comment must fit.</summary>
    public const int MaxCancellationReasonLength = 500;

    private readonly IRepository<Order> _orders;
    private readonly IRepository<OrderLine> _orderLines;
    private readonly IRepository<OrderSpecimen> _orderSpecimens;
    private readonly IRepository<Encounter> _encounters;
    private readonly IRepository<OrderingLocation> _locations;
    private readonly IRepository<Patient> _patients;
    private readonly IRepository<Specimen> _specimens;
    private readonly IRepository<OrderingProvider> _providers;
    private readonly IRepository<ProductType> _productTypes;
    private readonly IRepository<TestDefinition> _testDefinitions;
    private readonly IRepository<TestGrouper> _testGroupers;
    private readonly IClock _clock;
    private readonly BloodBankLIS.Application.Compliance.FacilityPolicyService? _policy;
    private readonly BloodBankLIS.Application.Compliance.AlertService? _alerts;
    private readonly IUnitOfWork _unitOfWork;
    private readonly RuleEngineService? _ruleEngine;
    private readonly IAuditWriter? _audit;
    private readonly IPermissionEvaluator? _permissions;
    private readonly ICurrentUser? _currentUser;
    private readonly CrossmatchAttachmentService? _crossmatchAttachment;
    private readonly AntibodyScreenCompatLoader? _antibodyScreen;
    private readonly IRepository<ExceptionDefinition>? _exceptionDefinitions;
    private readonly IRepository<Override>? _overrides;
    private readonly IRepository<TestResult>? _results;
    private readonly IRepository<OrderAction>? _orderActions;
    private readonly IRepository<ActionDefinition>? _actionDefinitions;
    private readonly IRepository<OrderCancellationReason>? _cancellationReasons;
    private readonly IRepository<Allocation>? _allocations;
    private readonly TransfusionIndicationService? _indications;

    public OrderService(
        IRepository<Order> orders,
        IRepository<OrderLine> orderLines,
        IRepository<OrderSpecimen> orderSpecimens,
        IRepository<Encounter> encounters,
        IRepository<OrderingLocation> locations,
        IRepository<Patient> patients,
        IRepository<Specimen> specimens,
        IRepository<OrderingProvider> providers,
        IRepository<ProductType> productTypes,
        IRepository<TestDefinition> testDefinitions,
        IRepository<TestGrouper> testGroupers,
        IClock clock,
        IUnitOfWork unitOfWork,
        RuleEngineService? ruleEngine = null,
        IAuditWriter? audit = null,
        IPermissionEvaluator? permissions = null,
        ICurrentUser? currentUser = null,
        CrossmatchAttachmentService? crossmatchAttachment = null,
        AntibodyScreenCompatLoader? antibodyScreen = null,
        IRepository<ExceptionDefinition>? exceptionDefinitions = null,
        IRepository<Override>? overrides = null,
        IRepository<TestResult>? results = null,
        IRepository<OrderAction>? orderActions = null,
        IRepository<ActionDefinition>? actionDefinitions = null,
        IRepository<OrderCancellationReason>? cancellationReasons = null,
        IRepository<Allocation>? allocations = null,
        TransfusionIndicationService? indications = null,
        BloodBankLIS.Application.Compliance.FacilityPolicyService? policy = null,
        BloodBankLIS.Application.Compliance.AlertService? alerts = null)
    {
        _alerts = alerts;
        _ruleEngine = ruleEngine;
        _audit = audit;
        _permissions = permissions;
        _currentUser = currentUser;
        _crossmatchAttachment = crossmatchAttachment;
        _antibodyScreen = antibodyScreen;
        _exceptionDefinitions = exceptionDefinitions;
        _overrides = overrides;
        _results = results;
        _orderActions = orderActions;
        _actionDefinitions = actionDefinitions;
        _cancellationReasons = cancellationReasons;
        _allocations = allocations;
        _indications = indications;
        _orders = orders;
        _orderLines = orderLines;
        _orderSpecimens = orderSpecimens;
        _encounters = encounters;
        _locations = locations;
        _patients = patients;
        _specimens = specimens;
        _providers = providers;
        _productTypes = productTypes;
        _testDefinitions = testDefinitions;
        _testGroupers = testGroupers;
        _clock = clock;
        _policy = policy;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<PatientOrderDto>> ListByPatientAsync(
        long patientId,
        long? encounterId = null,
        OrderCategory? category = null,
        bool? activeOnly = null,
        string? search = null,
        CancellationToken ct = default)
    {
        var orders = await _orders.ListAsync(o => o.PatientId == patientId, ct);
        var encounters = (await _encounters.ListAsync(e => e.PatientId == patientId, ct)).ToDictionary(e => e.Id);
        var locations = (await _locations.ListAsync(ct)).ToDictionary(l => l.Id);
        var orderIds = orders.Select(o => o.Id).ToList();
        var lines = orderIds.Count == 0
            ? Array.Empty<OrderLine>()
            : await _orderLines.ListAsync(l => orderIds.Contains(l.OrderId) && l.IsActive, ct);
        var linesByOrder = lines
            .GroupBy(l => l.OrderId)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<OrderLine>)g.OrderBy(x => x.LineNumber).ToList());
        var links = orderIds.Count == 0
            ? Array.Empty<OrderSpecimen>()
            : await _orderSpecimens.ListAsync(os => orderIds.Contains(os.OrderId), ct);
        var specimenIds = links.Select(l => l.SpecimenId).Distinct().ToList();
        var specimens = specimenIds.Count == 0
            ? new Dictionary<long, Specimen>()
            : (await _specimens.ListAsync(s => specimenIds.Contains(s.Id), ct)).ToDictionary(s => s.Id);

        var primarySpecimenByOrder = links
            .GroupBy(l => l.OrderId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.IsPrimary).First().SpecimenId);
        var results = _results is null || orderIds.Count == 0
            ? []
            : await _results.ListAsync(
                r => r.OrderId != null && orderIds.Contains(r.OrderId.Value) && r.SupersededByResultId == null, ct);
        var resultByOrder = results
            .GroupBy(r => r.OrderId!.Value)
            .ToDictionary(
                g => g.Key,
                g => g
                    .OrderByDescending(r => r.Status == ResultStatus.PendingVerification)
                    .ThenByDescending(r => r.Version)
                    .ThenByDescending(r => r.Id)
                    .First());
        var actions = _orderActions is null || orderIds.Count == 0
            ? Array.Empty<OrderAction>()
            : await _orderActions.ListAsync(a => orderIds.Contains(a.OrderId), ct);
        var actionDefIds = actions.Select(a => a.ActionDefinitionId).Distinct().ToList();
        var actionDefs = _actionDefinitions is null || actionDefIds.Count == 0
            ? new Dictionary<long, ActionDefinition>()
            : (await _actionDefinitions.ListAsync(d => actionDefIds.Contains(d.Id), ct)).ToDictionary(d => d.Id);
        var actionsByOrder = actions
            .GroupBy(a => a.OrderId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<OrderActionDto>)g
                    .OrderBy(a => a.Id)
                    .Select(a => OrderActionDto.From(a, actionDefs.GetValueOrDefault(a.ActionDefinitionId)))
                    .ToList());

        IEnumerable<Order> query = orders;

        if (encounterId.HasValue)
        {
            query = query.Where(o => o.EncounterId == encounterId.Value);
        }

        if (category == OrderCategory.Mixed)
        {
            query = query.Where(o => o.OrderCategory == OrderCategory.Mixed);
        }
        else if (category is OrderCategory.Test or OrderCategory.Product)
        {
            query = query.Where(o =>
            {
                var orderLines = linesByOrder.GetValueOrDefault(o.Id) ?? Array.Empty<OrderLine>();
                return category.Value switch
                {
                    OrderCategory.Test => orderLines.Any(l => l.LineCategory == OrderCategory.Test),
                    OrderCategory.Product => orderLines.Any(l => l.LineCategory == OrderCategory.Product),
                    _ => true
                };
            });
        }

        if (activeOnly == true)
        {
            query = query.Where(o => o.Status is not (OrderStatus.Completed or OrderStatus.Cancelled or OrderStatus.Discontinued));
        }
        else if (activeOnly == false)
        {
            query = query.Where(o => o.Status is OrderStatus.Completed or OrderStatus.Cancelled or OrderStatus.Discontinued);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var q = search.Trim();
            query = query.Where(o =>
                o.OrderName.Contains(q, StringComparison.OrdinalIgnoreCase)
                || o.OrderNumber.Contains(q, StringComparison.OrdinalIgnoreCase)
                || (o.OrderingProvider?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)
                || (encounters.GetValueOrDefault(o.EncounterId)?.VisitNumber.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)
                || (linesByOrder.GetValueOrDefault(o.Id)?.Any(l => l.LineName.Contains(q, StringComparison.OrdinalIgnoreCase)) ?? false)
                || (primarySpecimenByOrder.TryGetValue(o.Id, out var sid)
                    && specimens.GetValueOrDefault(sid)?.AccessionNumber.Contains(q, StringComparison.OrdinalIgnoreCase) == true));
        }

        var now = _clock.UtcNow;
        var warnMinutes = _policy is null ? 0 : await _policy.GetBloodOrderNeededBySoonMinutesAsync(ct);
        return query
            .OrderByDescending(o => o.OrderedUtc)
            .ThenByDescending(o => o.Priority)
            .Select(o =>
            {
                // Only an order still open is due; a finished or cancelled one keeps its time as a record.
                var open = o.Status is not (OrderStatus.Completed or OrderStatus.Cancelled or OrderStatus.Discontinued);
                var soon = open && OrderNeededByRule.DueSoon(o.NeededByUtc, now, warnMinutes);
                encounters.TryGetValue(o.EncounterId, out var enc);
                locations.TryGetValue(o.OrderingLocationId, out var loc);
                long? primarySpecimenId = primarySpecimenByOrder.GetValueOrDefault(o.Id);
                string? accession = null;
                if (primarySpecimenId.HasValue && specimens.TryGetValue(primarySpecimenId.Value, out var sp))
                {
                    accession = sp.AccessionNumber;
                }

                var orderLines = linesByOrder.GetValueOrDefault(o.Id) ?? Array.Empty<OrderLine>();

                resultByOrder.TryGetValue(o.Id, out var current);
                return new PatientOrderDto(
                    o.Id, o.PatientId, o.EncounterId, enc?.VisitNumber ?? "—",
                    o.OrderNumber, o.OrderCategory, o.OrderName, o.Priority, o.Status,
                    o.OrderingLocationId, loc?.Name ?? "—", o.OrderingProviderId, o.OrderingProvider,
                    primarySpecimenId, accession, o.ResultStatus, o.FulfillmentStatus,
                    o.Source, o.OrderedUtc, o.CancellationReason,
                    orderLines.Select(OrderLineDto.From).ToList(),
                    o.Comment,
                    current?.Id, current?.Value, current?.Source, current?.EnteredBy, current?.TestCode,
                    actionsByOrder.GetValueOrDefault(o.Id),
                    o.CancellationReasonCode,
                    o.NeededByUtc,
                    open && OrderNeededByRule.Passed(o.NeededByUtc, now),
                    soon,
                    soon ? OrderNeededByRule.MinutesUntil(o.NeededByUtc, now) : null);
            })
            .ToList();
    }

    public async Task<OperationResult<Order>> CreateAsync(long patientId, CreateOrderRequest request, CancellationToken ct = default)
    {
        var unauthorized = await RejectUnauthorizedAsync<Order>(OrderAuthorizationRule.EvaluateCreate, ct);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        return await CreateCoreAsync(patientId, request, ct);
    }

    /// <summary>
    /// Inbound ORM. The interface identity is not a directory user with patient.write.
    /// </summary>
    public async Task<OperationResult<Order>> CreateFromHl7Async(
        long patientId, CreateOrderRequest request, CancellationToken ct = default)
    {
        var created = await CreateCoreAsync(patientId, request, ct);
        // No one is at a screen for an EHR order: a repeat of an open test is raised as an alert for the bench.
        if (created.Succeeded && _alerts is not null
            && created.Warnings.FirstOrDefault(w => w.Code == DuplicateTestOrderRule.Code) is { } duplicate)
        {
            var patient = await _patients.GetByIdAsync(patientId, ct);
            await _alerts.RaiseAsync(DuplicateTestOrderRule.Alert(
                patientId, created.Value!.OrderNumber, patient?.MedicalRecordNumber,
                patient is null ? null : $"{patient.LastName}, {patient.FirstName}", duplicate.Message), ct);
        }

        return created;
    }

    /// <summary>
    /// Crossmatch order created as a side effect of an already-authorized allocation.
    /// </summary>
    public Task<OperationResult<Order>> CreateForAllocationAsync(
        long patientId, CreateOrderRequest request, CancellationToken ct = default) =>
        CreateCoreAsync(patientId, request, ct);

    /// <summary>
    /// A transfusion reaction workup order: the Test Group for one workup specimen, created by an investigator who
    /// already holds reaction.investigate. The order is typed as a reaction workup before its specimen is linked, so an
    /// expired pre-transfusion tube can be used (OCD-058).
    /// </summary>
    public Task<OperationResult<Order>> CreateForReactionWorkupAsync(
        long patientId, CreateOrderRequest request, string orderName, CancellationToken ct = default) =>
        CreateCoreAsync(patientId, request, ct, OrderType.TransfusionReactionWorkup, orderName);

    private async Task<OperationResult<Order>> CreateCoreAsync(
        long patientId,
        CreateOrderRequest request,
        CancellationToken ct,
        OrderType? headerType = null,
        string? headerName = null)
    {
        if (request.Lines.Count == 0)
        {
            return OperationResult<Order>.Fail("At least one test or product is required.");
        }

        var patient = await _patients.GetByIdAsync(patientId, ct);
        var patientExists = patient is not null;
        if (patient is not null)
        {
            var clinical = PatientMergeRule.EvaluateClinicalUse(patient.Status, _policy is not null && await _policy.GetBlockInactivePatientClinicalUseAsync(ct));
            if (clinical.Severity == RuleSeverity.HardStop)
            {
                return OperationResult<Order>.Fail(clinical.Message);
            }
        }

        var encounter = await _encounters.GetByIdAsync(request.EncounterId, ct);
        var encounterExists = encounter is not null;
        var encounterBelongs = encounter?.PatientId == patientId;
        var location = await _locations.GetByIdAsync(request.OrderingLocationId, ct);

        if (await _orders.AnyAsync(o => o.OrderNumber == request.OrderNumber, ct))
        {
            return OperationResult<Order>.Fail($"Order number '{request.OrderNumber}' already exists.");
        }

        var neededBy = OrderNeededByRule.Evaluate(request.OrderedUtc, request.NeededByUtc);
        if (neededBy.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Order>.Fail(neededBy.Message);
        }

        // Pass 118: a requested volume is a whole number of mL within range.
        if (request.Lines.Select(l => RequestedVolumeRule.Validate(l.RequestedVolumeMl)).FirstOrDefault(m => m is not null) is { } volumeProblem)
        {
            return OperationResult<Order>.Fail(volumeProblem);
        }

        var (orderingProviderId, orderingProviderName) = await ResolveOrderingProviderAsync(request.OrderingProviderId, ct);
        var productTypeMap = await LoadProductTypeMapAsync(ct);
        var lineInputs = OrderLineBuilder.WithCrossmatchLineIfNeeded(request.Lines, productTypeMap);
        lineInputs = await ExpandGrouperLinesAsync(lineInputs, ct);
        var builtLines = await BuildLinesAsync(lineInputs, productTypeMap, ct);

        var order = new Order
        {
            PatientId = patientId,
            EncounterId = request.EncounterId,
            OrderingLocationId = request.OrderingLocationId,
            OrderNumber = request.OrderNumber.Trim(),
            Priority = request.Priority,
            Status = OrderStatus.New,
            Source = request.Source,
            OrderingProviderId = orderingProviderId,
            OrderingProvider = orderingProviderName,
            OrderedUtc = request.OrderedUtc,
            NeededByUtc = request.NeededByUtc,
            SourceSystem = request.SourceSystem,
            OrderedByUser = request.OrderedByUser,
            Comment = NormalizeComment(request.Comment)
        };

        // Rules see the specimen the order will be linked to, so resolve it before evaluating.
        var specimenType = await PeekSpecimenTypeAsync(patientId, request.EncounterId, request.SpecimenId, ct);
        var ruleOutcome = await ApplyOrderRulesAsync(patientId, order, builtLines, specimenType, ct);
        if (ruleOutcome.IsBlocked)
        {
            return OperationResult<Order>.Fail(ruleOutcome.BlockMessage!);
        }

        builtLines = ruleOutcome.Lines;
        // Checked before this order is saved, so it never finds itself.
        var duplicateTests = await DuplicateOpenTestsAsync(patientId, builtLines, ct);
        OrderLineBuilder.ApplyHeaderFromLines(order, builtLines);
        if (headerType is { } type)
        {
            order.OrderType = type;
        }

        if (!string.IsNullOrWhiteSpace(headerName))
        {
            order.OrderName = headerName;
        }

        var validation = OrderValidator.Validate(
            order,
            builtLines,
            patientExists,
            encounterExists,
            encounterBelongs,
            location is not null,
            location?.IsActive == true);

        if (validation.IsHardStopped)
        {
            return OperationResult<Order>.Fail(validation.HardStops.First().Message);
        }

        // OCD-038: compare product lines with the facility's transfusion criteria. Only a manual
        // order can be asked for a reason; interface orders are recorded for review.
        if (_indications is not null)
        {
            var productLines = builtLines.Where(l => l.LineCategory == OrderCategory.Product && l.ProductTypeId != null).ToList();
            if (productLines.Count > 0)
            {
                var outcomes = await _indications.EvaluateAsync(
                    patientId, productLines.Select(l => l.ProductTypeId!.Value).ToList(), request.OrderedUtc, request.Indications, ct);
                var missingReason = outcomes.Where(o => o.ReasonRequired).ToList();
                if (request.Source == OrderSource.Manual && missingReason.Count > 0)
                {
                    return OperationResult<Order>.Fail(
                        $"{TransfusionIndicationRule.JustificationCode}: {string.Join(" ", missingReason.Select(o => $"{o.ProductCode} is outside the facility's transfusion criteria ({o.Detail})"))} Select an indication or enter a reason.");
                }

                foreach (var line in productLines)
                {
                    var outcome = outcomes.FirstOrDefault(o => o.ProductTypeId == line.ProductTypeId);
                    if (outcome is null)
                    {
                        continue;
                    }

                    var input = request.Indications?.FirstOrDefault(i => i.ProductTypeId == line.ProductTypeId);
                    line.PbmStatus = outcome.Status;
                    line.PbmIndicationCode = outcome.MetCode;
                    line.PbmDetail = string.IsNullOrEmpty(outcome.Detail) ? null : Truncate(outcome.Detail, 1000);
                    line.PbmJustification = outcome.Status == PbmStatus.OutsideCriteria && !string.IsNullOrWhiteSpace(input?.Justification)
                        ? Truncate(input.Justification.Trim(), 1000)
                        : null;
                }
            }
        }

        await _orders.AddAsync(order, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        foreach (var line in builtLines)
        {
            line.OrderId = order.Id;
            await _orderLines.AddAsync(line, ct);
        }

        if (_ruleEngine is not null)
        {
            await _ruleEngine.PersistOrderLogsAsync(ruleOutcome, order.Id, ct);
        }

        await _unitOfWork.SaveChangesAsync(ct);
        _audit?.Record(
            AuditEventType.OrderChange,
            nameof(Order),
            order.Id,
            newValue: new { order.OrderNumber, order.Status, order.Source, LineCount = builtLines.Count, order.NeededByUtc },
            reason: "Order created.");

        var requireCompletedTypeAndScreen = builtLines.Any(l => l.LineCategory == OrderCategory.Product);
        if (request.SpecimenId is > 0)
        {
            var link = await LinkSpecimenCoreAsync(patientId, order.Id, new LinkOrderSpecimenRequest(request.SpecimenId.Value), ct);
            if (!link.Succeeded)
            {
                return OperationResult<Order>.Fail(link.Error ?? "Order was created but the specimen could not be linked.");
            }
        }
        else
        {
            await AssociateCurrentSpecimenAsync(order.Id, patientId, request.EncounterId, requireCompletedTypeAndScreen, ct);
        }

        await _unitOfWork.SaveChangesAsync(ct);
        if (_crossmatchAttachment is not null)
        {
            await _crossmatchAttachment.AttachSerologicIfNeededAsync(patientId, ct);
        }

        if (request.ActionDefinitionIds is { Count: > 0 })
        {
            var attach = await AttachActionsAsync(patientId, order.Id, request.ActionDefinitionIds, ct);
            if (!attach.Succeeded)
            {
                return OperationResult<Order>.Fail(attach.Error ?? "Order was created but an action could not be added.");
            }
        }

        return OperationResult<Order>.Ok(order, duplicateTests is null ? ruleOutcome.Warnings : [.. ruleOutcome.Warnings, duplicateTests]);
    }

    private async Task<RuleResult?> DuplicateOpenTestsAsync(long patientId, IEnumerable<OrderLine> newLines, CancellationToken ct, long? excludeOrderId = null)
    {
        var codes = newLines.Where(l => l.LineCategory == OrderCategory.Test && !string.IsNullOrWhiteSpace(l.TestCode))
            .Select(l => l.TestCode!.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (codes.Count == 0)
        {
            return null;
        }

        var openOrders = (await _orders.ListAsync(o => o.PatientId == patientId, ct))
            .Where(o => o.Id != excludeOrderId && o.Status is not (OrderStatus.Completed or OrderStatus.Cancelled or OrderStatus.Discontinued))
            .ToDictionary(o => o.Id);
        if (openOrders.Count == 0)
        {
            return null;
        }

        var orderIds = openOrders.Keys.ToList();
        var openLines = (await _orderLines.ListAsync(l => orderIds.Contains(l.OrderId) && l.IsActive && l.LineCategory == OrderCategory.Test, ct))
            .Where(l => !string.IsNullOrWhiteSpace(l.TestCode) && l.ResultStatus != ResultStatus.Verified)
            .Select(l => new DuplicateTestOrderRule.OpenLine(l.TestCode!, openOrders[l.OrderId].OrderNumber));
        return DuplicateTestOrderRule.Evaluate(codes, openLines);
    }

    public async Task<EvaluationResult<Order>> UpdateAsync(long patientId, long orderId, UpdateOrderRequest request, CancellationToken ct = default)
    {
        if (request.Lines.Count == 0)
        {
            return EvaluationResult<Order>.Fail("At least one test or product is required.");
        }

        var unauthorized = await RejectUnauthorizedAsync<Order>(OrderAuthorizationRule.EvaluateUpdate, ct);
        if (unauthorized is not null)
        {
            return EvaluationResult<Order>.Fail(unauthorized.Error ?? "Not authorized.");
        }

        var order = await _orders.FirstOrDefaultAsync(o => o.Id == orderId && o.PatientId == patientId, ct);
        if (order is null)
        {
            return EvaluationResult<Order>.Fail("Order not found.");
        }

        var merged = await RejectMergedPatientMessageAsync(patientId, ct);
        if (merged is not null)
        {
            return EvaluationResult<Order>.Fail(merged);
        }

        var editRule = OrderValidator.ValidateEditable(order);
        if (editRule is not null)
        {
            return EvaluationResult<Order>.Fail(editRule.Message);
        }

        if (request.Lines.Select(l => RequestedVolumeRule.Validate(l.RequestedVolumeMl)).FirstOrDefault(m => m is not null) is { } editVolumeProblem)
        {
            return EvaluationResult<Order>.Fail(editVolumeProblem);
        }

        var encounter = await _encounters.GetByIdAsync(request.EncounterId, ct);
        var location = await _locations.GetByIdAsync(request.OrderingLocationId, ct);
        var (orderingProviderId, orderingProviderName) = await ResolveOrderingProviderAsync(request.OrderingProviderId, ct);
        var productTypeMap = await LoadProductTypeMapAsync(ct);
        var lineInputs = OrderLineBuilder.WithCrossmatchLineIfNeeded(request.Lines, productTypeMap);
        lineInputs = await ExpandGrouperLinesAsync(lineInputs, ct);
        var builtLines = await BuildLinesAsync(lineInputs, productTypeMap, ct);

        var xmDowngrade = await EvaluateCrossmatchDowngradeAsync(patientId, builtLines, request, ct);
        if (xmDowngrade is not null)
        {
            return xmDowngrade;
        }

        order.EncounterId = request.EncounterId;
        order.OrderingLocationId = request.OrderingLocationId;
        order.Priority = request.Priority;
        order.OrderingProviderId = orderingProviderId;
        order.OrderingProvider = orderingProviderName;
        order.Comment = NormalizeComment(request.Comment);

        var specimenType = await PeekSpecimenTypeAsync(patientId, request.EncounterId, specimenId: null, ct);
        var ruleOutcome = await ApplyOrderRulesAsync(patientId, order, builtLines, specimenType, ct);
        if (ruleOutcome.IsBlocked)
        {
            return EvaluationResult<Order>.Fail(ruleOutcome.BlockMessage!);
        }

        builtLines = ruleOutcome.Lines;
        var duplicateTests = await DuplicateOpenTestsAsync(patientId, builtLines, ct, excludeOrderId: order.Id);
        OrderLineBuilder.ApplyHeaderFromLines(order, builtLines);

        var validation = OrderValidator.Validate(
            order,
            builtLines,
            patientExists: true,
            encounterExists: encounter is not null,
            encounterBelongsToPatient: encounter?.PatientId == patientId,
            orderingLocationExists: location is not null,
            orderingLocationActive: location?.IsActive == true);

        if (validation.IsHardStopped)
        {
            return EvaluationResult<Order>.Fail(validation.HardStops.First().Message);
        }

        var existingLines = await _orderLines.ListAsync(l => l.OrderId == orderId && l.IsActive, ct);
        foreach (var existing in existingLines)
        {
            var tracked = await _orderLines.FirstOrDefaultAsync(l => l.Id == existing.Id, ct);
            if (tracked is not null)
            {
                tracked.IsActive = false;
                _orderLines.Update(tracked);
            }
        }

        _orders.Update(order);
        await _unitOfWork.SaveChangesAsync(ct);

        foreach (var line in builtLines)
        {
            line.OrderId = order.Id;
            await _orderLines.AddAsync(line, ct);
        }

        if (_ruleEngine is not null)
        {
            await _ruleEngine.PersistOrderLogsAsync(ruleOutcome, order.Id, ct);
        }

        if (await ShouldRecordCrossmatchDowngradeAsync(patientId, builtLines, request, ct)
            && _overrides is not null
            && !string.IsNullOrWhiteSpace(request.OverrideReason)
            && !string.IsNullOrWhiteSpace(request.AuthorizedBy))
        {
            await _overrides.AddAsync(new Override
            {
                Action = OverrideAction.WarningOverride,
                ContextType = nameof(Order),
                ContextId = order.Id,
                RuleCode = AntibodyHistoryCrossmatchRule.RuleCode,
                Reason = request.OverrideReason.Trim(),
                AuthorizedBy = request.AuthorizedBy.Trim(),
                OverriddenUtc = _clock.UtcNow
            }, ct);
        }

        await _unitOfWork.SaveChangesAsync(ct);
        _audit?.Record(
            AuditEventType.OrderChange,
            nameof(Order),
            order.Id,
            newValue: new { order.OrderNumber, order.Status, LineCount = builtLines.Count },
            reason: "Order updated.");
        await _unitOfWork.SaveChangesAsync(ct);

        if (_crossmatchAttachment is not null)
        {
            await _crossmatchAttachment.AttachSerologicIfNeededAsync(patientId, ct);
        }

        if (request.ActionDefinitionIds is { Count: > 0 })
        {
            var attach = await AttachActionsAsync(patientId, order.Id, request.ActionDefinitionIds, ct);
            if (!attach.Succeeded)
            {
                return EvaluationResult<Order>.Fail(attach.Error ?? "Order was updated but an action could not be added.");
            }
        }

        var updateWarnings = duplicateTests is null ? ruleOutcome.Warnings : [.. ruleOutcome.Warnings, duplicateTests];
        // Rule warnings were dropped here before; they now reach the chart like those of a new order.
        return EvaluationResult<Order>.Ok(order, updateWarnings.Count == 0 ? null : new RuleEvaluation(updateWarnings));
    }

    public async Task<OperationResult<Order>> CancelAsync(long patientId, long orderId, CancelOrderRequest request, CancellationToken ct = default)
    {
        var unauthorized = await RejectUnauthorizedAsync<Order>(OrderAuthorizationRule.EvaluateCancel, ct);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        var order = await _orders.FirstOrDefaultAsync(o => o.Id == orderId && o.PatientId == patientId, ct);
        if (order is null)
        {
            return OperationResult<Order>.Fail("Order not found.");
        }

        var merged = await RejectMergedPatientMessageAsync(patientId, ct);
        if (merged is not null)
        {
            return OperationResult<Order>.Fail(merged);
        }

        var editable = OrderValidator.ValidateEditable(order);
        if (editable is not null)
        {
            return OperationResult<Order>.Fail(editable.Message);
        }

        if (string.IsNullOrWhiteSpace(request.ReasonCode))
        {
            return OperationResult<Order>.Fail("A cancellation reason is required.");
        }

        string reasonText;
        string? reasonCode = null;
        if (_cancellationReasons is not null)
        {
            var code = request.ReasonCode.Trim().ToUpperInvariant();
            var reason = await _cancellationReasons.FirstOrDefaultAsync(r => r.IsActive && r.Code == code, ct);
            if (reason is null)
            {
                return OperationResult<Order>.Fail("Select an active cancellation reason.");
            }

            reasonCode = reason.Code;
            reasonText = reason.Text;
            var comment = request.Comment?.Trim();
            if (reason.RequiresComment && string.IsNullOrEmpty(comment))
            {
                return OperationResult<Order>.Fail($"{reason.Text} needs a comment saying why the order is cancelled.");
            }

            if (!string.IsNullOrEmpty(comment))
            {
                reasonText = $"{reason.Text}: {comment}";
                if (reasonText.Length > MaxCancellationReasonLength)
                {
                    return OperationResult<Order>.Fail($"Shorten the comment: the reason and comment together must fit in {MaxCancellationReasonLength} characters.");
                }
            }
        }
        else
        {
            reasonText = request.ReasonCode.Trim();
        }

        if (_allocations is not null
            && await _allocations.AnyAsync(
                a => a.OrderId == orderId && a.Status == AllocationStatus.Reserved, ct))
        {
            return OperationResult<Order>.Fail("Release allocated units before cancelling this order.");
        }

        var previousStatus = order.Status;
        order.Status = OrderStatus.Cancelled;
        order.CancellationReasonCode = reasonCode;
        order.CancellationReason = reasonText;

        var activeLines = await _orderLines.ListAsync(l => l.OrderId == orderId && l.IsActive, ct);
        var validation = OrderValidator.Validate(
            order,
            activeLines,
            patientExists: true,
            encounterExists: true,
            encounterBelongsToPatient: true,
            orderingLocationExists: true,
            orderingLocationActive: true);

        if (validation.IsHardStopped)
        {
            return OperationResult<Order>.Fail(validation.HardStops.First().Message);
        }

        await CancelPendingTestLinesAsync(orderId, activeLines, ct);

        _orders.Update(order);
        if (_orderActions is not null)
        {
            var pending = await _orderActions.ListAsync(
                a => a.OrderId == orderId && a.Status == OrderActionStatus.Pending, ct);
            foreach (var action in pending)
            {
                action.Status = OrderActionStatus.Cancelled;
                _orderActions.Update(action);
            }
        }

        _audit?.Record(
            AuditEventType.OrderChange,
            nameof(Order),
            order.Id,
            oldValue: new { Status = previousStatus },
            newValue: new { order.Status, order.CancellationReason },
            reason: order.CancellationReason);
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Order>.Ok(order);
    }

    /// <summary>
    /// Pending test lines leave the worklist when the order is cancelled. A verified result stays
    /// so completed testing remains on the chart.
    /// </summary>
    /// <summary>
    /// An inbound order control (ORC-1) against an existing order. Cancel and discontinue take the chart's checks: an
    /// order with units still reserved is refused (release them first), the test lines not yet verified are cancelled
    /// (verified results stay reported), and the sender's reason (ORC-16) is recorded. End-user testing pass 27: an EHR
    /// cancel had been applied with no reason and left the order's pending lines active.
    /// </summary>
    public async Task<OperationResult<string>> ApplyInterfaceOrderControlAsync(Order order, string? control, string? reason, CancellationToken ct = default)
    {
        var isCancel = string.Equals(control?.Trim(), "CA", StringComparison.OrdinalIgnoreCase)
            || string.Equals(control?.Trim(), "DC", StringComparison.OrdinalIgnoreCase);
        if (isCancel && _allocations is not null
            && await _allocations.AnyAsync(a => a.OrderId == order.Id && a.Status == AllocationStatus.Reserved, ct))
        {
            return OperationResult<string>.Fail(
                $"{OrderControlRule.ReservedCode}: Units are reserved for order {order.OrderNumber}. Release them, then cancel the order in the LIS or replay this message.");
        }

        var previousStatus = order.Status;
        var applied = OrderControlRule.Apply(order, control, reason);
        if (applied.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<string>.Fail(applied.Message);
        }

        _orders.Update(order);
        if (isCancel && previousStatus != order.Status)
        {
            await CancelPendingTestLinesAsync(order.Id, await _orderLines.ListAsync(l => l.OrderId == order.Id && l.IsActive, ct), ct);
        }

        return OperationResult<string>.Ok(applied.Message);
    }

    private async Task CancelPendingTestLinesAsync(
        long orderId,
        IReadOnlyList<OrderLine> activeLines,
        CancellationToken ct)
    {
        var verifiedCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (_results is not null)
        {
            var verified = await _results.ListAsync(
                r => r.OrderId == orderId && r.Status == ResultStatus.Verified && r.SupersededByResultId == null,
                ct);
            foreach (var result in verified)
            {
                verifiedCodes.Add(result.TestCode);
            }
        }

        foreach (var line in activeLines.Where(l => l.LineCategory == OrderCategory.Test))
        {
            var alreadyVerified = line.ResultStatus == ResultStatus.Verified
                || (line.TestCode is not null && verifiedCodes.Contains(line.TestCode));
            if (alreadyVerified)
            {
                continue;
            }

            var tracked = await _orderLines.FirstOrDefaultAsync(l => l.Id == line.Id, ct);
            if (tracked is null)
            {
                continue;
            }

            tracked.IsActive = false;
            tracked.FulfillmentStatus = FulfillmentStatus.Cancelled;
        }
    }

    public async Task<OperationResult<PatientOrderDto>> LinkSpecimenAsync(
        long patientId,
        long orderId,
        LinkOrderSpecimenRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var unauthorized = await RejectUnauthorizedAsync<PatientOrderDto>(OrderAuthorizationRule.EvaluateLink, ct);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        return await LinkSpecimenCoreAsync(patientId, orderId, request, ct);
    }

    private async Task<OperationResult<PatientOrderDto>> LinkSpecimenCoreAsync(
        long patientId,
        long orderId,
        LinkOrderSpecimenRequest request,
        CancellationToken ct)
    {
        var order = await _orders.FirstOrDefaultAsync(o => o.Id == orderId && o.PatientId == patientId, ct);
        if (order is null)
        {
            return OperationResult<PatientOrderDto>.Fail("Order not found.");
        }

        var merged = await RejectMergedPatientMessageAsync(patientId, ct);
        if (merged is not null)
        {
            return OperationResult<PatientOrderDto>.Fail(merged);
        }

        var editRule = OrderValidator.ValidateEditable(order);
        if (editRule is not null)
        {
            return OperationResult<PatientOrderDto>.Fail(editRule.Message);
        }

        var specimen = await _specimens.GetByIdAsync(request.SpecimenId, ct);
        if (specimen is null)
        {
            return OperationResult<PatientOrderDto>.Fail("Specimen not found.");
        }

        if (specimen.PatientId != patientId)
        {
            return OperationResult<PatientOrderDto>.Fail("Specimen does not belong to this patient.");
        }

        // OCD-058: a reaction workup order may use an expired (pre-transfusion) specimen.
        var expiredAllowed = ReactionWorkupSpecimenRule.AllowsExpiredSpecimen(order.OrderType,
            _policy is null || await _policy.GetReactionWorkupOnExpiredSpecimenAsync(ct));
        if (specimen.Status != SpecimenStatus.Accepted
            && !(expiredAllowed && specimen.Status == SpecimenStatus.Expired))
        {
            return OperationResult<PatientOrderDto>.Fail(
                $"Only Accepted specimens can be linked. Specimen {specimen.AccessionNumber} is {specimen.Status}.");
        }

        if (!expiredAllowed && specimen.ExpiresUtc.HasValue && specimen.ExpiresUtc.Value <= _clock.UtcNow)
        {
            return OperationResult<PatientOrderDto>.Fail(
                $"Specimen {specimen.AccessionNumber} has expired and cannot be linked.");
        }

        if (await OrderHasProductLineAsync(orderId, ct)
            && _antibodyScreen is not null
            && !await _antibodyScreen.HasCompletedTypeAndScreenAsync(specimen.Id, _clock.UtcNow, ct))
        {
            return OperationResult<PatientOrderDto>.Fail(
                $"Only active specimens with a completed type and screen can be linked to a product order. Specimen {specimen.AccessionNumber} does not qualify.");
        }

        await SyncOrderSpecimenAsync(orderId, specimen.Id, ct);
        _audit?.Record(
            AuditEventType.OrderChange,
            nameof(Order),
            order.Id,
            newValue: new { order.OrderNumber, SpecimenId = specimen.Id, specimen.AccessionNumber },
            reason: "Specimen linked to order.");
        await _unitOfWork.SaveChangesAsync(ct);

        var updated = (await ListByPatientAsync(patientId, ct: ct)).FirstOrDefault(o => o.Id == orderId);
        return updated is null
            ? OperationResult<PatientOrderDto>.Fail("Order not found after linking specimen.")
            : OperationResult<PatientOrderDto>.Ok(updated);
    }

    public Task AssociateCurrentSpecimenAsync(long orderId, long patientId, long encounterId, CancellationToken ct) =>
        AssociateCurrentSpecimenAsync(orderId, patientId, encounterId, requireCompletedTypeAndScreen: false, ct);

    public async Task AssociateCurrentSpecimenAsync(
        long orderId,
        long patientId,
        long encounterId,
        bool requireCompletedTypeAndScreen,
        CancellationToken ct)
    {
        var specimen = await ResolveCurrentSpecimenAsync(patientId, encounterId, requireCompletedTypeAndScreen, ct);
        if (specimen is null)
        {
            return;
        }

        await SyncOrderSpecimenAsync(orderId, specimen.Id, ct);
    }

    private async Task<OrderRuleOutcome> ApplyOrderRulesAsync(
        long patientId,
        Order order,
        IReadOnlyList<OrderLine> lines,
        string? specimenType,
        CancellationToken ct)
    {
        if (_ruleEngine is null)
        {
            return new OrderRuleOutcome(lines, Array.Empty<RuleResult>(), null, Array.Empty<RuleExecutionLog>());
        }

        return await _ruleEngine.ApplyOrderRulesAsync(patientId, order, lines, specimenType, ct);
    }

    /// <summary>
    /// Specimen type the order will end up linked to. The link itself is made after the
    /// order is saved, but rules need the value while the lines are still pending.
    /// </summary>
    private async Task<string?> PeekSpecimenTypeAsync(
        long patientId,
        long encounterId,
        long? specimenId,
        CancellationToken ct)
    {
        if (_ruleEngine is null)
        {
            return null;
        }

        var specimen = specimenId is > 0
            ? await _specimens.GetByIdAsync(specimenId.Value, ct)
            : await ResolveCurrentSpecimenAsync(patientId, encounterId, requireCompletedTypeAndScreen: false, ct);

        return string.IsNullOrWhiteSpace(specimen?.SpecimenType) ? null : specimen!.SpecimenType;
    }

    private async Task<bool> OrderHasProductLineAsync(long orderId, CancellationToken ct)
    {
        var lines = await _orderLines.ListAsync(
            l => l.OrderId == orderId && l.IsActive && l.LineCategory == OrderCategory.Product, ct);
        return lines.Count > 0;
    }

    private async Task<Specimen?> ResolveCurrentSpecimenAsync(
        long patientId,
        long encounterId,
        bool requireCompletedTypeAndScreen,
        CancellationToken ct)
    {
        var now = _clock.UtcNow;
        var specimens = await _specimens.ListAsync(s =>
            s.PatientId == patientId
            && s.Status == SpecimenStatus.Accepted
            && (s.ExpiresUtc == null || s.ExpiresUtc > now), ct);

        if (requireCompletedTypeAndScreen && _antibodyScreen is not null)
        {
            var qualifying = await _antibodyScreen.ListCompletedTypeAndScreenSpecimenIdsAsync(patientId, now, ct);
            specimens = specimens.Where(s => qualifying.Contains(s.Id)).ToList();
        }

        return specimens
            .OrderByDescending(s => s.EncounterId == encounterId)
            .ThenByDescending(s => s.CollectedUtc)
            .FirstOrDefault();
    }

    private async Task SyncOrderSpecimenAsync(long orderId, long specimenId, CancellationToken ct)
    {
        var existing = await _orderSpecimens.ListAsync(os => os.OrderId == orderId, ct);
        var primary = existing.FirstOrDefault(l => l.IsPrimary) ?? existing.FirstOrDefault();
        if (primary is not null)
        {
            if (primary.SpecimenId == specimenId)
            {
                return;
            }

            var tracked = await _orderSpecimens.FirstOrDefaultAsync(os => os.Id == primary.Id, ct);
            if (tracked is not null)
            {
                tracked.SpecimenId = specimenId;
                _orderSpecimens.Update(tracked);
            }
        }
        else
        {
            await _orderSpecimens.AddAsync(new OrderSpecimen
            {
                OrderId = orderId,
                SpecimenId = specimenId,
                IsPrimary = true
            }, ct);
        }

        await _unitOfWork.SaveChangesAsync(ct);
    }

    private static string Truncate(string value, int max) => value.Length <= max ? value : value[..max];

    private async Task<IReadOnlyList<OrderLine>> BuildLinesAsync(
        IReadOnlyList<OrderLineInputDto> inputs,
        IReadOnlyDictionary<long, ProductType> productTypes,
        CancellationToken ct)
    {
        var lines = new List<OrderLine>();
        var lineNumber = 1;

        foreach (var input in inputs)
        {
            if (input.LineCategory == OrderCategory.Test)
            {
                if (string.IsNullOrWhiteSpace(input.TestCode))
                {
                    continue;
                }

                var code = input.TestCode.Trim().ToUpperInvariant();
                lines.Add(new OrderLine
                {
                    LineNumber = lineNumber++,
                    LineCategory = OrderCategory.Test,
                    LineName = await ResolveTestNameAsync(code, ct),
                    TestCode = code,
                    GrouperCode = string.IsNullOrWhiteSpace(input.GrouperCode) ? null : input.GrouperCode.Trim().ToUpperInvariant(),
                    OrderType = OrderLineBuilder.MapTestOrderType(code)
                });
            }
            else if (input.LineCategory == OrderCategory.Product && input.ProductTypeId is > 0)
            {
                if (!productTypes.TryGetValue(input.ProductTypeId.Value, out var productType))
                {
                    throw new InvalidOperationException($"Product type {input.ProductTypeId.Value} not found.");
                }

                if (RequestedVolumeRule.Validate(input.RequestedVolumeMl) is { } volumeProblem)
                {
                    throw new InvalidOperationException(volumeProblem);
                }

                lines.Add(new OrderLine
                {
                    LineNumber = lineNumber++,
                    LineCategory = OrderCategory.Product,
                    LineName = productType.Name,
                    ProductTypeId = productType.Id,
                    RequestedVolumeMl = input.RequestedVolumeMl,
                    OrderType = OrderType.Other,
                    FulfillmentStatus = FulfillmentStatus.Ordered
                });
            }
        }

        return lines;
    }

    private async Task<IReadOnlyList<OrderLineInputDto>> ExpandGrouperLinesAsync(
        IReadOnlyList<OrderLineInputDto> inputs,
        CancellationToken ct)
    {
        var groupers = await _testGroupers.ListAsync(g => g.IsActive && !g.IsDraft, ct);
        var grouperByCode = groupers.ToDictionary(g => g.Code, StringComparer.OrdinalIgnoreCase);

        var expanded = new List<OrderLineInputDto>();
        foreach (var input in inputs)
        {
            if (input.LineCategory != OrderCategory.Test || string.IsNullOrWhiteSpace(input.TestCode))
            {
                expanded.Add(input);
                continue;
            }

            var code = input.TestCode.Trim().ToUpperInvariant();
            if (grouperByCode.TryGetValue(code, out var grouper))
            {
                foreach (var member in TestGrouperMembers.Parse(grouper.MemberTestsJson).OrderBy(m => m.SortOrder))
                {
                    expanded.Add(new OrderLineInputDto(OrderCategory.Test, member.TestCode, null, grouper.Code));
                }
            }
            else
            {
                expanded.Add(input);
            }
        }

        var seenTests = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return expanded.Where(line =>
        {
            if (line.LineCategory != OrderCategory.Test || string.IsNullOrWhiteSpace(line.TestCode))
            {
                return true;
            }

            return seenTests.Add(line.TestCode.Trim().ToUpperInvariant());
        }).ToList();
    }

    private async Task<string> ResolveTestNameAsync(string testCode, CancellationToken ct)
    {
        var definition = await _testDefinitions.FirstOrDefaultAsync(
            t => t.Code == testCode && t.IsActive, ct);
        return definition?.Name ?? testCode;
    }

    private async Task<Dictionary<long, ProductType>> LoadProductTypeMapAsync(CancellationToken ct) =>
        (await _productTypes.ListAsync(ct)).ToDictionary(p => p.Id);

    private async Task<(long? Id, string? Name)> ResolveOrderingProviderAsync(long? providerId, CancellationToken ct)
    {
        if (providerId is not > 0)
        {
            return (null, null);
        }

        var provider = await _providers.GetByIdAsync(providerId.Value, ct);
        if (provider is null || !provider.IsActive)
        {
            return (null, null);
        }

        return (provider.Id, provider.Name);
    }

    private async Task<string?> RejectMergedPatientMessageAsync(long patientId, CancellationToken ct)
    {
        var patient = await _patients.GetByIdAsync(patientId, ct);
        if (patient is null)
        {
            return null;
        }

        var clinical = PatientMergeRule.EvaluateClinicalUse(patient.Status, _policy is not null && await _policy.GetBlockInactivePatientClinicalUseAsync(ct));
        return clinical.Severity == RuleSeverity.HardStop ? clinical.Message : null;
    }

    private async Task<OperationResult<T>?> RejectUnauthorizedAsync<T>(
        Func<bool, RuleResult> evaluate, CancellationToken ct)
    {
        if (_permissions is null)
        {
            return null;
        }

        var userName = _currentUser?.UserName ?? string.Empty;
        var allowed = await _permissions.HasPermissionAsync(userName, PermissionCodes.PatientWrite, ct);
        var auth = evaluate(allowed);
        return auth.Severity == RuleSeverity.HardStop
            ? OperationResult<T>.Fail(auth.Message)
            : null;
    }

    private async Task<EvaluationResult<Order>?> EvaluateCrossmatchDowngradeAsync(
        long patientId,
        IReadOnlyList<OrderLine> builtLines,
        UpdateOrderRequest request,
        CancellationToken ct)
    {
        if (_antibodyScreen is null)
        {
            return null;
        }

        var requiresComplex = await _antibodyScreen.RequiresComplexCrossmatchAsync(patientId, ct);
        var selectedType = await ResolveSelectedCrossmatchTypeAsync(builtLines, ct);
        if (selectedType is null)
        {
            return null;
        }

        var overrideAttempted = !string.IsNullOrWhiteSpace(request.OverrideReason)
            && !string.IsNullOrWhiteSpace(request.AuthorizedBy);
        var rule = AntibodyHistoryCrossmatchRule.Evaluate(
            requiresComplex, selectedType.Value, overrideAuthorized: false);
        if (rule.Severity == RuleSeverity.HardStop)
        {
            return EvaluationResult<Order>.Blocked(new RuleEvaluation([rule]));
        }

        if (rule.Severity != RuleSeverity.Warning)
        {
            return null;
        }

        if (!overrideAttempted)
        {
            return EvaluationResult<Order>.Blocked(
                OverrideFieldsRule.WithMissing(new RuleEvaluation([rule]), request.OverrideReason, request.AuthorizedBy));
        }

        if (_exceptionDefinitions is null || _permissions is null || _currentUser is null)
        {
            return EvaluationResult<Order>.Blocked(new RuleEvaluation([rule]));
        }

        var definition = await _exceptionDefinitions.FirstOrDefaultAsync(
            e => e.RuleCode == AntibodyHistoryCrossmatchRule.RuleCode && e.IsActive, ct);
        var userLevel = await _permissions.GetMaxSecurityLevelAsync(_currentUser.UserName, ct);
        var access = ExceptionOverridePolicy.EvaluateAccess(
            userLevel, definition, AntibodyHistoryCrossmatchRule.RuleCode);
        if (access.Severity == RuleSeverity.HardStop)
        {
            return EvaluationResult<Order>.Blocked(new RuleEvaluation([access, rule]));
        }

        return null;
    }

    private async Task<bool> ShouldRecordCrossmatchDowngradeAsync(
        long patientId,
        IReadOnlyList<OrderLine> builtLines,
        UpdateOrderRequest request,
        CancellationToken ct)
    {
        if (_antibodyScreen is null
            || string.IsNullOrWhiteSpace(request.OverrideReason)
            || string.IsNullOrWhiteSpace(request.AuthorizedBy))
        {
            return false;
        }

        var requiresComplex = await _antibodyScreen.RequiresComplexCrossmatchAsync(patientId, ct);
        var selectedType = await ResolveSelectedCrossmatchTypeAsync(builtLines, ct);
        return requiresComplex && selectedType == ResultValueType.Crossmatch;
    }

    private async Task<ResultValueType?> ResolveSelectedCrossmatchTypeAsync(
        IReadOnlyList<OrderLine> lines,
        CancellationToken ct)
    {
        ResultValueType? selected = null;
        foreach (var line in lines.Where(l => l.LineCategory == OrderCategory.Test && !string.IsNullOrWhiteSpace(l.TestCode)))
        {
            var code = line.TestCode!.Trim().ToUpperInvariant();
            var test = await _testDefinitions.FirstOrDefaultAsync(t => t.IsActive && !t.IsDraft && t.Code == code, ct);
            if (test is null || !TestDefinitionValidator.IsCrossmatchResultType(test.ResultValueType))
            {
                continue;
            }

            if (test.ResultValueType == ResultValueType.Crossmatch)
            {
                return ResultValueType.Crossmatch;
            }

            selected = test.ResultValueType;
        }

        return selected;
    }

    public async Task<OperationResult<OrderLine>> UpdateLineCommentAsync(
        long patientId,
        long orderId,
        long lineId,
        UpdateOrderLineCommentRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var unauthorized = await RejectUnauthorizedAsync<OrderLine>(OrderAuthorizationRule.EvaluateUpdate, ct);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        var order = await _orders.FirstOrDefaultAsync(o => o.Id == orderId && o.PatientId == patientId, ct);
        if (order is null)
        {
            return OperationResult<OrderLine>.Fail("Order not found.");
        }

        var line = await _orderLines.FirstOrDefaultAsync(l => l.Id == lineId && l.OrderId == orderId, ct);
        if (line is null)
        {
            return OperationResult<OrderLine>.Fail("Order line not found.");
        }

        var comment = NormalizeComment(request.Comment);
        if (comment is { Length: > 2000 })
        {
            return OperationResult<OrderLine>.Fail("Comment cannot exceed 2000 characters.");
        }

        var previous = line.Comment;
        line.Comment = comment;
        _orderLines.Update(line);
        _audit?.Record(
            AuditEventType.OrderChange,
            nameof(OrderLine),
            line.Id,
            oldValue: new { Comment = previous },
            newValue: new { Comment = comment },
            reason: "Test comment updated.");
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<OrderLine>.Ok(line);
    }

    /// <summary>
    /// Changes (or clears) an open order's needed-by time, as when a surgery is moved; the earlier time stays in the audit
    /// trail. A time before the order was placed is refused; a completed, cancelled, or discontinued order is not changed.
    /// </summary>
    public async Task<OperationResult<Order>> SetNeededByAsync(long patientId, long orderId, SetOrderNeededByRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var unauthorized = await RejectUnauthorizedAsync<Order>(OrderAuthorizationRule.EvaluateUpdate, ct);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        var order = await _orders.FirstOrDefaultAsync(o => o.Id == orderId && o.PatientId == patientId, ct);
        if (order is null)
        {
            return OperationResult<Order>.Fail("Order not found.");
        }

        if (order.Status is OrderStatus.Completed or OrderStatus.Cancelled or OrderStatus.Discontinued)
        {
            return OperationResult<Order>.Fail($"The order is {order.Status}; its needed-by time is not changed.");
        }

        var check = OrderNeededByRule.Evaluate(order.OrderedUtc, request.NeededByUtc);
        if (check.Severity == RuleSeverity.HardStop)
        {
            return OperationResult<Order>.Fail(check.Message);
        }

        var previous = order.NeededByUtc;
        if (previous == request.NeededByUtc)
        {
            return OperationResult<Order>.Ok(order);
        }

        order.NeededByUtc = request.NeededByUtc;
        _orders.Update(order);
        _audit?.Record(
            AuditEventType.OrderChange,
            nameof(Order),
            order.Id,
            oldValue: new { NeededByUtc = previous },
            newValue: new { order.OrderNumber, order.NeededByUtc },
            reason: request.NeededByUtc is null ? "Needed-by time cleared." : "Needed-by time changed.");
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<Order>.Ok(order);
    }

    public async Task<OperationResult<OrderActionDto>> AddActionAsync(
        long patientId,
        long orderId,
        AddOrderActionRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var unauthorized = await RejectUnauthorizedAsync<OrderActionDto>(OrderAuthorizationRule.EvaluateUpdate, ct);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        return await AttachActionCoreAsync(patientId, orderId, request.ActionDefinitionId, request.OrderLineId, ct);
    }

    public async Task<OperationResult<bool>> RemoveActionAsync(
        long patientId,
        long orderId,
        long orderActionId,
        CancellationToken ct = default)
    {
        var unauthorized = await RejectUnauthorizedAsync<bool>(OrderAuthorizationRule.EvaluateUpdate, ct);
        if (unauthorized is not null)
        {
            return unauthorized;
        }

        if (_orderActions is null)
        {
            return OperationResult<bool>.Fail("Order actions are not configured.");
        }

        var order = await _orders.FirstOrDefaultAsync(o => o.Id == orderId && o.PatientId == patientId, ct);
        if (order is null)
        {
            return OperationResult<bool>.Fail("Order not found.");
        }

        var action = await _orderActions.FirstOrDefaultAsync(
            a => a.Id == orderActionId && a.OrderId == orderId, ct);
        if (action is null)
        {
            return OperationResult<bool>.Fail("Order action not found.");
        }

        var validation = OrderActionValidator.ValidateRemove(action.Status);
        if (validation.IsHardStopped)
        {
            return OperationResult<bool>.Fail(validation.HardStops.First().Message);
        }

        action.Status = OrderActionStatus.Cancelled;
        _orderActions.Update(action);
        _audit?.Record(
            AuditEventType.OrderChange,
            nameof(OrderAction),
            action.Id,
            oldValue: new { action.Status, action.ActionDefinitionId },
            newValue: new { Status = OrderActionStatus.Cancelled },
            reason: "Pending order action removed.");
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<bool>.Ok(true);
    }

    private async Task<OperationResult<bool>> AttachActionsAsync(
        long patientId,
        long orderId,
        IReadOnlyList<long> actionDefinitionIds,
        CancellationToken ct)
    {
        foreach (var actionDefinitionId in actionDefinitionIds.Distinct())
        {
            var result = await AttachActionCoreAsync(patientId, orderId, actionDefinitionId, null, ct);
            if (!result.Succeeded)
            {
                return OperationResult<bool>.Fail(result.Error ?? "Action could not be added.");
            }
        }

        return OperationResult<bool>.Ok(true);
    }

    private async Task<OperationResult<OrderActionDto>> AttachActionCoreAsync(
        long patientId,
        long orderId,
        long actionDefinitionId,
        long? orderLineId,
        CancellationToken ct)
    {
        if (_orderActions is null || _actionDefinitions is null)
        {
            return OperationResult<OrderActionDto>.Fail("Order actions are not configured.");
        }

        var order = await _orders.FirstOrDefaultAsync(o => o.Id == orderId && o.PatientId == patientId, ct);
        if (order is null)
        {
            return OperationResult<OrderActionDto>.Fail("Order not found.");
        }

        var lines = await _orderLines.ListAsync(l => l.OrderId == orderId && l.IsActive, ct);
        var hasProductLine = lines.Any(l => l.LineCategory == OrderCategory.Product);
        var definition = await _actionDefinitions.GetByIdAsync(actionDefinitionId, ct);
        var duplicate = await _orderActions.AnyAsync(
            a => a.OrderId == orderId
                 && a.ActionDefinitionId == actionDefinitionId
                 && a.Status == OrderActionStatus.Pending,
            ct);
        var validation = OrderActionValidator.ValidateAttach(hasProductLine, definition, duplicate);
        if (validation.IsHardStopped)
        {
            return OperationResult<OrderActionDto>.Fail(validation.HardStops.First().Message);
        }

        long? lineId = orderLineId;
        if (lineId is null)
        {
            lineId = lines.FirstOrDefault(l => l.LineCategory == OrderCategory.Product)?.Id;
        }

        var action = new OrderAction
        {
            OrderId = orderId,
            OrderLineId = lineId,
            ActionDefinitionId = actionDefinitionId,
            Status = OrderActionStatus.Pending
        };
        await _orderActions.AddAsync(action, ct);
        _audit?.Record(
            AuditEventType.OrderChange,
            nameof(OrderAction),
            0,
            newValue: new { orderId, actionDefinitionId, Code = definition!.Code },
            reason: "Modification action added to product order.");
        await _unitOfWork.SaveChangesAsync(ct);
        return OperationResult<OrderActionDto>.Ok(OrderActionDto.From(action, definition));
    }

    private static string? NormalizeComment(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
