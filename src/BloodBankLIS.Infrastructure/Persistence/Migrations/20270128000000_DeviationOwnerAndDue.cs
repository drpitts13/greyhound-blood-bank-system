using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BloodBankLIS.Infrastructure.Persistence.Migrations
{
    /// <summary>End-user testing pass 98: who a deviation is assigned to and when it is due.</summary>
    [DbContext(typeof(BloodBankDbContext))]
    [Migration("20270128000000_DeviationOwnerAndDue")]
    public class DeviationOwnerAndDue : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(name: "AssignedTo", table: "Deviations", type: "nvarchar(100)", maxLength: 100, nullable: true);
            // Two branches added this column; whichever comes second finds it there.
            migrationBuilder.Sql("IF COL_LENGTH('Deviations', 'DueOn') IS NULL ALTER TABLE [Deviations] ADD [DueOn] date NULL;");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "AssignedTo", table: "Deviations");
            migrationBuilder.Sql("IF COL_LENGTH('Deviations', 'DueOn') IS NOT NULL ALTER TABLE [Deviations] DROP COLUMN [DueOn];");
        }
    }
}
