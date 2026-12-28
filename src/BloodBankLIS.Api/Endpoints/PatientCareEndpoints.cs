using BloodBankLIS.Api.Auth;
using BloodBankLIS.Application.Patients;
using BloodBankLIS.Application.Specimens;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;

namespace BloodBankLIS.Api.Endpoints;

/// <summary>Consent, family links, cord blood, genotype, laboratory values, platelet response, care plans, adsorption, and specimen follow-up.</summary>
public static class PatientCareEndpoints
{
    public sealed record DayBody(DateOnly On);

    public static void MapPatientCareEndpoints(this WebApplication app)
    {
        var chart = app.MapGroup("/api/patients/{patientId:long}").WithTags("Patient care").RequireAuthenticatedUser();
        var care = app.MapGroup("/api/patient-care").WithTags("Patient care").RequireAuthenticatedUser();

        chart.MapGet("/consents", async (long patientId, ConsentService service, CancellationToken ct) => Results.Ok(await service.ListAsync(patientId, ct)));
        chart.MapGet("/consent-notice", async (long patientId, ComponentClass? component, ConsentService service, CancellationToken ct) => Results.Ok(new { notice = await service.NoticeAsync(patientId, component, ct) }));
        chart.MapPost("/consents", async (long patientId, SaveConsentRequest request, ConsentService service, CancellationToken ct) => EndpointResults.From(await service.AddAsync(patientId, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.PatientWrite);
        care.MapPost("/consents/{id:long}/end", async (long id, ReasonBody body, ConsentService service, CancellationToken ct) => EndpointResults.From(await service.EndAsync(id, body.Reason, ct), x => new { x.Id })).RequirePermission(PermissionCodes.PatientWrite);

        chart.MapGet("/family", async (long patientId, MaternalService service, CancellationToken ct) => Results.Ok(await service.GetAsync(patientId, ct)));
        chart.MapPost("/family/mother", async (long patientId, LinkFamilyRequest request, MaternalService service, CancellationToken ct) => EndpointResults.From(await service.LinkAsync(patientId, request.MotherMrn, ct), x => new { x.Id })).RequirePermission(PermissionCodes.PatientWrite);
        care.MapPost("/family/{id:long}/end", async (long id, ReasonBody body, MaternalService service, CancellationToken ct) => EndpointResults.From(await service.UnlinkAsync(id, body.Reason, ct), x => new { x.Id })).RequirePermission(PermissionCodes.PatientWrite);
        chart.MapGet("/cord-blood", async (long patientId, MaternalService service, CancellationToken ct) => Results.Ok(await service.ListCordAsync(patientId, ct)));
        chart.MapPost("/cord-blood", async (long patientId, SaveCordWorkupRequest request, MaternalService service, CancellationToken ct) => EndpointResults.From(await service.SaveCordAsync(patientId, null, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.ImmunoRecord);
        chart.MapPut("/cord-blood/{id:long}", async (long patientId, long id, SaveCordWorkupRequest request, MaternalService service, CancellationToken ct) => EndpointResults.From(await service.SaveCordAsync(patientId, id, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.ImmunoRecord);
        care.MapPost("/cord-blood/{id:long}/complete", async (long id, MaternalService service, CancellationToken ct) => EndpointResults.From(await service.CompleteCordAsync(id, ct), x => new { x.Id })).RequirePermission(PermissionCodes.ImmunoRecord);
        care.MapPost("/cord-blood/{id:long}/void", async (long id, ReasonBody body, MaternalService service, CancellationToken ct) => EndpointResults.From(await service.VoidCordAsync(id, body.Reason, ct), x => new { x.Id })).RequirePermission(PermissionCodes.ImmunoRecord);

        chart.MapGet("/genotypes", async (long patientId, GenotypeService service, CancellationToken ct) => Results.Ok(await service.ListAsync(patientId, ct)));
        chart.MapPost("/genotypes", async (long patientId, SaveGenotypeRequest request, GenotypeService service, CancellationToken ct) => EndpointResults.From(await service.AddAsync(patientId, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.ImmunoRecord);
        care.MapPost("/genotypes/{id:long}/review", async (long id, ReviewGenotypeRequest request, GenotypeService service, CancellationToken ct) => EndpointResults.From(await service.ReviewAsync(id, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.ImmunoRecord);

        chart.MapGet("/lab-values", async (long patientId, int? days, LabValueService service, CancellationToken ct) => Results.Ok(await service.ListAsync(patientId, days ?? 90, ct)));
        chart.MapPost("/lab-values", async (long patientId, AddLabValueRequest request, LabValueService service, CancellationToken ct) => EndpointResults.From(await service.AddAsync(patientId, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.ResultEnter);
        care.MapGet("/lab-codes", async (LabValueService service, CancellationToken ct) => Results.Ok(await service.CodesAsync(ct)));

        chart.MapGet("/platelet-responses", async (long patientId, PlateletResponseService service, CancellationToken ct) => Results.Ok(await service.GetAsync(patientId, ct)));
        chart.MapPost("/platelet-responses", async (long patientId, SavePlateletResponseRequest request, PlateletResponseService service, CancellationToken ct) => EndpointResults.From(await service.AddAsync(patientId, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.ResultEnter);
        care.MapPost("/platelet-responses/{id:long}/void", async (long id, ReasonBody body, PlateletResponseService service, CancellationToken ct) => EndpointResults.From(await service.VoidAsync(id, body.Reason, ct), x => new { x.Id })).RequirePermission(PermissionCodes.ResultEnter);

        chart.MapGet("/care-plans", async (long patientId, CarePlanService service, CancellationToken ct) => Results.Ok(await service.ListForPatientAsync(patientId, ct)));
        care.MapGet("/care-plans", async (int? days, CarePlanService service, CancellationToken ct) => Results.Ok(await service.ListDueAsync(days ?? 14, ct)));
        chart.MapPost("/care-plans", async (long patientId, SaveCarePlanRequest request, CarePlanService service, CancellationToken ct) => EndpointResults.From(await service.SaveAsync(patientId, null, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.PatientWrite);
        chart.MapPut("/care-plans/{id:long}", async (long patientId, long id, SaveCarePlanRequest request, CarePlanService service, CancellationToken ct) => EndpointResults.From(await service.SaveAsync(patientId, id, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.PatientWrite);
        care.MapPost("/care-plans/{id:long}/transfused", async (long id, DayBody body, CarePlanService service, CancellationToken ct) => EndpointResults.From(await service.TransfusedAsync(id, body.On, ct), x => new { x.Id })).RequirePermission(PermissionCodes.PatientWrite);
        care.MapPost("/care-plans/{id:long}/end", async (long id, ReasonBody body, CarePlanService service, CancellationToken ct) => EndpointResults.From(await service.EndAsync(id, body.Reason, ct), x => new { x.Id })).RequirePermission(PermissionCodes.PatientWrite);

        chart.MapGet("/adsorptions", async (long patientId, AdsorptionService service, CancellationToken ct) => Results.Ok(await service.GetAsync(patientId, ct)));
        chart.MapPost("/adsorptions", async (long patientId, SaveAdsorptionRequest request, AdsorptionService service, CancellationToken ct) => EndpointResults.From(await service.SaveAsync(patientId, null, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.ImmunoRecord);
        chart.MapPut("/adsorptions/{id:long}", async (long patientId, long id, SaveAdsorptionRequest request, AdsorptionService service, CancellationToken ct) => EndpointResults.From(await service.SaveAsync(patientId, id, request, ct), x => new { x.Id })).RequirePermission(PermissionCodes.ImmunoRecord);
        care.MapPost("/adsorptions/{id:long}/complete", async (long id, AdsorptionService service, CancellationToken ct) => EndpointResults.From(await service.CompleteAsync(id, ct), x => new { x.Id })).RequirePermission(PermissionCodes.ImmunoRecord);
        care.MapPost("/adsorptions/{id:long}/void", async (long id, ReasonBody body, AdsorptionService service, CancellationToken ct) => EndpointResults.From(await service.VoidAsync(id, body.Reason, ct), x => new { x.Id })).RequirePermission(PermissionCodes.ImmunoRecord);

        var specimens = app.MapGroup("/api/specimen-follow-up").WithTags("Specimens").RequireAuthenticatedUser();
        specimens.MapGet("/expiring", async (SpecimenFollowUpService service, CancellationToken ct) => Results.Ok(await service.ExpiringAsync(ct)));
        specimens.MapGet("/recollections", async (SpecimenFollowUpService service, CancellationToken ct) => Results.Ok(await service.RecollectionsAsync(ct)));
        specimens.MapPost("/recollections/{id:long}/notified", async (long id, RejectionNotifiedRequest request, SpecimenFollowUpService service, CancellationToken ct) => EndpointResults.From(await service.NotifiedAsync(id, request.Person, ct), x => new { x.Id })).RequireAnyPermission(PermissionCodes.SpecimenReject, PermissionCodes.SpecimenAccession);
        specimens.MapPost("/recollections/{id:long}/close", async (long id, ReasonBody body, SpecimenFollowUpService service, CancellationToken ct) => EndpointResults.From(await service.CloseAsync(id, body.Reason, ct), x => new { x.Id })).RequireAnyPermission(PermissionCodes.SpecimenReject, PermissionCodes.SpecimenAccession);
        specimens.MapGet("/rejections", async (DateOnly from, DateOnly to, SpecimenFollowUpService service, CancellationToken ct) =>
            Results.Ok(await service.ReportAsync(FacilityTime.StartOfDayUtc(from), FacilityTime.StartOfDayUtc(to.AddDays(1)), ct))).RequirePermission(PermissionCodes.ReportRun);
    }
}
