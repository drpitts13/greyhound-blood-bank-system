using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BloodBankLIS.Application.Results;
using BloodBankLIS.Domain.Entities;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BloodBankLIS.Api.Tests;

/// <summary>One electronic signature authorizes one result override, through the real API.</summary>
public sealed class ResultOverrideSignatureApiTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private const string Header = "X-Esignature-Id";

    private static async Task<long> SignAsync(HttpClient client, string action = "ResultOverride")
    {
        var response = await client.PostAsJsonAsync("/api/signatures",
            new { action, meaningOfSignature = "I approve", contextType = "TestResult", reauthenticationSecret = "demo" });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt64();
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, string url, object body, long signatureId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body, body.GetType()) };
        request.Headers.Add(Header, signatureId.ToString());
        return await client.SendAsync(request);
    }

    private static Task<HttpResponseMessage> VerifyAsync(HttpClient client, long resultId, long signatureId, long? claimed = null) =>
        SendAsync(client, $"/api/results/{resultId}/verify",
            new VerifyResultRequest("Confirmed retype", "Dr. Test", AboRhHistoryResolution.Retain, claimed ?? signatureId), signatureId);

    /// <summary>Results typed by someone else that disagree with the patient's type on file.</summary>
    private Task<List<long>> AddDisagreeingResultsAsync(int count) => api.WithDbAsync(async db =>
    {
        var typed = await db.Set<PatientBloodTypeHistory>().Where(h => h.IsCurrent && h.Abo == AboGroup.O).Select(h => h.PatientId).ToListAsync();
        var specimen = await db.Specimens.FirstAsync(s => typed.Contains(s.PatientId));
        var results = Enumerable.Range(0, count).Select(_ => new TestResult
        {
            SpecimenId = specimen.Id,
            PatientId = specimen.PatientId,
            TestCode = ResultService.AboRhTestCode,
            Value = AboRhResultValue.Format(AboGroup.AB, RhType.Negative),
            Status = ResultStatus.Entered,
            EnteredBy = "someone.else",
            EnteredUtc = DateTime.UtcNow
        }).ToList();
        db.AddRange(results);
        await db.SaveChangesAsync();
        return results.Select(r => r.Id).ToList();
    });

    private Task<ResultStatus> StatusAsync(long id) =>
        api.WithDbAsync(db => db.Set<TestResult>().Where(r => r.Id == id).Select(r => r.Status).SingleAsync());

    [Fact]
    public async Task Verify_UsesTheSignatureOnce_AndRecordsTheOneThatWasChecked()
    {
        var admin = await api.SignedInAsync("admin");
        var ids = await AddDisagreeingResultsAsync(2);
        var signature = await SignAsync(admin);

        var first = await VerifyAsync(admin, ids[0], signature, claimed: 999_999);
        Assert.True(first.IsSuccessStatusCode, await first.Content.ReadAsStringAsync());
        Assert.Equal(signature, await api.WithDbAsync(db => db.Overrides.Where(o => o.ContextType == nameof(TestResult) && o.ContextId == ids[0]).Select(o => o.SignatureId).SingleAsync()));
        Assert.NotNull(await api.WithDbAsync(db => db.ElectronicSignatures.Where(s => s.Id == signature).Select(s => s.ConsumedUtc).SingleAsync()));

        var reused = await VerifyAsync(admin, ids[1], signature);
        Assert.Equal(HttpStatusCode.Forbidden, reused.StatusCode);
        Assert.Equal(ResultStatus.Entered, await StatusAsync(ids[1]));

        var signedAgain = await VerifyAsync(admin, ids[1], await SignAsync(admin));
        Assert.True(signedAgain.IsSuccessStatusCode, await signedAgain.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Verify_AtTheSameMoment_OneSignatureOverridesOneResult()
    {
        var admin = await api.SignedInAsync("admin");
        var ids = await AddDisagreeingResultsAsync(4);
        var signature = await SignAsync(admin);

        var responses = await Task.WhenAll(ids.Select(id => VerifyAsync(admin, id, signature)));

        Assert.Single(responses, r => r.IsSuccessStatusCode);
        Assert.All(responses.Where(r => !r.IsSuccessStatusCode), r => Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode));
        var statuses = new List<ResultStatus>();
        foreach (var id in ids) statuses.Add(await StatusAsync(id));
        Assert.Single(statuses, s => s == ResultStatus.Verified);
    }

    [Fact]
    public async Task Verify_RefusesASignatureMadeForAnotherAction()
    {
        var admin = await api.SignedInAsync("admin");
        var id = (await AddDisagreeingResultsAsync(1))[0];

        var response = await VerifyAsync(admin, id, await SignAsync(admin, "IssueOverride"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(ResultStatus.Entered, await StatusAsync(id));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Save_ChecksTheSignature_AndUsesItOnce(bool markComplete)
    {
        var admin = await api.SignedInAsync("admin");
        SaveTestResultRequest Save(long signature) => new(
            SpecimenId: 0, OrderId: 0, OrderLineId: 0, TestCode: "NONE", Value: "x", Units: null, Interpretation: null, Abo: null, RhD: null,
            Subtests: null, MarkComplete: markComplete, CorrectionReason: null, UnitNumber: null, CrossmatchMethod: null, CrossmatchResult: null,
            AntibodyScreenNegative: null, SignatureId: signature);
        var signature = await SignAsync(admin);

        Assert.Equal(HttpStatusCode.Forbidden, (await admin.PostAsJsonAsync("/api/results/save", Save(signature))).StatusCode);
        // The save itself is refused (no such specimen), but the signature is spent before it is tried.
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(admin, "/api/results/save", Save(signature), signature)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await SendAsync(admin, "/api/results/save", Save(signature), signature)).StatusCode);
    }
}
