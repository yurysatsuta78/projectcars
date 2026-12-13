using Listings.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Listings.Infrastructure.Persistence.Configurations;

public sealed class CarConfiguration : IEntityTypeConfiguration<Car>
{
    public void Configure(EntityTypeBuilder<Car> builder)
    {
        builder.ToTable("cars");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.Price).HasPrecision(18, 2).IsRequired();
        builder.Property(c => c.EngineVolume).IsRequired();
        builder.Property(c => c.TransmissionType).IsRequired().HasMaxLength(50);
        builder.Property(c => c.BodyType).IsRequired().HasMaxLength(50);
        builder.Property(c => c.EngineType).IsRequired().HasMaxLength(50);
        builder.Property(c => c.DriveTrain).IsRequired().HasMaxLength(50);
        builder.Property(c => c.Color).IsRequired().HasMaxLength(30);
        builder.Property(c => c.InteriorColor).IsRequired().HasMaxLength(30);
        builder.Property(c => c.InteriorMaterial).IsRequired().HasMaxLength(30);
        builder.Property(c => c.Description).IsRequired().HasMaxLength(2000);
        builder.Property(c => c.CarState).IsRequired().HasMaxLength(30);
        builder.Property(c => c.RegistrationCountry).IsRequired().HasMaxLength(50);
        builder.Property(c => c.Status).IsRequired();
        builder.Property(c => c.CreatedAtUtc).IsRequired();

        builder.OwnsOne(c => c.Options, o =>
        {
            o.Property(p => p.TowBar).HasColumnName("tow_bar");
            o.Property(p => p.RoofRails).HasColumnName("roof_rails");
            o.Property(p => p.SunRoof).HasColumnName("sun_roof");
            o.Property(p => p.PanoramicRoof).HasColumnName("panoramic_roof");
            o.Property(p => p.RainSensor).HasColumnName("rain_sensor");
            o.Property(p => p.RearViewCamera).HasColumnName("rear_view_camera");
            o.Property(p => p.ParkingSensors).HasColumnName("parking_sensors");
            o.Property(p => p.BlindSpotSensor).HasColumnName("blind_spot_sensor");
            o.Property(p => p.HeatedSeats).HasColumnName("heated_seats");
            o.Property(p => p.HeatedWindshield).HasColumnName("heated_windshield");
            o.Property(p => p.HeatedMirrors).HasColumnName("heated_mirrors");
            o.Property(p => p.HeatedSteeringWheel).HasColumnName("heated_steering_wheel");
            o.Property(p => p.AutonomousHeater).HasColumnName("autonomous_heater");
            o.Property(p => p.ClimateControl).HasColumnName("climate_control");
            o.Property(p => p.AirConditioner).HasColumnName("air_conditioner");
            o.Property(p => p.CruiseControl).HasColumnName("cruise_control");
            o.Property(p => p.SteeringWheelMultimedia).HasColumnName("steering_wheel_multimedia");
            o.Property(p => p.ElectricSeats).HasColumnName("electric_seats");
            o.Property(p => p.FrontElectroWindows).HasColumnName("front_electro_windows");
            o.Property(p => p.RearElectroWindows).HasColumnName("rear_electro_windows");
            o.Property(p => p.AirBags).HasColumnName("air_bags");
            o.Property(p => p.IsTradable).HasColumnName("is_tradable");
            o.Property(p => p.IsRegistered).HasColumnName("is_registered");
            o.Property(p => p.Abs).HasColumnName("abs");
            o.Property(p => p.Esp).HasColumnName("esp");
            o.Property(p => p.Asr).HasColumnName("asr");
            o.Property(p => p.Immobilizer).HasColumnName("immobilizer");
            o.Property(p => p.Signaling).HasColumnName("signaling");
        });

        builder.HasMany(c => c.Images)
            .WithOne()
            .HasForeignKey(i => i.CarId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(c => c.Images).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasOne(c => c.Generation)
            .WithMany()
            .HasForeignKey(c => c.GenerationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.City)
            .WithMany()
            .HasForeignKey(c => c.CityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Seller)
            .WithMany()
            .HasForeignKey(c => c.SellerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.Status);
        builder.HasIndex(c => c.CreatedAtUtc)
            .HasFilter("\"Status\" = 0")
            .HasDatabaseName("ix_cars_active_created_at");
        builder.HasIndex(c => c.Price)
            .HasFilter("\"Status\" = 0")
            .HasDatabaseName("ix_cars_active_price");
        builder.HasIndex(c => c.ProdYear)
            .HasFilter("\"Status\" = 0")
            .HasDatabaseName("ix_cars_active_prod_year");
        builder.HasIndex(c => c.Mileage)
            .HasFilter("\"Status\" = 0")
            .HasDatabaseName("ix_cars_active_mileage");
        builder.Ignore(c => c.DomainEvents);
    }
}

public sealed class CarImageConfiguration : IEntityTypeConfiguration<CarImage>
{
    public void Configure(EntityTypeBuilder<CarImage> builder)
    {
        builder.ToTable("car_images");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();
        builder.Property(i => i.ImageUrl).IsRequired().HasMaxLength(500);
        builder.Ignore(i => i.DomainEvents);
    }
}

public sealed class UserFavouriteCarConfiguration : IEntityTypeConfiguration<UserFavouriteCar>
{
    public void Configure(EntityTypeBuilder<UserFavouriteCar> builder)
    {
        builder.ToTable("user_favourite_cars");
        builder.HasKey(f => new { f.UserId, f.CarId });
        builder.HasOne(f => f.Car)
            .WithMany()
            .HasForeignKey(f => f.CarId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ReferenceReplicaConfigurations :
    IEntityTypeConfiguration<GenerationReplica>,
    IEntityTypeConfiguration<CityReplica>,
    IEntityTypeConfiguration<SellerReplica>
{
    public void Configure(EntityTypeBuilder<GenerationReplica> builder)
    {
        builder.ToTable("generation_replicas");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).ValueGeneratedNever();
        builder.Property(g => g.GenerationName).IsRequired().HasMaxLength(50);
        builder.Property(g => g.ModelName).IsRequired().HasMaxLength(100);
        builder.Property(g => g.BrandName).IsRequired().HasMaxLength(100);
        builder.HasIndex(g => g.BrandId);
        builder.HasIndex(g => g.ModelId);
    }

    public void Configure(EntityTypeBuilder<CityReplica> builder)
    {
        builder.ToTable("city_replicas");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.CityName).IsRequired().HasMaxLength(80);
        builder.Property(c => c.RegionName).IsRequired().HasMaxLength(80);
        builder.HasIndex(c => c.RegionId);
    }

    public void Configure(EntityTypeBuilder<SellerReplica> builder)
    {
        builder.ToTable("seller_replicas");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.Name).IsRequired().HasMaxLength(50);
        builder.Property(s => s.Surname).IsRequired().HasMaxLength(50);
        builder.Property(s => s.PhoneNumber).IsRequired().HasMaxLength(20);
    }
}
