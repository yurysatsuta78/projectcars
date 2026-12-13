using Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Catalog.Infrastructure.Persistence.Configurations;

public sealed class BrandConfiguration : IEntityTypeConfiguration<Brand>
{
    public void Configure(EntityTypeBuilder<Brand> builder)
    {
        builder.ToTable("brands");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).ValueGeneratedNever();
        builder.Property(b => b.Name).IsRequired().HasMaxLength(100);
        builder.HasIndex(b => b.Name).IsUnique();
        builder.Property(b => b.ImageUrl).HasMaxLength(500);
        builder.HasMany(b => b.Models).WithOne(m => m.Brand).HasForeignKey(m => m.BrandId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(b => b.Models).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(b => b.DomainEvents);
    }
}

public sealed class ModelConfiguration : IEntityTypeConfiguration<Model>
{
    public void Configure(EntityTypeBuilder<Model> builder)
    {
        builder.ToTable("models");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Name).IsRequired().HasMaxLength(100);
        builder.HasIndex(m => new { m.BrandId, m.Name }).IsUnique();
        builder.HasMany(m => m.Generations).WithOne(g => g.Model).HasForeignKey(g => g.ModelId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(m => m.Generations).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(m => m.DomainEvents);
    }
}

public sealed class GenerationConfiguration : IEntityTypeConfiguration<Generation>
{
    public void Configure(EntityTypeBuilder<Generation> builder)
    {
        builder.ToTable("generations");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).ValueGeneratedNever();
        builder.Property(g => g.Name).IsRequired().HasMaxLength(50);
        builder.Property(g => g.Restyling).IsRequired();
        builder.Property(g => g.StartYear).IsRequired();
        builder.Property(g => g.EndYear).IsRequired();
        builder.Property(g => g.ImageUrl).HasMaxLength(500);
        builder.HasIndex(g => new { g.ModelId, g.Name }).IsUnique();
        builder.Ignore(g => g.DomainEvents);
    }
}

public sealed class RegionConfiguration : IEntityTypeConfiguration<Region>
{
    public void Configure(EntityTypeBuilder<Region> builder)
    {
        builder.ToTable("regions");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.Name).IsRequired().HasMaxLength(80);
        builder.HasIndex(r => r.Name).IsUnique();
        builder.HasMany(r => r.Cities).WithOne(c => c.Region).HasForeignKey(c => c.RegionId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(r => r.Cities).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(r => r.DomainEvents);
    }
}

public sealed class CityConfiguration : IEntityTypeConfiguration<City>
{
    public void Configure(EntityTypeBuilder<City> builder)
    {
        builder.ToTable("cities");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Name).IsRequired().HasMaxLength(80);
        builder.HasIndex(c => new { c.RegionId, c.Name }).IsUnique();
        builder.Ignore(c => c.DomainEvents);
    }
}
