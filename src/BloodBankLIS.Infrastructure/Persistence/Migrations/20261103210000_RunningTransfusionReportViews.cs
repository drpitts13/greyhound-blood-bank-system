using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BloodBankLIS.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Re-installs the report views so a transfusion started and not yet completed reports InProgress instead of
    /// its default disposition. No column changes.
    /// </summary>
    [DbContext(typeof(BloodBankDbContext))]
    [Migration("20261103210000_RunningTransfusionReportViews")]
    public class RunningTransfusionReportViews : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The views read columns of later migrations, so the last migration and every start build them.
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The views read columns of later migrations, so the last migration and every start build them.
        }
    }
}
