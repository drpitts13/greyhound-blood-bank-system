using BloodBankLIS.Application.PatientWorkspace;
using BloodBankLIS.Domain.Enums;
using BloodBankLIS.Web.Components.Shared;
using Bunit;

namespace BloodBankLIS.Help.Tests;

/// <summary>Test history offers Correct on a current verified result (user request after end-user testing loop 3).</summary>
public class TestHistoryCorrectTests : BunitContext
{
    private static PatientTestHistoryRowDto Row(long id, ResultStatus status, bool current, int version = 1) =>
        new(id, new DateTime(2026, 11, 6, 9, 30, 0, DateTimeKind.Utc), "ABORH", "ABO/Rh Type", "O|Positive", null,
            "ACC0001", 5, 7, "ORD0001", version, "tech2", status, ResultSource.Manual, current, null);

    // TEST-BB-1526: Correct shows only on the current verified version, only for a user who may correct, and hands
    // that row to the chart, which opens the tube's results with the correction form open.
    [Fact]
    public void Correct_OnlyOnCurrentVerified_AndHandsTheRowBack()
    {
        CannedApi.Register(this, new Dictionary<string, object>());
        var rows = new List<PatientTestHistoryRowDto>
        {
            Row(1, ResultStatus.Verified, current: true),
            Row(2, ResultStatus.Corrected, current: false),
            Row(3, ResultStatus.Invalidated, current: true),
        };
        PatientTestHistoryRowDto? picked = null;

        var page = Render<PatientChartTestHistoryTab>(p => p
            .Add(x => x.PatientId, 1)
            .Add(x => x.Rows, rows)
            .Add(x => x.CanCorrect, true)
            .Add(x => x.OnCorrect, (PatientTestHistoryRowDto h) => picked = h));

        var buttons = page.FindAll("[data-history-correct]");
        Assert.Single(buttons);
        buttons[0].Click();
        Assert.Equal(1, picked?.ResultId);

        var readOnly = Render<PatientChartTestHistoryTab>(p => p
            .Add(x => x.PatientId, 1)
            .Add(x => x.Rows, rows)
            .Add(x => x.CanCorrect, false));
        Assert.Empty(readOnly.FindAll("[data-history-correct]"));
    }
}
