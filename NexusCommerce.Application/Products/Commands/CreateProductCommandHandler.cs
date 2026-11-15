using MediatR;
using NexusCommerce.Application.Common.Interfaces;
using NexusCommerce.Domain.Entities;

namespace NexusCommerce.Application.Products.Commands;

public class CreateProductCommandHandler : IRequestHandler<CreateProductCommand, Guid>
{
    private readonly IApplicationDbContext _db;

    public CreateProductCommandHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<Guid> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        // 1. Tạo Entity (Domain sẽ tự validate business rule ở constructor)
        var product = new Product(request.Name, request.Description, request.Price);

        // 2. Tạo Inventory đi kèm (Quan hệ 1-1)
        var inventory = new Inventory(product.Id, request.InitialStock);

        // 3. Add vào DbContext (Change Tracker sẽ theo dõi)
        _db.Products.Add(product);
        _db.Inventories.Add(inventory);

        // 4. Lưu xuống DB
        await _db.SaveChangesAsync(cancellationToken);

        // 5. Trả về Id
        return product.Id;
    }
}