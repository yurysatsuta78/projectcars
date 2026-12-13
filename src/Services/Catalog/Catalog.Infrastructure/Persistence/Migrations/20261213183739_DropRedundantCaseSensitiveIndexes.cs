using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Catalog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DropRedundantCaseSensitiveIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_regions_Name",
                table: "regions");

            migrationBuilder.DropIndex(
                name: "IX_models_BrandId_Name",
                table: "models");

            migrationBuilder.DropIndex(
                name: "IX_generations_ModelId_Name",
                table: "generations");

            migrationBuilder.DropIndex(
                name: "IX_cities_RegionId_Name",
                table: "cities");

            migrationBuilder.DropIndex(
                name: "IX_brands_Name",
                table: "brands");

            migrationBuilder.CreateIndex(
                name: "IX_models_BrandId",
                table: "models",
                column: "BrandId");

            migrationBuilder.CreateIndex(
                name: "IX_generations_ModelId",
                table: "generations",
                column: "ModelId");

            migrationBuilder.CreateIndex(
                name: "IX_cities_RegionId",
                table: "cities",
                column: "RegionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_models_BrandId",
                table: "models");

            migrationBuilder.DropIndex(
                name: "IX_generations_ModelId",
                table: "generations");

            migrationBuilder.DropIndex(
                name: "IX_cities_RegionId",
                table: "cities");

            migrationBuilder.CreateIndex(
                name: "IX_regions_Name",
                table: "regions",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_models_BrandId_Name",
                table: "models",
                columns: new[] { "BrandId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_generations_ModelId_Name",
                table: "generations",
                columns: new[] { "ModelId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cities_RegionId_Name",
                table: "cities",
                columns: new[] { "RegionId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_brands_Name",
                table: "brands",
                column: "Name",
                unique: true);
        }
    }
}
