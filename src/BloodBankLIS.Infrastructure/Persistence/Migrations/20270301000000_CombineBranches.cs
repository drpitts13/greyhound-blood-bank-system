using System;
using BloodBankLIS.Infrastructure.Reporting;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BloodBankLIS.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Joins two lines of development that had each added screens for the same work. Where both did, one is kept and the
    /// other's records move to it.
    /// </summary>
    public partial class CombineBranches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // These tables were made with a plain binary column, so a second person's change was never noticed.
            foreach (var table in new[]
            {
                "EquipmentCheckRecords", "EquipmentChecks", "Equipment", "InstrumentValueTranslations", "InterfaceUnmappedValues", "PatientDuplicateDismissals", "RhigEvaluations", "RhigLots", "SpecimenStorageEvents", "TestResultReagentLots"
            })
            {
                migrationBuilder.DropColumn(name: "RowVersion", table: table);
                migrationBuilder.AddColumn<byte[]>(name: "RowVersion", table: table, type: "rowversion", rowVersion: true, nullable: true);
            }

            // Deviations: one person responsible.
            migrationBuilder.Sql("""
                UPDATE Deviations SET AssignedTo = Owner WHERE AssignedTo IS NULL AND Owner IS NOT NULL;
                """);

            migrationBuilder.DropColumn(name: "Owner", table: "Deviations");

            // Outages: one list. The paper-form entries follow their outage.
            migrationBuilder.AddColumn<int>(name: "FormsUsed", table: "DowntimeEpisodes", type: "int", nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "ClosedUtc", table: "DowntimeEpisodes", type: "datetime2", nullable: true);
            migrationBuilder.AddColumn<string>(name: "ClosedBy", table: "DowntimeEpisodes", type: "nvarchar(100)", maxLength: 100, nullable: true);
            migrationBuilder.AddColumn<string>(name: "CloseComment", table: "DowntimeEpisodes", type: "nvarchar(500)", maxLength: 500, nullable: true);
            migrationBuilder.DropForeignKey(name: "FK_DowntimeEntries_DowntimeOutages_OutageId", table: "DowntimeEntries");
            migrationBuilder.Sql("""
                DECLARE @map TABLE (OldId bigint NOT NULL, NewId bigint NOT NULL);
                MERGE DowntimeEpisodes AS t
                USING (SELECT o.*, (SELECT MIN(e.Id) FROM DowntimeEpisodes e WHERE e.StartedUtc = o.StartedUtc AND e.Description = o.Description) AS SameId FROM DowntimeOutages o) AS s
                ON t.Id = s.SameId
                WHEN MATCHED THEN UPDATE SET FormsUsed = s.FormsUsed, ClosedUtc = s.ClosedUtc, ClosedBy = s.ClosedBy, CloseComment = s.CloseComment
                WHEN NOT MATCHED THEN INSERT (StartedUtc, EndedUtc, Description, FormsUsed, ClosedUtc, ClosedBy, CloseComment, CreatedUtc, CreatedBy, ModifiedUtc, ModifiedBy)
                    VALUES (s.StartedUtc, s.EndedUtc, s.Description, s.FormsUsed, s.ClosedUtc, s.ClosedBy, s.CloseComment, s.CreatedUtc, s.OpenedBy, s.ModifiedUtc, s.ModifiedBy)
                OUTPUT s.Id, inserted.Id INTO @map (OldId, NewId);
                UPDATE d SET OutageId = m.NewId FROM DowntimeEntries d JOIN @map m ON m.OldId = d.OutageId;
                DELETE FROM DowntimeOutages;
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_DowntimeEntries_DowntimeEpisodes_OutageId", table: "DowntimeEntries", column: "OutageId",
                principalTable: "DowntimeEpisodes", principalColumn: "Id", onDelete: ReferentialAction.Restrict);

            // Override review: the answer is on the override. A review row remains only to name the deviation it opened.
            migrationBuilder.Sql("""
                UPDATE o SET ReviewOutcome = CASE r.Outcome WHEN 1 THEN 2 ELSE 1 END, ReviewedBy = r.ReviewedBy, ReviewedUtc = r.ReviewedUtc, ReviewNote = r.Comment
                FROM Overrides o JOIN OverrideReviews r ON r.OverrideId = o.Id WHERE o.ReviewedUtc IS NULL;
                DELETE FROM OverrideReviews WHERE DeviationId IS NULL;
                """);

            migrationBuilder.DropColumn(name: "Outcome", table: "OverrideReviews");
            migrationBuilder.DropColumn(name: "Comment", table: "OverrideReviews");
            migrationBuilder.DropColumn(name: "ReviewedBy", table: "OverrideReviews");
            migrationBuilder.DropColumn(name: "ReviewedUtc", table: "OverrideReviews");
            migrationBuilder.DropIndex(name: "IX_OverrideReviews_DeviationId", table: "OverrideReviews");
            migrationBuilder.AlterColumn<long>(name: "DeviationId", table: "OverrideReviews", type: "bigint", nullable: false, oldClrType: typeof(long), oldType: "bigint", oldNullable: true);
            migrationBuilder.CreateIndex(name: "IX_OverrideReviews_DeviationId", table: "OverrideReviews", column: "DeviationId");

            // Equipment: one list. Checks set up on the earlier screen are not copied, because they work differently; its
            // tables stay in the database when they hold anything.
            migrationBuilder.DropForeignKey(name: "FK_ModificationRuns_EquipmentItems_EquipmentId", table: "ModificationRuns");
            migrationBuilder.Sql("""
                INSERT INTO Equipment (Code, Name, Kind, Location, SerialNumber, IsActive, OutOfServiceUtc, OutOfServiceReason, OutOfServiceBy, CreatedUtc, CreatedBy, ModifiedUtc, ModifiedBy)
                SELECT LEFT(i.AssetTag, 40), i.Name, N'Other', i.Location, i.SerialNumber, CASE WHEN i.Status = 2 THEN 0 ELSE 1 END,
                    CASE WHEN i.Status = 1 THEN COALESCE(i.ModifiedUtc, i.CreatedUtc) END, CASE WHEN i.Status = 1 THEN LEFT(i.StatusReason, 500) END,
                    CASE WHEN i.Status = 1 THEN COALESCE(i.ModifiedBy, i.CreatedBy) END, i.CreatedUtc, i.CreatedBy, i.ModifiedUtc, i.ModifiedBy
                FROM EquipmentItems i WHERE NOT EXISTS (SELECT 1 FROM Equipment e WHERE e.Code = LEFT(i.AssetTag, 40));
                UPDATE r SET EquipmentId = e.Id FROM ModificationRuns r JOIN EquipmentItems i ON i.Id = r.EquipmentId JOIN Equipment e ON e.Code = LEFT(i.AssetTag, 40);
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_ModificationRuns_Equipment_EquipmentId", table: "ModificationRuns", column: "EquipmentId",
                principalTable: "Equipment", principalColumn: "Id", onDelete: ReferentialAction.Restrict);

            // Mother and infant, possible duplicates, coolers, tube storage, and MTP packs: one place each.
            migrationBuilder.Sql("""
                UPDATE p SET MotherPatientId = l.MotherPatientId FROM Patients p JOIN MaternalLinks l ON l.PatientId = p.Id AND l.EndedUtc IS NULL WHERE p.MotherPatientId IS NULL;
                DELETE FROM MaternalLinks WHERE EndedUtc IS NULL;
                """);

            migrationBuilder.Sql("""
                INSERT INTO PatientDuplicateDismissals (FirstPatientId, SecondPatientId, ReviewedReasons, Reason, DismissedBy, DismissedUtc, CreatedUtc, CreatedBy, ModifiedUtc, ModifiedBy)
                SELECT CASE WHEN r.FirstPatientId < r.SecondPatientId THEN r.FirstPatientId ELSE r.SecondPatientId END,
                    CASE WHEN r.FirstPatientId < r.SecondPatientId THEN r.SecondPatientId ELSE r.FirstPatientId END,
                    N'Same name and date of birth', r.Reason, r.ReviewedBy, r.ReviewedUtc, r.CreatedUtc, r.CreatedBy, r.ModifiedUtc, r.ModifiedBy
                FROM DuplicatePatientReviews r
                WHERE NOT EXISTS (SELECT 1 FROM PatientDuplicateDismissals d WHERE d.FirstPatientId IN (r.FirstPatientId, r.SecondPatientId) AND d.SecondPatientId IN (r.FirstPatientId, r.SecondPatientId));
                DELETE FROM DuplicatePatientReviews;
                """);

            migrationBuilder.Sql("""
                INSERT INTO TransportContainers (Code, Name, ContainerType, Description, ValidatedHours, SortOrder, IsActive, CreatedUtc, CreatedBy, ModifiedUtc, ModifiedBy)
                SELECT c.Code, c.Code, 0, LEFT(CONCAT(c.Description, CASE WHEN c.ValidatedThrough IS NOT NULL THEN CONCAT(N' (validated through ', CONVERT(varchar(10), c.ValidatedThrough, 23), N')') END), 500), FLOOR(c.HoldHours), 0, c.IsActive, c.CreatedUtc, c.CreatedBy, c.ModifiedUtc, c.ModifiedBy
                FROM TransportCoolers c WHERE LEN(c.Code) <= 20 AND NOT EXISTS (SELECT 1 FROM TransportContainers t WHERE t.Code = c.Code);
                """);

            migrationBuilder.Sql("""
                UPDATE s SET StorageLocation = COALESCE(s.StorageLocation, LEFT(x.Rack + N' ' + x.Position, 100)), StoredUtc = COALESCE(s.StoredUtc, x.StoredUtc),
                    StoredBy = COALESCE(s.StoredBy, x.StoredBy), DiscardedUtc = COALESCE(s.DiscardedUtc, x.DiscardedUtc), DiscardedBy = COALESCE(s.DiscardedBy, x.DiscardedBy)
                FROM Specimens s JOIN SpecimenStorage x ON x.Id = (SELECT MAX(y.Id) FROM SpecimenStorage y WHERE y.SpecimenId = s.Id) WHERE x.RetrievedUtc IS NULL OR x.DiscardedUtc IS NOT NULL;
                """);

            migrationBuilder.Sql("""
                INSERT INTO MtpPackDefinitions (Code, Name, RedCellUnits, PlasmaUnits, PlateletUnits, CryoUnits, WholeBloodUnits, SortOrder, IsActive, CreatedUtc, CreatedBy, ModifiedUtc, ModifiedBy)
                SELECT CONCAT(N'PACK', r.Id), r.Name, r.RedCells, r.Plasma, r.Platelets, r.Cryo, 0, r.SortOrder, r.IsActive, r.CreatedUtc, r.CreatedBy, r.ModifiedUtc, r.ModifiedBy
                FROM MtpRoundPackDefinitions r WHERE NOT EXISTS (SELECT 1 FROM MtpPackDefinitions d WHERE d.Name = r.Name OR d.Code = CONCAT(N'PACK', r.Id));
                DELETE FROM MtpRoundPackDefinitions;
                """);

            // The earlier tables go only when nothing is left in them. History that has no place in the kept screens stays.
            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM CoolerTrips) AND NOT EXISTS (SELECT 1 FROM TransportCoolers WHERE LEN(Code) > 20)
                BEGIN DROP TABLE CoolerTrips; DROP TABLE TransportCoolers; END;
                IF NOT EXISTS (SELECT 1 FROM MtpRounds) AND NOT EXISTS (SELECT 1 FROM MassiveTransfusionEvents) BEGIN DROP TABLE MtpRounds; DROP TABLE MassiveTransfusionEvents; END;
                IF NOT EXISTS (SELECT 1 FROM EquipmentTasks) AND NOT EXISTS (SELECT 1 FROM EquipmentServiceRecords)
                BEGIN DROP TABLE EquipmentServiceRecords; DROP TABLE EquipmentTasks; DROP TABLE EquipmentItems; END;
                IF NOT EXISTS (SELECT 1 FROM MaternalLinks) DROP TABLE MaternalLinks;
                IF NOT EXISTS (SELECT 1 FROM SpecimenStorage) DROP TABLE SpecimenStorage;
                DROP TABLE DowntimeOutages;
                DROP TABLE DuplicatePatientReviews;
                DROP TABLE MtpRoundPackDefinitions;
                """);

            ReportViewSql.Apply(sql => migrationBuilder.Sql(sql), migrationBuilder.ActiveProvider);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException("This update moves records between tables and cannot be reversed. Restore the backup taken before it.");
        }
    }
}
