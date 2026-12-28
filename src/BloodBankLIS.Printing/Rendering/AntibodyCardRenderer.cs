using BloodBankLIS.Domain.Rules;
using BloodBankLIS.Application.Patients;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace BloodBankLIS.Printing.Rendering;

/// <summary>One letter page with a wallet card to cut out at the bottom.</summary>
public sealed class AntibodyCardRenderer : IAntibodyCardRenderer
{
    static AntibodyCardRenderer()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.ThrowOnMissingTextGlyphs = false;
    }

    public byte[] ToPdf(AntibodyCardModel model) => Document.Create(container => container.Page(page =>
    {
        page.Size(PageSizes.Letter);
        page.Margin(54);
        page.DefaultTextStyle(style => style.FontSize(11));
        page.Content().Column(column =>
        {
            column.Spacing(10);
            column.Item().Text("Blood antibody information").FontSize(18).Bold();
            column.Item().Text($"{model.PrintedUtc:MMMM d, yyyy}");
            column.Item().Text($"{model.PatientName}    Date of birth {model.DateOfBirth:yyyy-MM-dd}    MRN {model.MedicalRecordNumber}").SemiBold();
            column.Item().Text(
                "Our blood bank found one or more red cell antibodies in your blood. These antibodies "
                + "can affect how blood is chosen for you. Finding matching blood can take longer than usual.");
            column.Item().Text(
                "Carry the card below. Show it to your care team before a planned surgery or transfusion, during pregnancy, and "
                + "whenever you are treated at another hospital. An antibody can become too weak to detect later, so the card matters "
                + "even when a new test is negative.");
            column.Item().Text(
                "For hospital staff: this is a history record, not a current test result. Test a new specimen and make your own "
                + "transfusion decision.").Italic();
            column.Item().PaddingTop(16).Text("Cut along the line and fold.").FontSize(8);
            column.Item().Width(324).Border(1).BorderColor(Colors.Grey.Darken1).Padding(10).Column(card =>
            {
                card.Spacing(3);
                card.Item().Text("RED CELL ANTIBODY CARD").FontSize(11).Bold();
                card.Item().Text(model.PatientName).SemiBold();
                card.Item().Text($"DOB {model.DateOfBirth:yyyy-MM-dd}    MRN {model.MedicalRecordNumber}").FontSize(9);
                if (model.BloodType is not null) card.Item().Text($"Blood type on record: {model.BloodType}").FontSize(9);
                card.Item().PaddingTop(3).Text("Antibodies").FontSize(9).Bold();
                card.Item().Text(string.Join("; ", model.Antibodies)).SemiBold();
                if (model.Requirements.Count > 0)
                {
                    card.Item().PaddingTop(3).Text("Transfusion requirements").FontSize(9).Bold();
                    card.Item().Text(string.Join("; ", model.Requirements)).FontSize(9);
                }

                card.Item().PaddingTop(3).Text("Blood bank phone: ______________________").FontSize(9);
                card.Item().Text($"History record printed {model.PrintedUtc.FacilityDay()}. Not a current test result.").FontSize(7).Italic();
            });
        });
        page.Footer().Text($"Printed {model.PrintedUtc.FacilityStamp()} by {model.PrintedBy}").FontSize(8);
    })).GeneratePdf();
}
