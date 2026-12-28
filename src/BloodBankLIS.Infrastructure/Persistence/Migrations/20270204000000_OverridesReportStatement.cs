using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BloodBankLIS.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// End-user testing pass 120: reinstalls the report views so <c>rpt_overrides</c> carries the physician statement.
    /// Development SQLite installs the views from the seeder.
    /// </summary>
    [DbContext(typeof(BloodBankDbContext))]
    [Migration("20270204000000_OverridesReportStatement")]
    public class OverridesReportStatement : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The views read columns of later migrations, so the last migration and every start build them.
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
