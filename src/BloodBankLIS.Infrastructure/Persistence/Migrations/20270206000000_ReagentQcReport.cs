using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BloodBankLIS.Infrastructure.Persistence.Migrations
{
    /// <summary>End-user testing pass 139: installs <c>rpt_reagent_qc</c>. Development SQLite installs the view from the seeder.</summary>
    [DbContext(typeof(BloodBankDbContext))]
    [Migration("20270206000000_ReagentQcReport")]
    public class ReagentQcReport : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The views read columns of later migrations, so the last migration and every start build them.
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW IF EXISTS rpt_reagent_qc");
        }
    }
}
