using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BloodBankLIS.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// End-user testing pass 279: reinstalls the report views so <c>rpt_blood_order_turnaround</c> reads a needed-by time
    /// passed with no unit ready as missed. Development SQLite installs the views from the seeder.
    /// </summary>
    [DbContext(typeof(BloodBankDbContext))]
    [Migration("20270217000000_ReadyByNeededByMissed")]
    public class ReadyByNeededByMissed : Migration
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
