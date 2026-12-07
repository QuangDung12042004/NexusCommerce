using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using NexusCommerce.Application.Common.Exceptions;
using NexusCommerce.Application.Orders.Commands;
using NexusCommerce.Application.Products.Commands;
using NexusCommerce.Application.Products.Queries;
using NexusCommerce.Domain.Entities;
using NexusCommerce.Domain.Exceptions;
using NexusCommerce.Infrastructure.Persistence;
using Xunit;

namespace NexusCommerce.Tests;

public class ApplicationHandlersTests
{
    private static ApplicationDbContext CreateInMemoryDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task CreateProductCommandHandler_RejectsDuplicateSlug_WithValidationException()
    {
        await using var db = CreateInMemoryDb();
        var handler = new CreateProductCommandHandler(db);

        await handler.Handle(new CreateProductCommand
        {
            Name = "Áo Thun Đẹp",
            Description = "Cotton",
            Price = 150_000m,
            InitialStock = 10
        }, CancellationToken.None);

        var ex = await Assert.ThrowsAsync<ValidationException>(() =>
            handler.Handle(new CreateProductCommand
            {
                Name = "Ao Thun Dep",
                Description = "Khac",
                Price = 200_000m,
                InitialStock = 5
            }, CancellationToken.None));

        Assert.True(ex.Errors.ContainsKey("Name"));
    }

    [Fact]
    public async Task GetProductsQueryHandler_ExcludesSoftDeleted_AndSearchesCaseInsensitively()
    {
        await using var db = CreateInMemoryDb();
        var active = new Product("Áo Khoác Jean", "Denim cao cap", 350_000m);
        var deleted = new Product("Áo Khoác Da", "Da that", 500_000m);
        deleted.SoftDelete();

        db.Products.AddRange(active, deleted);
        await db.SaveChangesAsync();

        var handler = new GetProductsQueryHandler(db);
        var result = await handler.Handle(new GetProductsQuery
        {
            PageIndex = 1,
            PageSize = 10,
            SearchTerm = "KHOÁC"
        }, CancellationToken.None);

        Assert.Equal(1, result.TotalCount);
        Assert.Single(result.Items);
        Assert.Equal(active.Id, result.Items[0].Id);
    }

    [Fact]
    public void GetProductsQueryValidator_RejectsInvalidPagingAndPriceRange()
    {
        var validator = new GetProductsQueryValidator();

        Assert.False(validator.Validate(new GetProductsQuery { PageIndex = 0, PageSize = 10 }).IsValid);
        Assert.False(validator.Validate(new GetProductsQuery { PageIndex = 1, PageSize = 0 }).IsValid);
        Assert.False(validator.Validate(new GetProductsQuery { PageIndex = 1, PageSize = 101 }).IsValid);
        Assert.False(validator.Validate(new GetProductsQuery { MinPrice = 500m, MaxPrice = 100m }).IsValid);
        Assert.True(validator.Validate(new GetProductsQuery { PageIndex = 1, PageSize = 20, MinPrice = 100m, MaxPrice = 500m }).IsValid);
    }

