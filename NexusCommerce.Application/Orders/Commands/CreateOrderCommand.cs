using MediatR;

namespace NexusCommerce.Application.Orders.Commands;

public record CreateOrderCommand : IRequest<Guid>
{
    public string CustomerName { get; init; } = string.Empty;
    public string ShippingAddress { get; init; } = string.Empty;
    public string? Note { get; init; }
    public List<OrderItemRequest> Items { get; init; } = new();
}

public record OrderItemRequest(Guid ProductId, int Quantity);
