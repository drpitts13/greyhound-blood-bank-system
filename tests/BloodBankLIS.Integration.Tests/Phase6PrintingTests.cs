using BloodBankLIS.Application.Abstractions;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Infrastructure.Audit;
using BloodBankLIS.Infrastructure.Persistence;
using BloodBankLIS.Printing;
using BloodBankLIS.Printing.Rendering;
using BloodBankLIS.Printing.Templates;
using Microsoft.EntityFrameworkCore;

namespace BloodBankLIS.Integration.Tests;

public class Phase6PrintingTests : IClassFixture<SqliteContextFactory>
{
    private readonly SqliteContextFactory _factory;

    public Phase6PrintingTests(SqliteContextFactory factory) => _factory = factory;

    private PrintService Printing(BloodBankDbContext c, IPermissionEvaluator? permissions = null) =>
        new(new EfRepository<PrintJob>(c), new EfRepository<Specimen>(c), new EfRepository<Patient>(c),
            new EfRepository<Issue>(c), new EfRepository<BloodUnit>(c), new EfRepository<ProductType>(c),
            new EfRepository<Crossmatch>(c), new EfRepository<PatientBloodTypeHistory>(c),
            c, _factory.Clock, _factory.CurrentUser, new AuditWriter(c, _factory.Clock, _factory.CurrentUser),
            new ILabelRenderer[] { new ZplLabelRenderer(), new PreviewLabelRenderer(), new PdfLabelRenderer() },
            permissions);

    private async Task<long> CreatePatientAsync(BloodBankDbContext c, string mrn)
    {
        var patient = new Patient
        {
            MedicalRecordNumber = mrn,
            LastName = "Print",
            FirstName = "Test",
            DateOfBirth = new DateOnly(1985, 3, 4),
            Sex = Sex.Male
        };
        c.Patients.Add(patient);
        await c.SaveChangesAsync();
        return patient.Id;
    }

