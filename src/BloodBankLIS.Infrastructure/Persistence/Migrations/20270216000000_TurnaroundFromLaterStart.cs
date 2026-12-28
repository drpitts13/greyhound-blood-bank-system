using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BloodBankLIS.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// End-user testing pass 278: reinstalls the report views so <c>rpt_test_turnaround</c> measures from receipt, or from
    /// the order when the tube was received before it was ordered. Development SQLite installs the views from the seeder.
    /// </summary>
    [DbContext(typeof(BloodBankDbContext))]
    [Migration("20270216000000_TurnaroundFromLaterStart")]
    public class TurnaroundFromLaterStart : Migration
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
