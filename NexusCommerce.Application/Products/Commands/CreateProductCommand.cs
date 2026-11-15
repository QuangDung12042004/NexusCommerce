using MediatR;

namespace NexusCommerce.Application.Products.Commands;

/// <summary>
/// COMMAND: Tạo một sản phẩm mới.
/// Trả về Guid (Id của sản phẩm vừa tạo) để client có thể redirect sang trang chi tiết.
/// </summary>
public record CreateProductCommand : IRequest<Guid>
{
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public int InitialStock { get; init; } // Số lượng tồn kho ban đầu
}