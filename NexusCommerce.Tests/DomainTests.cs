using NexusCommerce.Domain.Entities;
using NexusCommerce.Domain.Enums;
using NexusCommerce.Domain.Exceptions;
using Xunit;

namespace NexusCommerce.Tests;

public class DomainTests
{
    [Fact]
    public void OrderStatus_DefaultIsPending_AndShippedIsTwo()
    {
        OrderStatus defaultStatus = default;

        Assert.Equal(OrderStatus.Pending, defaultStatus);
        Assert.Equal(0, (int)OrderStatus.Pending);
        Assert.Equal(2, (int)OrderStatus.Shipped);
    }

    [Fact]
    public void Order_AddItem_MergesDuplicateProductId_AndRecalculatesTotals()
    {
        var order = new Order("Nguyen Van A", "123 Le Loi");
        var productId = Guid.NewGuid();

        order.AddItem(productId, "Ao Thun", 100_000m, 2);
        order.AddItem(productId, "Ao Thun", 100_000m, 3);

        Assert.Single(order.Items);
        var item = order.Items.Single();
        Assert.Equal(5, item.Quantity);
        Assert.Equal(500_000m, item.LineTotal);
        Assert.Equal(500_000m, order.Subtotal);
        Assert.Equal(500_000m, order.TotalAmount);
    }

    [Fact]
    public void Order_AddItem_ApplyDiscount_SetShippingFee_ThrowWhenNotPending()
    {
        var order = new Order("Nguyen Van A", "123 Le Loi");
        var productId = Guid.NewGuid();
        order.AddItem(productId, "Ao Thun", 100_000m, 1);
        order.MarkAsPaid();

        Assert.Throws<DomainException>(() => order.AddItem(Guid.NewGuid(), "Quan", 50_000m, 1));
        Assert.Throws<DomainException>(() => order.ApplyDiscount(10_000m));
        Assert.Throws<DomainException>(() => order.SetShippingFee(20_000m));

        order.Ship();
        Assert.Throws<DomainException>(() => order.AddItem(Guid.NewGuid(), "Giay", 200_000m, 1));

        order.Deliver();
        Assert.Throws<DomainException>(() => order.AddItem(Guid.NewGuid(), "Mu", 50_000m, 1));

        var canceledOrder = new Order("Tran Van B", "456 Hai Ba Trung");
        canceledOrder.Cancel();
        Assert.Throws<DomainException>(() => canceledOrder.AddItem(productId, "Ao Thun", 100_000m, 1));
    }

    [Fact]
    public void Order_Cancel_ThrowsWhenAlreadyCanceled_OrShipped_OrDelivered()
    {
        var canceledOrder = new Order("Nguyen Van A", "123 Le Loi");
        canceledOrder.Cancel();
        Assert.Throws<DomainException>(() => canceledOrder.Cancel());

        var shippedOrder = new Order("Nguyen Van B", "456 Le Loi");
        shippedOrder.MarkAsPaid();
        shippedOrder.Ship();
        Assert.Throws<DomainException>(() => shippedOrder.Cancel());

        shippedOrder.Deliver();
        Assert.Throws<DomainException>(() => shippedOrder.Cancel());
    }

    [Fact]
    public void Product_Activate_ThrowsWhenSoftDeleted()
    {
        var product = new Product("Ao Thun", "Mo ta", 100_000m);
        product.SoftDelete();

        Assert.True(product.IsDeleted);
        Assert.False(product.IsActive);
        Assert.Throws<DomainException>(() => product.Activate());
    }

    [Fact]
    public void Product_GenerateSlug_NormalizesVietnameseDiacriticsAndPunctuation()
    {
        var product = new Product("  Áo   Thun   Đẹp -- (Sale 50%!)  ", "Mo ta", 100_000m);

        Assert.Equal("ao-thun-dep-sale-50", product.Slug);
    }

    [Fact]
    public void Product_DecreaseStock_ValidatesDeletedActiveInventoryAndQuantity()
    {
        var noInventory = new Product("San pham A", "Mo ta", 10_000m);
        Assert.Throws<DomainException>(() => noInventory.DecreaseStock(1));

        var inactive = new Product("San pham B", "Mo ta", 10_000m);
        inactive.Deactivate();
        Assert.Throws<DomainException>(() => inactive.DecreaseStock(1));

        var deleted = new Product("San pham C", "Mo ta", 10_000m);
        deleted.SoftDelete();
        Assert.Throws<DomainException>(() => deleted.DecreaseStock(1));

        var inventory = new Inventory(noInventory.Id, 2);
        Assert.Throws<DomainException>(() => inventory.DecreaseStock(3));
        inventory.DecreaseStock(2);
        Assert.Equal(0, inventory.StockQuantity);
    }
}
