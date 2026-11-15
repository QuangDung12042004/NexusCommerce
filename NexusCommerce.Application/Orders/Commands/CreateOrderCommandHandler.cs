using MediatR;
using Microsoft.EntityFrameworkCore;
using NexusCommerce.Application.Common.Exceptions;
using NexusCommerce.Application.Common.Interfaces;
using NexusCommerce.Domain.Entities;
using NexusCommerce.Domain.Exceptions;

namespace NexusCommerce.Application.Orders.Commands;

public class CreateOrderCommandHandler : IRequestHandler<CreateOrderCommand, Guid>
{
    private readonly IApplicationDbContext _db;

    public CreateOrderCommandHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<Guid> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        // 1. LẤY DỮ LIỆU TỪ DB (Tối ưu với ToDictionaryAsync)
        // Lấy danh sách ID duy nhất để tránh query trùng lặp nếu client gửi trùng ProductId
        var productIds = request.Items.Select(i => i.ProductId).Distinct().ToList();

        // Query 1 lần duy nhất, Include cả Inventory, và đúc ra Dictionary để tra cứu O(1)
        var productsDict = await _db.Products
            .Include(p => p.Inventory)
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        // 2. TẠO ORDER (Aggregate Root)
        var order = new Order(request.CustomerName, request.shippingAddress, request.Note);

        // 3. XỬ LÝ TỪNG MÓN HÀNG (Fail-Fast & Snapshot)
        // Group by ProductId đề phòng client gửi trùng 1 sản phẩm nhiều lần trong giỏ
        var groupedItems = request.Items
            .GroupBy(i => i.ProductId)
            .Select(g => new { ProductId = g.Key, TotalQuantity = g.Sum(i => i.Quantity) });

        foreach (var item in groupedItems)
        {
            // Kiểm tra sản phẩm có tồn tại không (hoặc đã bị soft-delete)
            if (!productsDict.TryGetValue(item.ProductId, out var product))
            {
                throw new NotFoundException(nameof(Product), item.ProductId);
            }

            if (product.Inventory is null)
            {
                throw new DomainException($"Sản phẩm '{product.Name}' chưa được khởi tạo tồn kho.");
            }

            // A. TRỪ KHO (Domain Rule): Nếu hết hàng, method này tự ném DomainException.
            // Lỗi xảy ra trong RAM, chưa đụng tới DB -> Fail-fast!
            product.Inventory.DecreasesStock(item.TotalQuantity);

            // B. THÊM VÀO ĐƠN (Snapshot Pattern):
            // Lưu lại Tên và Giá TẠI THỜI ĐIỂM NÀY vào OrderItem.
            order.AddItem(product.Id, product.Name, product.Price, item.TotalQuantity);
        }

        // 4. LƯU XUỐNG DB (Implicit Transaction)
        // EF Core tự động mở Transaction. 
        // Nó sẽ UPDATE Inventory (do DecreaseStock thay đổi) và INSERT Order + OrderItems.
        // Nếu có bất kỳ lỗi DB nào (VD: Concurrency Conflict), toàn bộ sẽ ROLLBACK.
        _db.Orders.Add(order);
        await _db.SaveChangesAsync(cancellationToken);

        // 5. TRẢ VỀ ID
        return order.Id;
    }
}