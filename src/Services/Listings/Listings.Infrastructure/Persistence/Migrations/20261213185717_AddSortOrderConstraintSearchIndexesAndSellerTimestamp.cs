using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Listings.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSortOrderConstraintSearchIndexesAndSellerTimestamp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAtUtc",
                table: "seller_replicas",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_cars_active_mileage",
                table: "cars",
                column: "Mileage",
                filter: "\"Status\" = 0");

            migrationBuilder.CreateIndex(
                name: "ix_cars_active_prod_year",
                table: "cars",
                column: "ProdYear",
                filter: "\"Status\" = 0");

            migrationBuilder.Sql("""
                ALTER TABLE car_images
                ADD CONSTRAINT uq_car_images_car_id_sort_order
                UNIQUE ("CarId", "SortOrder")
                DEFERRABLE INITIALLY DEFERRED;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE car_images
                DROP CONSTRAINT IF EXISTS uq_car_images_car_id_sort_order;
                """);

            migrationBuilder.DropIndex(
                name: "ix_cars_active_mileage",
                table: "cars");

            migrationBuilder.DropIndex(
                name: "ix_cars_active_prod_year",
                table: "cars");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                table: "seller_replicas");
        }
    }
}
