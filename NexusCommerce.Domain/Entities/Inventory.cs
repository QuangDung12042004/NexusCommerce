using NexusCommerce.Domain.Exceptions;

namespace NexusCommerce.Domain.Entities;

public class Inventory
{
    public Guid Id { get; private set; }
    public Guid ProductId { get; private set; }
    public int StockQuantity { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public uint RowVersion { get; private set; }
    public Product Product { get; private set; } = null!;

    private Inventory() { }

    public Inventory(Guid productId, int initialStock)
    {
        if (productId == Guid.Empty)
        {
            throw new DomainException("ProductId không được để trống.");
        }
        if (initialStock < 0)
        {
            throw new DomainException("Số lượng tồn kho không được âm.");
        }
        Id = Guid.NewGuid();
        ProductId = productId;
        StockQuantity = initialStock;
        UpdatedAt = DateTime.UtcNow;
    }

    public void IncreaseStock(int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainException("Số lượng nhập kho phải lớn hơn 0.");
        }
        StockQuantity += quantity;
        UpdatedAt = DateTime.UtcNow;
    }

    public void DecreaseStock(int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainException("Số lượng xuất kho phải lớn hơn 0.");
        }
        if (quantity > StockQuantity)
        {
            throw new DomainException("Số lượng xuất kho không được vượt quá số lượng tồn kho.");
        }
        StockQuantity -= quantity;
        UpdatedAt = DateTime.UtcNow;
    }
}