    [Fact]
    public async Task PrintMany_PrintsEachNumberOnce_AndNamesTheOnesItCannot()
    {
        await using var c = _factory.Create();
        var patientId = await CreatePatientAsync(c, "PRT-MANY");
        foreach (var n in new[] { "MANY-1", "MANY-2" }) c.Specimens.Add(new Specimen { AccessionNumber = n, PatientId = patientId, SpecimenType = "EDTA", CollectedUtc = _factory.Clock.UtcNow, Status = SpecimenStatus.Accepted });
        await c.SaveChangesAsync();

        var rows = (await Printing(c).PrintManyAsync(new(PrintJobType.SpecimenLabel, ["MANY-1", " MANY-2 ", "MANY-1", "NOPE"]))).Value!;
        Assert.Equal(["MANY-1", "MANY-2", "NOPE"], rows.Select(r => r.Item));
        Assert.Equal([true, true, false], rows.Select(r => r.JobId is not null));
        Assert.Contains("No specimen", rows[2].Problem);

        var one = await Printing(c).GetPdfAsync([rows[0].JobId!.Value]);
        var both = await Printing(c).GetPdfAsync([rows[0].JobId!.Value, rows[1].JobId!.Value]);
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(both!, 0, 4));
        Assert.True(both!.Length > one!.Length);
        Assert.Null(await Printing(c).GetPdfAsync([999_999]));
        Assert.False((await Printing(c).PrintManyAsync(new(PrintJobType.ProductLabel, [" "]))).Succeeded);
    }

    [Fact]
    public async Task PrintSpecimenLabel_CreatesPrintedJobWithZplAndPayload()
    {
        long specimenId;
        await using (var setup = _factory.Create())
        {
            var patientId = await CreatePatientAsync(setup, "PRT-100");
            var specimen = new Specimen
            {
                AccessionNumber = "ACC-PRT-1",
                PatientId = patientId,
                SpecimenType = "EDTA",
                CollectedUtc = _factory.Clock.UtcNow.AddHours(-1),
                Status = SpecimenStatus.Accepted
            };
            setup.Specimens.Add(specimen);
            await setup.SaveChangesAsync();
            specimenId = specimen.Id;
        }

        await using var context = _factory.Create();
        var result = await Printing(context).PrintSpecimenLabelAsync(specimenId, new PrintRequest());

        Assert.True(result.Succeeded);
        var job = result.Value!;
        Assert.Equal(PrintJobType.SpecimenLabel, job.JobType);
        Assert.Equal(PrintJobStatus.Printed, job.Status);
        Assert.False(job.IsReprint);
        Assert.StartsWith("^XA", job.RenderedZpl);
        Assert.Contains("ACC-PRT-1", job.RenderedZpl);
        Assert.Contains("ACC-PRT-1", job.PayloadJson);

        var printEvent = await context.AuditEvents.ToListAsync();
        Assert.Contains(printEvent, e =>
            e.EntityType == nameof(PrintJob)
            && e.EventType == AuditEventType.Print
            && e.EntityId == job.Id
            && e.Reason == "SpecimenLabel printed.");

        // TEST-BB-1045: the job list names what was printed, not "Specimen#16" (end-user testing pass 32).
        Assert.Equal("Specimen ACC-PRT-1", (await Printing(context).SummariesAsync(await context.PrintJobs.ToListAsync())).Single(j => j.Id == job.Id).ContextName);
    }

    [Fact]
    public async Task PrintSpecimenLabel_WritesPrint()
    {
        var jobId = await PrintASpecimenLabelAsync("PRT-PRINT-EVT", "ACC-PRT-PRINT-EVT");

        await using var verify = _factory.Create();
        var events = await verify.AuditEvents.ToListAsync();
        Assert.Contains(events, e =>
            e.EntityType == nameof(PrintJob)
            && e.EventType == AuditEventType.Print
            && e.EntityId == jobId);
    }

    [Fact]
    public async Task PrintSpecimenLabel_PreviewFormat_RendersHumanReadableProof()
    {
        long specimenId;
        await using (var setup = _factory.Create())
        {
            var patientId = await CreatePatientAsync(setup, "PRT-150");
            var specimen = new Specimen
            {
                AccessionNumber = "ACC-PRT-150",
                PatientId = patientId,
                SpecimenType = "Serum",
                CollectedUtc = _factory.Clock.UtcNow.AddHours(-1),
                Status = SpecimenStatus.Accepted
            };
            setup.Specimens.Add(specimen);
            await setup.SaveChangesAsync();
            specimenId = specimen.Id;
        }

        await using var context = _factory.Create();
        var result = await Printing(context).PrintSpecimenLabelAsync(specimenId, new PrintRequest(LabelFormat.Preview));

        Assert.True(result.Succeeded);
        Assert.Equal(LabelFormat.Preview, result.Value!.Format);
        Assert.Contains("LABEL", result.Value.RenderedZpl);
        Assert.DoesNotContain("^XA", result.Value.RenderedZpl);
    }

    [Fact]
    public async Task PrintSpecimenLabel_PdfFormat_StoresPdfBytes()
    {
        long specimenId;
        await using (var setup = _factory.Create())
        {
            var patientId = await CreatePatientAsync(setup, "PRT-PDF");
            var specimen = new Specimen
            {
                AccessionNumber = "ACC-PDF-1",
                PatientId = patientId,
                SpecimenType = "EDTA",
                CollectedUtc = _factory.Clock.UtcNow.AddHours(-1),
                Status = SpecimenStatus.Accepted
            };
            setup.Specimens.Add(specimen);
            await setup.SaveChangesAsync();
            specimenId = specimen.Id;
        }

        await using var context = _factory.Create();
        var result = await Printing(context).PrintSpecimenLabelAsync(specimenId, new PrintRequest(LabelFormat.Pdf));

        Assert.True(result.Succeeded, result.Error);
        var job = result.Value!;
        Assert.Equal(LabelFormat.Pdf, job.Format);
        Assert.Equal(PrintDeliveryStatus.NotSent, job.DeliveryStatus);
        Assert.Null(job.RenderedZpl);
        Assert.NotNull(job.RenderedPdf);
        Assert.True(job.RenderedPdf!.Length > 4);
        Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(job.RenderedPdf, 0, 4));
        Assert.Contains("ACC-PDF-1", job.PayloadJson);
    }

    [Fact]
    public async Task PrintSpecimenLabel_MissingSpecimen_Fails()
    {
        await using var context = _factory.Create();
        var result = await Printing(context).PrintSpecimenLabelAsync(999999, new PrintRequest());

        Assert.False(result.Succeeded);
        Assert.Contains("not found", result.Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PrintCompatibilityTag_BuildsPtagFromIssueRecord()
    {
        long issueId;
        await using (var setup = _factory.Create())
        {
            var patientId = await CreatePatientAsync(setup, "PRT-200");
            var (unitId, _) = await CreateUnitAsync(setup, "W-PRT-200");
            var issue = new Issue
            {
                BloodProductId = unitId,
                PatientId = patientId,
                IssuedUtc = _factory.Clock.UtcNow,
                IssuedBy = "tech",
                IssueType = IssueType.Standard,
                Status = IssueStatus.Issued
            };
            setup.Issues.Add(issue);
            await setup.SaveChangesAsync();
            issueId = issue.Id;
        }

        await using var context = _factory.Create();
        var result = await Printing(context).PrintCompatibilityTagAsync(issueId, new PrintRequest());

        Assert.True(result.Succeeded);
        Assert.Equal(PrintJobType.CompatibilityTag, result.Value!.JobType);
        Assert.Contains("W-PRT-200", result.Value.RenderedZpl);
        Assert.Equal(nameof(Issue), result.Value.ContextType);
        Assert.StartsWith("Unit W-PRT-200 issued to ", (await Printing(context).SummariesAsync(await context.PrintJobs.ToListAsync())).Single(j => j.Id == result.Value.Id).ContextName);
    }

    [Fact]
    public async Task PrintComponentLabel_IncludesDinAndProductAndSupportsReprint()
    {
        long unitId;
        await using (var setup = _factory.Create())
        {
            var (id, _) = await CreateUnitAsync(setup, "U-ISBT-1");
            var unit = await setup.BloodUnits.FindAsync(id);
            unit!.Din = "W000011234567";
            unit.ProductCodeData = "E0206V00";
            unit.AboRhdCode = "62";
            await setup.SaveChangesAsync();
            unitId = id;
        }

        long jobId;
        await using (var context = _factory.Create())
        {
            var result = await Printing(context).PrintComponentLabelAsync(unitId, new PrintRequest());
            Assert.True(result.Succeeded);
            Assert.Equal(PrintJobType.ProductLabel, result.Value!.JobType);
            Assert.Equal(ComponentLabelTemplate.TemplateCode, result.Value.TemplateCode);
            Assert.Contains("W000011234567", result.Value.RenderedZpl);
            Assert.Contains("E0206V00", result.Value.RenderedZpl);
            Assert.Equal(nameof(BloodUnit), result.Value.ContextType);
            jobId = result.Value.Id;
        }

        await using var reprintCtx = _factory.Create();
        var reprint = await Printing(reprintCtx).ReprintAsync(jobId, "Torn bag label");
        Assert.True(reprint.Succeeded);
        Assert.True(reprint.Value!.IsReprint);
        Assert.Contains("W000011234567", reprint.Value.RenderedZpl);
    }

    // TEST-BB-1116 (end-user testing pass 102): a component label prints and reprints while the unit is in stock and in
    // date; once the unit is discarded neither a new label nor a reprint is printed, and an expired unit gets none.
    [Fact]
    public async Task ComponentLabel_NotForUnitsExpiredOrOutOfStock()
    {
        long unitId, expiredId;
        await using (var setup = _factory.Create())
        {
            (unitId, _) = await CreateUnitAsync(setup, $"U-LBL-{Guid.NewGuid():N}"[..14]);
            (expiredId, _) = await CreateUnitAsync(setup, $"U-LBX-{Guid.NewGuid():N}"[..14]);
            (await setup.BloodUnits.FindAsync(expiredId))!.ExpiresUtc = _factory.Clock.UtcNow.AddHours(-1);
            await setup.SaveChangesAsync();
        }

        await using var c = _factory.Create();
        var printed = await Printing(c).PrintComponentLabelAsync(unitId, new PrintRequest());
        Assert.True(printed.Succeeded, printed.Error);
        Assert.True((await Printing(c).ReprintAsync(printed.Value!.Id, "Smudged")).Succeeded);

        (await c.BloodUnits.FindAsync(unitId))!.Status = UnitStatus.Discarded;
        await c.SaveChangesAsync();
        Assert.Contains("is Discarded", (await Printing(c).PrintComponentLabelAsync(unitId, new PrintRequest())).Error);
        Assert.Contains("is Discarded", (await Printing(c).ReprintAsync(printed.Value.Id, "Smudged")).Error);
        Assert.Contains("expired", (await Printing(c).PrintComponentLabelAsync(expiredId, new PrintRequest())).Error);
    }

    [Fact]
    public async Task Reprint_WithoutReason_IsRejected()
    {
        long jobId = await PrintASpecimenLabelAsync("PRT-300", "ACC-PRT-300");

        await using var context = _factory.Create();
        var result = await Printing(context).ReprintAsync(jobId, "   ");

        Assert.False(result.Succeeded);
        Assert.Contains("reason", result.Error!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Reprint_WithReason_CreatesReprintJobAndAuditEvent()
    {
        long jobId = await PrintASpecimenLabelAsync("PRT-400", "ACC-PRT-400");

        await using (var context = _factory.Create())
        {
            var result = await Printing(context).ReprintAsync(jobId, "Label jammed in printer");
            Assert.True(result.Succeeded);
            Assert.True(result.Value!.IsReprint);
            Assert.Equal("Label jammed in printer", result.Value.ReprintReason);
            Assert.NotEqual(jobId, result.Value.Id);
        }

        await using var verify = _factory.Create();
        var reprintEvent = await verify.AuditEvents.FirstOrDefaultAsync(
            e => e.EntityType == nameof(PrintJob) && e.EventType == AuditEventType.Reprint && e.EntityId == jobId);
        Assert.NotNull(reprintEvent);
        Assert.Contains("jammed", reprintEvent!.Reason!);
    }

    [Fact]
    public async Task PrintSpecimenLabel_WithoutPrintLabel_IsRejected()
    {
        long specimenId;
        await using (var setup = _factory.Create())
        {
            var patientId = await CreatePatientAsync(setup, "PRT-PERM-1");
            var specimen = new Specimen
            {
                AccessionNumber = "ACC-PRT-PERM-1",
                PatientId = patientId,
                SpecimenType = "EDTA",
                CollectedUtc = _factory.Clock.UtcNow.AddHours(-1),
                Status = SpecimenStatus.Accepted
            };
            setup.Specimens.Add(specimen);
            await setup.SaveChangesAsync();
            specimenId = specimen.Id;
        }

        await using var context = _factory.Create();
        var before = await context.PrintJobs.CountAsync();
        var denied = await Printing(context, new FixedPermissionEvaluator(1, PermissionCodes.PatientWrite))
            .PrintSpecimenLabelAsync(specimenId, new PrintRequest());
        Assert.False(denied.Succeeded);
        Assert.Contains("print.label", denied.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(before, await context.PrintJobs.CountAsync());

        var allowed = await Printing(context, new FixedPermissionEvaluator(1, PermissionCodes.PrintLabel))
            .PrintSpecimenLabelAsync(specimenId, new PrintRequest());
        Assert.True(allowed.Succeeded);
        Assert.Equal(PrintJobType.SpecimenLabel, allowed.Value!.JobType);
    }

    [Fact]
    public async Task Reprint_WithoutPrintReprint_IsRejected()
    {
        long jobId = await PrintASpecimenLabelAsync("PRT-PERM-2", "ACC-PRT-PERM-2");

        await using var context = _factory.Create();
        var before = await context.PrintJobs.CountAsync();
        var denied = await Printing(context, new FixedPermissionEvaluator(1, PermissionCodes.PrintLabel))
            .ReprintAsync(jobId, "Label jammed in printer");
        Assert.False(denied.Succeeded);
        Assert.Contains("print.reprint", denied.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(before, await context.PrintJobs.CountAsync());

        var allowed = await Printing(context, new FixedPermissionEvaluator(1, PermissionCodes.PrintReprint))
            .ReprintAsync(jobId, "Label jammed in printer");
        Assert.True(allowed.Succeeded);
        Assert.True(allowed.Value!.IsReprint);
    }

    private async Task<long> PrintASpecimenLabelAsync(string mrn, string accession)
    {
        long specimenId;
        await using (var setup = _factory.Create())
        {
            var patientId = await CreatePatientAsync(setup, mrn);
            var specimen = new Specimen
            {
                AccessionNumber = accession,
                PatientId = patientId,
                SpecimenType = "EDTA",
                CollectedUtc = _factory.Clock.UtcNow.AddHours(-1),
                Status = SpecimenStatus.Accepted
            };
            setup.Specimens.Add(specimen);
            await setup.SaveChangesAsync();
            specimenId = specimen.Id;
        }

        await using var context = _factory.Create();
        var result = await Printing(context).PrintSpecimenLabelAsync(specimenId, new PrintRequest());
        Assert.True(result.Succeeded);
        return result.Value!.Id;
    }

    private static async Task<(long unitId, long productTypeId)> CreateUnitAsync(BloodBankDbContext c, string unitNumber)
    {
        var product = new ProductType
        {
            ProductCode = $"PC-{unitNumber}",
            Name = "Red Blood Cells",
            ComponentClass = ComponentClass.RedBloodCells,
            RequiresCrossmatch = true
        };
        c.ProductTypes.Add(product);
        await c.SaveChangesAsync();

        var unit = new BloodUnit
        {
            UnitNumber = unitNumber,
            ProductTypeId = product.Id,
            Abo = AboGroup.O,
            RhD = RhType.Negative,
            ExpiresUtc = DateTime.UtcNow.AddDays(20),
            Status = UnitStatus.Available
        };
        c.BloodUnits.Add(unit);
        await c.SaveChangesAsync();
        return (unit.Id, product.Id);
    }
}
