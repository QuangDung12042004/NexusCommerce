using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NexusCommerce.Application.Orders.Commands
{
    public record CreateOrderCommand : IRequest<Guid>
    {
        public string CustomerName { get; init; } = string.Empty;
        public string shippingAddress { get; init; } = string.Empty;
        public string? Note { get; init; }

        public Guid CustomerId { get; init; }
        public List<OrderItemRequest> Items { get; init; } = new();
    }
    public record OrderItemRequest(Guid ProductId, int Quantity);
}
