using Microsoft.EntityFrameworkCore.Infrastructure;
using BloodBankLIS.Infrastructure.Reporting;
using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BloodBankLIS.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Brings a migrated database in line with the model. Earlier hand-written migrations
    /// left these indexes out, and the model snapshot could not be loaded, which also
    /// stopped EF from generating or applying migrations. Creates no tables.
    /// </summary>
    public partial class ModelSnapshotSync : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "WardScanJson",
                table: "Issues",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "TEXT",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ActionBillings_ActionDefinitionId",
                table: "ActionBillings",
                columns: new[] { "ActionDefinitionId" });

            migrationBuilder.CreateIndex(
                name: "IX_AntibodyIdentificationFindings_BloodAttributeDefinitionId",
                table: "AntibodyIdentificationFindings",
                columns: new[] { "BloodAttributeDefinitionId" });

            migrationBuilder.CreateIndex(
                name: "IX_AntibodyIdentificationReactions_CellId",
                table: "AntibodyIdentificationReactions",
                columns: new[] { "CellId" });

            migrationBuilder.CreateIndex(
                name: "IX_AntibodyIdentificationWorkups_PrimaryLotId",
                table: "AntibodyIdentificationWorkups",
                columns: new[] { "PrimaryLotId" });

            migrationBuilder.CreateIndex(
                name: "IX_AntibodyIdentificationWorkups_SpecimenId",
                table: "AntibodyIdentificationWorkups",
                columns: new[] { "SpecimenId" });

            migrationBuilder.CreateIndex(
                name: "IX_AntibodyPanelCellAntigens_BloodAttributeDefinitionId",
                table: "AntibodyPanelCellAntigens",
                columns: new[] { "BloodAttributeDefinitionId" });

            migrationBuilder.CreateIndex(
                name: "IX_AntibodyPanelCells_LotId",
                table: "AntibodyPanelCells",
                columns: new[] { "LotId" });

            migrationBuilder.CreateIndex(
                name: "IX_AutoThawRequests_OrderActionId",
                table: "AutoThawRequests",
                columns: new[] { "OrderActionId" });

            migrationBuilder.CreateIndex(
                name: "IX_InstrumentInterfaceLogs_InterfaceId_OccurredUtc",
                table: "InstrumentInterfaceLogs",
                columns: new[] { "InterfaceId", "OccurredUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_InstrumentInterfaceRules_InterfaceId_SortOrder",
                table: "InstrumentInterfaceRules",
                columns: new[] { "InterfaceId", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_InstrumentMessages_InterfaceId",
                table: "InstrumentMessages",
                columns: new[] { "InterfaceId" });

            migrationBuilder.CreateIndex(
                name: "IX_InstrumentMessages_ReceivedUtc",
                table: "InstrumentMessages",
                columns: new[] { "ReceivedUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_InstrumentMessages_Status",
                table: "InstrumentMessages",
                columns: new[] { "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_InstrumentTestMappings_InterfaceId_Kind_InstrumentCode_ApplicationCode_Direction",
                table: "InstrumentTestMappings",
                columns: new[] { "InterfaceId", "Kind", "InstrumentCode", "ApplicationCode", "Direction" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderActions_ResultBloodUnitId",
                table: "OrderActions",
                columns: new[] { "ResultBloodUnitId" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderActions_SourceBloodUnitId",
                table: "OrderActions",
                columns: new[] { "SourceBloodUnitId" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderActions_UnitModificationId",
                table: "OrderActions",
                columns: new[] { "UnitModificationId" });

            migrationBuilder.CreateIndex(
                name: "IX_PtagIdentifiers_IssueId",
                table: "PtagIdentifiers",
                columns: new[] { "IssueId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReagentDailyQcs_ReagentLotId",
                table: "ReagentDailyQcs",
                columns: new[] { "ReagentLotId" });

            migrationBuilder.CreateIndex(
                name: "IX_ReagentLots_ReagentId",
                table: "ReagentLots",
                columns: new[] { "ReagentId" });

            migrationBuilder.CreateIndex(
                name: "IX_StockParLevels_ProductTypeId",
                table: "StockParLevels",
                columns: new[] { "ProductTypeId" });

            // Created here, after every column they read exists.
            ReportViewSql.Apply(sql => migrationBuilder.Sql(sql), migrationBuilder.ActiveProvider);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(name: "IX_ActionBillings_ActionDefinitionId", table: "ActionBillings");
            migrationBuilder.DropIndex(name: "IX_AntibodyIdentificationFindings_BloodAttributeDefinitionId", table: "AntibodyIdentificationFindings");
            migrationBuilder.DropIndex(name: "IX_AntibodyIdentificationReactions_CellId", table: "AntibodyIdentificationReactions");
            migrationBuilder.DropIndex(name: "IX_AntibodyIdentificationWorkups_PrimaryLotId", table: "AntibodyIdentificationWorkups");
            migrationBuilder.DropIndex(name: "IX_AntibodyIdentificationWorkups_SpecimenId", table: "AntibodyIdentificationWorkups");
            migrationBuilder.DropIndex(name: "IX_AntibodyPanelCellAntigens_BloodAttributeDefinitionId", table: "AntibodyPanelCellAntigens");
            migrationBuilder.DropIndex(name: "IX_AntibodyPanelCells_LotId", table: "AntibodyPanelCells");
            migrationBuilder.DropIndex(name: "IX_AutoThawRequests_OrderActionId", table: "AutoThawRequests");
            migrationBuilder.DropIndex(name: "IX_InstrumentInterfaceLogs_InterfaceId_OccurredUtc", table: "InstrumentInterfaceLogs");
            migrationBuilder.DropIndex(name: "IX_InstrumentInterfaceRules_InterfaceId_SortOrder", table: "InstrumentInterfaceRules");
            migrationBuilder.DropIndex(name: "IX_InstrumentMessages_InterfaceId", table: "InstrumentMessages");
            migrationBuilder.DropIndex(name: "IX_InstrumentMessages_ReceivedUtc", table: "InstrumentMessages");
            migrationBuilder.DropIndex(name: "IX_InstrumentMessages_Status", table: "InstrumentMessages");
            migrationBuilder.DropIndex(name: "IX_InstrumentTestMappings_InterfaceId_Kind_InstrumentCode_ApplicationCode_Direction", table: "InstrumentTestMappings");
            migrationBuilder.DropIndex(name: "IX_OrderActions_ResultBloodUnitId", table: "OrderActions");
            migrationBuilder.DropIndex(name: "IX_OrderActions_SourceBloodUnitId", table: "OrderActions");
            migrationBuilder.DropIndex(name: "IX_OrderActions_UnitModificationId", table: "OrderActions");
            migrationBuilder.DropIndex(name: "IX_PtagIdentifiers_IssueId", table: "PtagIdentifiers");
            migrationBuilder.DropIndex(name: "IX_ReagentDailyQcs_ReagentLotId", table: "ReagentDailyQcs");
            migrationBuilder.DropIndex(name: "IX_ReagentLots_ReagentId", table: "ReagentLots");
            migrationBuilder.DropIndex(name: "IX_StockParLevels_ProductTypeId", table: "StockParLevels");
        }
    }
}
