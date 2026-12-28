using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BloodBankLIS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class QualityAndReporting : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "HemovigilanceCategoryId",
                table: "ReactionInvestigations",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ImputabilityId",
                table: "ReactionInvestigations",
                type: "bigint",
                nullable: true);

            // Two branches added this column; whichever comes second finds it there.
            migrationBuilder.Sql("IF COL_LENGTH('Deviations', 'DueOn') IS NULL ALTER TABLE [Deviations] ADD [DueOn] date NULL;");

            migrationBuilder.AddColumn<int>(
                name: "Effectiveness",
                table: "Deviations",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "EffectivenessCheckedBy",
                table: "Deviations",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EffectivenessCheckedUtc",
                table: "Deviations",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "EffectivenessDueOn",
                table: "Deviations",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EffectivenessNotes",
                table: "Deviations",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Owner",
                table: "Deviations",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            // Two branches added this column; whichever comes second finds it there.
            migrationBuilder.Sql("IF COL_LENGTH('Deviations', 'RootCause') IS NULL ALTER TABLE [Deviations] ADD [RootCause] nvarchar(4000) NULL;");

            migrationBuilder.CreateTable(
                name: "AuditChainChecks",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CheckedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CheckedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RowsChecked = table.Column<int>(type: "int", nullable: false),
                    Passed = table.Column<bool>(type: "bit", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    TipHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditChainChecks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CompetencyDefinitions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ValidMonths = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetencyDefinitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DeviationTasks",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DeviationId = table.Column<long>(type: "bigint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    AssignedTo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DueOn = table.Column<DateOnly>(type: "date", nullable: false),
                    CompletedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CompletionNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CancelledUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeviationTasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DeviationTasks_Deviations_DeviationId",
                        column: x => x.DeviationId,
                        principalTable: "Deviations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EquipmentItems",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AssetTag = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SerialNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StatusReason = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EquipmentItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "HemovigilanceTerms",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HemovigilanceTerms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "QualityTargets",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Indicator = table.Column<int>(type: "int", nullable: false),
                    Target = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QualityTargets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ReagentLotComparisons",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CurrentLotId = table.Column<long>(type: "bigint", nullable: false),
                    NewLotId = table.Column<long>(type: "bigint", nullable: false),
                    Sample = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CurrentResult = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NewResult = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Acceptable = table.Column<bool>(type: "bit", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TestedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TestedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReagentLotComparisons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReagentLotComparisons_ReagentLots_CurrentLotId",
                        column: x => x.CurrentLotId,
                        principalTable: "ReagentLots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReagentLotComparisons_ReagentLots_NewLotId",
                        column: x => x.NewLotId,
                        principalTable: "ReagentLots",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ReportSchedules",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReportDefinitionId = table.Column<long>(type: "bigint", nullable: false),
                    Format = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Frequency = table.Column<int>(type: "int", nullable: false),
                    Day = table.Column<int>(type: "int", nullable: false),
                    HourUtc = table.Column<int>(type: "int", nullable: false),
                    DaysBack = table.Column<int>(type: "int", nullable: false),
                    KeepCount = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    NextRunUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastRunUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReportSchedules", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StoredReports",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Kind = table.Column<int>(type: "int", nullable: false),
                    ScheduleId = table.Column<long>(type: "bigint", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Content = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    SizeBytes = table.Column<int>(type: "int", nullable: false),
                    RunUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RunBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoredReports", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CompetencyAssignments",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompetencyId = table.Column<long>(type: "bigint", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetencyAssignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompetencyAssignments_CompetencyDefinitions_CompetencyId",
                        column: x => x.CompetencyId,
                        principalTable: "CompetencyDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CompetencyRecords",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompetencyId = table.Column<long>(type: "bigint", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AssessedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    ExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Passed = table.Column<bool>(type: "bit", nullable: false),
                    AssessedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    VoidedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VoidedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    VoidReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompetencyRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompetencyRecords_CompetencyDefinitions_CompetencyId",
                        column: x => x.CompetencyId,
                        principalTable: "CompetencyDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EquipmentTasks",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EquipmentId = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IntervalDays = table.Column<int>(type: "int", nullable: false),
                    NextDueOn = table.Column<DateOnly>(type: "date", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EquipmentTasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EquipmentTasks_EquipmentItems_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "EquipmentItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EquipmentServiceRecords",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EquipmentId = table.Column<long>(type: "bigint", nullable: false),
                    TaskId = table.Column<long>(type: "bigint", nullable: true),
                    Work = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PerformedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    PerformedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Passed = table.Column<bool>(type: "bit", nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RecordedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    RecordedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EquipmentServiceRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EquipmentServiceRecords_EquipmentItems_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "EquipmentItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EquipmentServiceRecords_EquipmentTasks_TaskId",
                        column: x => x.TaskId,
                        principalTable: "EquipmentTasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReactionInvestigations_HemovigilanceCategoryId",
                table: "ReactionInvestigations",
                column: "HemovigilanceCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_ReactionInvestigations_ImputabilityId",
                table: "ReactionInvestigations",
                column: "ImputabilityId");

            migrationBuilder.CreateIndex(
                name: "IX_CompetencyAssignments_CompetencyId_UserName",
                table: "CompetencyAssignments",
                columns: new[] { "CompetencyId", "UserName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompetencyDefinitions_Name",
                table: "CompetencyDefinitions",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompetencyRecords_CompetencyId",
                table: "CompetencyRecords",
                column: "CompetencyId");

            migrationBuilder.CreateIndex(
                name: "IX_CompetencyRecords_UserName_CompetencyId",
                table: "CompetencyRecords",
                columns: new[] { "UserName", "CompetencyId" });

            migrationBuilder.CreateIndex(
                name: "IX_DeviationTasks_DeviationId",
                table: "DeviationTasks",
                column: "DeviationId");

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentItems_AssetTag",
                table: "EquipmentItems",
                column: "AssetTag",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentServiceRecords_EquipmentId",
                table: "EquipmentServiceRecords",
                column: "EquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentServiceRecords_TaskId",
                table: "EquipmentServiceRecords",
                column: "TaskId");

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentTasks_EquipmentId",
                table: "EquipmentTasks",
                column: "EquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_HemovigilanceTerms_Kind_Code",
                table: "HemovigilanceTerms",
                columns: new[] { "Kind", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QualityTargets_Indicator",
                table: "QualityTargets",
                column: "Indicator",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReagentLotComparisons_CurrentLotId",
                table: "ReagentLotComparisons",
                column: "CurrentLotId");

            migrationBuilder.CreateIndex(
                name: "IX_ReagentLotComparisons_NewLotId",
                table: "ReagentLotComparisons",
                column: "NewLotId");

            migrationBuilder.CreateIndex(
                name: "IX_ReportSchedules_IsActive_NextRunUtc",
                table: "ReportSchedules",
                columns: new[] { "IsActive", "NextRunUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StoredReports_Kind_ScheduleId_RunUtc",
                table: "StoredReports",
                columns: new[] { "Kind", "ScheduleId", "RunUtc" });

            migrationBuilder.AddForeignKey(
                name: "FK_ReactionInvestigations_HemovigilanceTerms_HemovigilanceCategoryId",
                table: "ReactionInvestigations",
                column: "HemovigilanceCategoryId",
                principalTable: "HemovigilanceTerms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ReactionInvestigations_HemovigilanceTerms_ImputabilityId",
                table: "ReactionInvestigations",
                column: "ImputabilityId",
                principalTable: "HemovigilanceTerms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ReactionInvestigations_HemovigilanceTerms_HemovigilanceCategoryId",
                table: "ReactionInvestigations");

            migrationBuilder.DropForeignKey(
                name: "FK_ReactionInvestigations_HemovigilanceTerms_ImputabilityId",
                table: "ReactionInvestigations");

            migrationBuilder.DropTable(
                name: "AuditChainChecks");

            migrationBuilder.DropTable(
                name: "CompetencyAssignments");

            migrationBuilder.DropTable(
                name: "CompetencyRecords");

            migrationBuilder.DropTable(
                name: "DeviationTasks");

            migrationBuilder.DropTable(
                name: "EquipmentServiceRecords");

            migrationBuilder.DropTable(
                name: "HemovigilanceTerms");

            migrationBuilder.DropTable(
                name: "QualityTargets");

            migrationBuilder.DropTable(
                name: "ReagentLotComparisons");

            migrationBuilder.DropTable(
                name: "ReportSchedules");

            migrationBuilder.DropTable(
                name: "StoredReports");

            migrationBuilder.DropTable(
                name: "CompetencyDefinitions");

            migrationBuilder.DropTable(
                name: "EquipmentTasks");

            migrationBuilder.DropTable(
                name: "EquipmentItems");

            migrationBuilder.DropIndex(
                name: "IX_ReactionInvestigations_HemovigilanceCategoryId",
                table: "ReactionInvestigations");

            migrationBuilder.DropIndex(
                name: "IX_ReactionInvestigations_ImputabilityId",
                table: "ReactionInvestigations");

            migrationBuilder.DropColumn(
                name: "HemovigilanceCategoryId",
                table: "ReactionInvestigations");

            migrationBuilder.DropColumn(
                name: "ImputabilityId",
                table: "ReactionInvestigations");

            migrationBuilder.Sql("IF COL_LENGTH('Deviations', 'DueOn') IS NOT NULL ALTER TABLE [Deviations] DROP COLUMN [DueOn];");

            migrationBuilder.DropColumn(
                name: "Effectiveness",
                table: "Deviations");

            migrationBuilder.DropColumn(
                name: "EffectivenessCheckedBy",
                table: "Deviations");

            migrationBuilder.DropColumn(
                name: "EffectivenessCheckedUtc",
                table: "Deviations");

            migrationBuilder.DropColumn(
                name: "EffectivenessDueOn",
                table: "Deviations");

            migrationBuilder.DropColumn(
                name: "EffectivenessNotes",
                table: "Deviations");

            migrationBuilder.DropColumn(
                name: "Owner",
                table: "Deviations");

            migrationBuilder.Sql("IF COL_LENGTH('Deviations', 'RootCause') IS NOT NULL ALTER TABLE [Deviations] DROP COLUMN [RootCause];");
        }
    }
}
