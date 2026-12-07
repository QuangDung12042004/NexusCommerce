using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NexusCommerce.Application.Common.Interfaces;
using NexusCommerce.Domain.Entities;
using ValidationException = NexusCommerce.Application.Common.Exceptions.ValidationException;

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
        // 1. Tạo Entity (Domain sẽ tự validate business rule và generate slug)
        var product = new Product(request.Name, request.Description, request.Price);

        // 2. Kiểm tra trùng slug (kể cả sản phẩm đã soft-delete vì DB vẫn có unique index)
        var slugExists = await _db.Products
            .IgnoreQueryFilters()
            .AnyAsync(p => p.Slug == product.Slug, cancellationToken);

        if (slugExists)
        {
            throw new ValidationException(new[]
            {
                new ValidationFailure(nameof(request.Name), $"Sản phẩm với slug '{product.Slug}' đã tồn tại.")
            });
        }

        // 3. Tạo Inventory đi kèm (Quan hệ 1-1)
        var inventory = new Inventory(product.Id, request.InitialStock);

        // 4. Add vào DbContext (Change Tracker sẽ theo dõi)
        _db.Products.Add(product);
        _db.Inventories.Add(inventory);

        // 5. Lưu xuống DB
        await _db.SaveChangesAsync(cancellationToken);

        // 6. Trả về Id
        return product.Id;
    }
}
