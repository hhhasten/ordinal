using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ordinal.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddIssueVersion : Migration
    {
        // xmin is a PostgreSQL system column that already exists on every table,
        // so the migration only records the concurrency token in the model snapshot.
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
