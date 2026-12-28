using BloodBankLIS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BloodBankLIS.Infrastructure.Persistence.Migrations
{
    /// <summary>An order cancellation reason may require a comment (end-user testing loop 3 tick 192).</summary>
    [DbContext(typeof(BloodBankDbContext))]
    [Migration("20270224000000_OrderCancellationReasonComment")]
    public class OrderCancellationReasonComment : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(name: "RequiresComment", table: "OrderCancellationReasons", type: "bit", nullable: false, defaultValue: false);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "RequiresComment", table: "OrderCancellationReasons");
        }
    }
}
