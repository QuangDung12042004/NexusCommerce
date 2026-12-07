using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexusCommerce.Domain.Entities;

namespace NexusCommerce.Infrastructure.Persistence.Configurations;

public class InventoryConfiguration : IEntityTypeConfiguration<Inventory>
{
    public void Configure(EntityTypeBuilder<Inventory> builder)
    {
        builder.ToTable("Inventories");

        builder.HasKey(i => i.Id);

        // ===== CONCURRENCY TOKEN (PostgreSQL xmin) =====
        builder.Property(i => i.RowVersion)
            .IsRowVersion();

        // ===== GLOBAL QUERY FILTER (khớp soft-delete của Product) =====
        builder.HasQueryFilter(i => !i.Product.IsDeleted);

        // ===== INDEX =====
        builder.HasIndex(i => i.ProductId)
            .IsUnique();
    }
}
