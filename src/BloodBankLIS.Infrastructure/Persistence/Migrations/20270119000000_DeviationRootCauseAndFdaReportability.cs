using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BloodBankLIS.Infrastructure.Persistence.Migrations
{
    /// <summary>A deviation records its root cause and the FDA reportability determination (end-user testing pass 73).</summary>
    [DbContext(typeof(BloodBankDbContext))]
    [Migration("20270119000000_DeviationRootCauseAndFdaReportability")]
    public class DeviationRootCauseAndFdaReportability : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Two branches added this column; whichever comes second finds it there.
            migrationBuilder.Sql("IF COL_LENGTH('Deviations', 'RootCause') IS NULL ALTER TABLE [Deviations] ADD [RootCause] nvarchar(4000) NULL;");
            migrationBuilder.AddColumn<int>(name: "FdaReportability", table: "Deviations", type: "int", nullable: false, defaultValue: 0);
            migrationBuilder.AddColumn<DateOnly>(name: "FdaReportedOn", table: "Deviations", type: "date", nullable: true);
            migrationBuilder.AddColumn<string>(name: "FdaReportNumber", table: "Deviations", type: "nvarchar(100)", maxLength: 100, nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF COL_LENGTH('Deviations', 'RootCause') IS NOT NULL ALTER TABLE [Deviations] DROP COLUMN [RootCause];");
            migrationBuilder.DropColumn(name: "FdaReportability", table: "Deviations");
            migrationBuilder.DropColumn(name: "FdaReportedOn", table: "Deviations");
            migrationBuilder.DropColumn(name: "FdaReportNumber", table: "Deviations");
        }
    }
}
