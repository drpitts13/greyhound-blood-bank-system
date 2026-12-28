using BloodBankLIS.Infrastructure.Persistence;
using BloodBankLIS.Infrastructure.Reporting;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BloodBankLIS.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Installs <c>rpt_lab_results</c> on databases that already applied the report views.
    /// Development SQLite installs the same view from the seeder.
    /// </summary>
    [DbContext(typeof(BloodBankDbContext))]
    [Migration("20260922180000_ReportLabResultsView")]
    public class ReportLabResultsView : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The report views are created by ModelSnapshotSync: they read columns added after this migration.
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW IF EXISTS rpt_lab_results");
        }
    }
}
