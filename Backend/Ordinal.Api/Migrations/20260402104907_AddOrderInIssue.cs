using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ordinal.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderInIssue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "Order",
                table: "Issues",
                type: "double precision",
                nullable: false,
                defaultValue: 0.0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Order",
                table: "Issues");
        }
    }
}
