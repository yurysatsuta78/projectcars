using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Listings.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "city_replicas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RegionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CityName = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    RegionName = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_city_replicas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "generation_replicas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ModelId = table.Column<Guid>(type: "uuid", nullable: false),
                    BrandId = table.Column<Guid>(type: "uuid", nullable: false),
                    GenerationName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ModelName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    BrandName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    StartYear = table.Column<int>(type: "integer", nullable: false),
                    EndYear = table.Column<int>(type: "integer", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_generation_replicas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "seller_replicas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Surname = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    PhoneNumber = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_seller_replicas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "cars",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Price = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    EngineVolume = table.Column<double>(type: "double precision", nullable: false),
                    TransmissionType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    BodyType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    EngineType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DriveTrain = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    EnginePower = table.Column<int>(type: "integer", nullable: false),
                    Mileage = table.Column<int>(type: "integer", nullable: false),
                    ProdYear = table.Column<int>(type: "integer", nullable: false),
                    Color = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    InteriorColor = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    InteriorMaterial = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    CarState = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RegistrationCountry = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    tow_bar = table.Column<bool>(type: "boolean", nullable: false),
                    roof_rails = table.Column<bool>(type: "boolean", nullable: false),
                    sun_roof = table.Column<bool>(type: "boolean", nullable: false),
                    panoramic_roof = table.Column<bool>(type: "boolean", nullable: false),
                    rain_sensor = table.Column<bool>(type: "boolean", nullable: false),
                    rear_view_camera = table.Column<bool>(type: "boolean", nullable: false),
                    parking_sensors = table.Column<bool>(type: "boolean", nullable: false),
                    blind_spot_sensor = table.Column<bool>(type: "boolean", nullable: false),
                    heated_seats = table.Column<bool>(type: "boolean", nullable: false),
                    heated_windshield = table.Column<bool>(type: "boolean", nullable: false),
                    heated_mirrors = table.Column<bool>(type: "boolean", nullable: false),
                    heated_steering_wheel = table.Column<bool>(type: "boolean", nullable: false),
                    autonomous_heater = table.Column<bool>(type: "boolean", nullable: false),
                    climate_control = table.Column<bool>(type: "boolean", nullable: false),
                    air_conditioner = table.Column<bool>(type: "boolean", nullable: false),
                    cruise_control = table.Column<bool>(type: "boolean", nullable: false),
                    steering_wheel_multimedia = table.Column<bool>(type: "boolean", nullable: false),
                    electric_seats = table.Column<bool>(type: "boolean", nullable: false),
                    front_electro_windows = table.Column<bool>(type: "boolean", nullable: false),
                    rear_electro_windows = table.Column<bool>(type: "boolean", nullable: false),
                    air_bags = table.Column<bool>(type: "boolean", nullable: false),
                    is_tradable = table.Column<bool>(type: "boolean", nullable: false),
                    is_registered = table.Column<bool>(type: "boolean", nullable: false),
                    abs = table.Column<bool>(type: "boolean", nullable: false),
                    esp = table.Column<bool>(type: "boolean", nullable: false),
                    asr = table.Column<bool>(type: "boolean", nullable: false),
                    immobilizer = table.Column<bool>(type: "boolean", nullable: false),
                    signaling = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ViewsCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    GenerationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CityId = table.Column<Guid>(type: "uuid", nullable: false),
                    SellerId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cars", x => x.Id);
                    table.ForeignKey(
                        name: "FK_cars_city_replicas_CityId",
                        column: x => x.CityId,
                        principalTable: "city_replicas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cars_generation_replicas_GenerationId",
                        column: x => x.GenerationId,
                        principalTable: "generation_replicas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cars_seller_replicas_SellerId",
                        column: x => x.SellerId,
                        principalTable: "seller_replicas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "car_images",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CarId = table.Column<Guid>(type: "uuid", nullable: false),
                    ImageUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsMain = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_car_images", x => x.Id);
                    table.ForeignKey(
                        name: "FK_car_images_cars_CarId",
                        column: x => x.CarId,
                        principalTable: "cars",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_favourite_cars",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CarId = table.Column<Guid>(type: "uuid", nullable: false),
                    AddedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_favourite_cars", x => new { x.UserId, x.CarId });
                    table.ForeignKey(
                        name: "FK_user_favourite_cars_cars_CarId",
                        column: x => x.CarId,
                        principalTable: "cars",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_car_images_CarId",
                table: "car_images",
                column: "CarId");

            migrationBuilder.CreateIndex(
                name: "IX_cars_CityId",
                table: "cars",
                column: "CityId");

            migrationBuilder.CreateIndex(
                name: "IX_cars_CreatedAtUtc",
                table: "cars",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_cars_GenerationId",
                table: "cars",
                column: "GenerationId");

            migrationBuilder.CreateIndex(
                name: "IX_cars_Price",
                table: "cars",
                column: "Price");

            migrationBuilder.CreateIndex(
                name: "IX_cars_SellerId",
                table: "cars",
                column: "SellerId");

            migrationBuilder.CreateIndex(
                name: "IX_cars_Status",
                table: "cars",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_city_replicas_RegionId",
                table: "city_replicas",
                column: "RegionId");

            migrationBuilder.CreateIndex(
                name: "IX_generation_replicas_BrandId",
                table: "generation_replicas",
                column: "BrandId");

            migrationBuilder.CreateIndex(
                name: "IX_generation_replicas_ModelId",
                table: "generation_replicas",
                column: "ModelId");

            migrationBuilder.CreateIndex(
                name: "IX_user_favourite_cars_CarId",
                table: "user_favourite_cars",
                column: "CarId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "car_images");

            migrationBuilder.DropTable(
                name: "user_favourite_cars");

            migrationBuilder.DropTable(
                name: "cars");

            migrationBuilder.DropTable(
                name: "city_replicas");

            migrationBuilder.DropTable(
                name: "generation_replicas");

            migrationBuilder.DropTable(
                name: "seller_replicas");
        }
    }
}
