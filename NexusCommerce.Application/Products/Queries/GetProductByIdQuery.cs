using MediatR;
using NexusCommerce.Application.Products.Dtos;

namespace NexusCommerce.Application.Products.Queries;

/// <summary>
/// QUERY: lấy chi tiết một sản phẩm theo Id.
/// Trả về ProductDto (bản chi tiết, kèm tồn kho).
/// </summary>
public record GetProductByIdQuery(Guid Id) : IRequest<ProductDto>;