    [Fact]
    public async Task GetProductByIdQueryHandler_ThrowsNotFound_ForSoftDeletedProduct()
    {
        await using var db = CreateInMemoryDb();
        var deleted = new Product("Quan Jean", "Mo ta", 250_000m);
        deleted.SoftDelete();
        db.Products.Add(deleted);
        db.Inventories.Add(new Inventory(deleted.Id, 5));
        await db.SaveChangesAsync();

        var handler = new GetProductByIdQueryHandler(db);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(new GetProductByIdQuery(deleted.Id), CancellationToken.None));
    }

    [Fact]
    public async Task CreateOrderCommandHandler_DeductsStock_SnapshotsProduct_AndMergesDuplicateLines()
    {
        await using var db = CreateInMemoryDb();
        var product = new Product("Giay Sneaker", "Chinh hang", 1_200_000m);
        var inventory = new Inventory(product.Id, 10);
        db.Products.Add(product);
        db.Inventories.Add(inventory);
        await db.SaveChangesAsync();

        var handler = new CreateOrderCommandHandler(db);
        var orderId = await handler.Handle(new CreateOrderCommand
        {
            CustomerName = "Nguyen Van A",
            ShippingAddress = "123 Nguyen Hue",
            Note = "Giao nhanh",
            Items = new List<OrderItemRequest>
            {
                new(product.Id, 2),
                new(product.Id, 3)
            }
        }, CancellationToken.None);

        var savedOrder = await db.Orders.Include(o => o.Items).FirstAsync(o => o.Id == orderId);
        var savedInventory = await db.Inventories.FirstAsync(i => i.ProductId == product.Id);

        Assert.Equal(5, savedInventory.StockQuantity);
        Assert.Single(savedOrder.Items);
        Assert.Equal(5, savedOrder.Items.Single().Quantity);
        Assert.Equal("Giay Sneaker", savedOrder.Items.Single().ProductName);
        Assert.Equal(1_200_000m, savedOrder.Items.Single().UnitPrice);
        Assert.Equal(6_000_000m, savedOrder.TotalAmount);
    }

    [Fact]
    public async Task CreateOrderCommandHandler_ThrowsDomainOrNotFound_ForInactiveDeletedOrInsufficientStock()
    {
        await using var db = CreateInMemoryDb();
        var inactive = new Product("San pham ngung ban", "Mo ta", 100_000m);
        inactive.Deactivate();
        var deleted = new Product("San pham da xoa", "Mo ta", 100_000m);
        deleted.SoftDelete();
        var lowStock = new Product("San pham it hang", "Mo ta", 100_000m);

        db.Products.AddRange(inactive, deleted, lowStock);
        db.Inventories.AddRange(
            new Inventory(inactive.Id, 10),
            new Inventory(deleted.Id, 10),
            new Inventory(lowStock.Id, 1));
        await db.SaveChangesAsync();

        var handler = new CreateOrderCommandHandler(db);

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(new CreateOrderCommand
        {
            CustomerName = "Khach",
            ShippingAddress = "Dia chi",
            Items = new List<OrderItemRequest> { new(inactive.Id, 1) }
        }, CancellationToken.None));

        await Assert.ThrowsAsync<DomainException>(() => handler.Handle(new CreateOrderCommand
        {
            CustomerName = "Khach",
            ShippingAddress = "Dia chi",
            Items = new List<OrderItemRequest> { new(lowStock.Id, 2) }
        }, CancellationToken.None));

        await Assert.ThrowsAsync<NotFoundException>(() => handler.Handle(new CreateOrderCommand
        {
            CustomerName = "Khach",
            ShippingAddress = "Dia chi",
            Items = new List<OrderItemRequest> { new(deleted.Id, 1) }
        }, CancellationToken.None));
    }

    [Fact]
    public void CreateOrderCommandValidator_RejectsNoteOver1000Chars()
    {
        var validator = new CreateOrderCommandValidator();
        var command = new CreateOrderCommand
        {
            CustomerName = "Nguyen Van A",
            ShippingAddress = "123 Le Loi",
            Note = new string('a', 1001),
            Items = new List<OrderItemRequest> { new(Guid.NewGuid(), 1) }
        };

        var result = validator.Validate(command);
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateOrderCommand.Note));
    }

    [Fact]
    public void ApplicationDbContext_ConfiguresConcurrencyTokensAndOrderItemConstraints()
    {
        using var db = CreateInMemoryDb();
        var model = db.Model;

        foreach (var entityTypeName in new[] { typeof(Product), typeof(Inventory), typeof(Order) })
        {
            var entityType = model.FindEntityType(entityTypeName)!;
            var rowVersion = entityType.FindProperty("RowVersion")!;
            Assert.True(rowVersion.IsConcurrencyToken);
            Assert.Equal(ValueGenerated.OnAddOrUpdate, rowVersion.ValueGenerated);
        }

        var orderItemType = model.FindEntityType(typeof(OrderItem))!;
        var orderIdProperty = orderItemType.FindProperty("OrderId")!;
        var idProperty = orderItemType.FindProperty("Id")!;

        Assert.False(orderIdProperty.IsNullable);
        Assert.Equal(ValueGenerated.Never, idProperty.ValueGenerated);
    }
}
