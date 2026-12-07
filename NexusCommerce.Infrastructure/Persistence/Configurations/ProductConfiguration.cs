using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexusCommerce.Domain.Entities;

namespace NexusCommerce.Infrastructure.Persistence.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        // ===== TABLE NAME =====
        builder.ToTable("Products");

        // ===== PRIMARY KEY =====
        builder.HasKey(p => p.Id);

        // ===== PROPERTIES =====
        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(p => p.Slug)
            .IsRequired()
            .HasMaxLength(250);

        builder.Property(p => p.Description)
            .HasMaxLength(2000);

        // Tiền bạc PHẢI dùng decimal với độ chính xác cụ thể.
        builder.Property(p => p.Price)
            .HasColumnType("decimal(18,2)");

        // ===== CONCURRENCY TOKEN (PostgreSQL xmin) =====
        builder.Property(p => p.RowVersion)
            .IsRowVersion();

        // ===== GLOBAL QUERY FILTER (Soft-Delete) =====
        builder.HasQueryFilter(p => !p.IsDeleted);

        // ===== INDEXES =====
        builder.HasIndex(p => p.Slug)
            .IsUnique();

        builder.HasIndex(p => new { p.IsActive, p.IsDeleted });

        // ===== RELATIONSHIP: Product - Inventory (1-1) =====
        builder.HasOne(p => p.Inventory)
            .WithOne(i => i.Product)
            .HasForeignKey<Inventory>(i => i.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
