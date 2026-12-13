using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Catalog.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CaseInsensitiveUniqueIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE UNIQUE INDEX IF NOT EXISTS ix_brands_name_lower ON brands (LOWER("Name"));
                CREATE UNIQUE INDEX IF NOT EXISTS ix_models_brandid_name_lower ON models ("BrandId", LOWER("Name"));
                CREATE UNIQUE INDEX IF NOT EXISTS ix_generations_modelid_name_lower ON generations ("ModelId", LOWER("Name"));
                CREATE UNIQUE INDEX IF NOT EXISTS ix_regions_name_lower ON regions (LOWER("Name"));
                CREATE UNIQUE INDEX IF NOT EXISTS ix_cities_regionid_name_lower ON cities ("RegionId", LOWER("Name"));
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP INDEX IF EXISTS ix_cities_regionid_name_lower;
                DROP INDEX IF EXISTS ix_regions_name_lower;
                DROP INDEX IF EXISTS ix_generations_modelid_name_lower;
                DROP INDEX IF EXISTS ix_models_brandid_name_lower;
                DROP INDEX IF EXISTS ix_brands_name_lower;
                """);
        }
    }
}
