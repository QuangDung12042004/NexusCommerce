using MediatR;
using Microsoft.EntityFrameworkCore;
using NexusCommerce.Application.Common.Exceptions;
using NexusCommerce.Application.Common.Interfaces;
using NexusCommerce.Application.Products.Dtos;

namespace NexusCommerce.Application.Products.Queries;

public class GetProductByIdQueryHandler : IRequestHandler<GetProductByIdQuery, ProductDto>
{
    private readonly IApplicationDbContext _db;

    public GetProductByIdQueryHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<ProductDto> Handle(GetProductByIdQuery request, CancellationToken cancellationToken)
    {
        // 1. Query CHỈ ĐỌC → AsNoTracking.
        // 2. Include(Inventory) để eager-load tồn kho (tránh N+1 / null khi map StockQuantity).
        // 3. FirstOrDefaultAsync: áp dụng Global Query Filter (loại product đã soft-delete).
        var product = await _db.Products
            .AsNoTracking()
            .Include(p => p.Inventory)
            .FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);

        // 4. Không tìm thấy → ném exception CỤ THỂ (tầng API sẽ map thành 404).
        if (product is null)
            throw new NotFoundException(nameof(Domain.Entities.Product), request.Id);

        // 5. Entity ĐÃ nằm trong RAM → dùng FromEntity (khác Day 10: projection trong SQL).
        return ProductDto.FromEntity(product);
    }
}