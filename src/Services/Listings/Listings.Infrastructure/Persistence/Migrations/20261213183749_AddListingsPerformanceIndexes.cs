using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Listings.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddListingsPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_cars_CreatedAtUtc",
                table: "cars");

            migrationBuilder.DropIndex(
                name: "IX_cars_Price",
                table: "cars");

            migrationBuilder.CreateIndex(
                name: "ix_cars_active_created_at",
                table: "cars",
                column: "CreatedAtUtc",
                filter: "\"Status\" = 0");

            migrationBuilder.CreateIndex(
                name: "ix_cars_active_price",
                table: "cars",
                column: "Price",
                filter: "\"Status\" = 0");

            migrationBuilder.Sql("""
                CREATE EXTENSION IF NOT EXISTS pg_trgm;
                CREATE INDEX IF NOT EXISTS ix_cars_description_trgm ON cars USING gin ("Description" gin_trgm_ops);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_cars_description_trgm;");

            migrationBuilder.DropIndex(
                name: "ix_cars_active_created_at",
                table: "cars");

            migrationBuilder.DropIndex(
                name: "ix_cars_active_price",
                table: "cars");

            migrationBuilder.CreateIndex(
                name: "IX_cars_CreatedAtUtc",
                table: "cars",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_cars_Price",
                table: "cars",
                column: "Price");
        }
    }
}
