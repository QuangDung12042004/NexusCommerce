using FluentValidation;

namespace NexusCommerce.Application.Orders.Commands;

public class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(v => v.CustomerName)
            .NotEmpty().WithMessage("Tên khách hàng là bắt buộc.")
            .MaximumLength(200);

        RuleFor(v => v.ShippingAddress)
            .NotEmpty().WithMessage("Địa chỉ giao hàng là bắt buộc.")
            .MaximumLength(500);

        RuleFor(v => v.Note)
            .MaximumLength(1000).WithMessage("Ghi chú không được vượt quá 1000 ký tự.");

        // Validate cho List: Phải có ít nhất 1 món hàng
        RuleFor(v => v.Items)
            .NotEmpty().WithMessage("Đơn hàng phải có ít nhất một sản phẩm.");

        // Validate cho TỪNG PHẦN TỬ trong List
        RuleForEach(v => v.Items).SetValidator(new OrderItemRequestValidator());
    }
}

public class OrderItemRequestValidator : AbstractValidator<OrderItemRequest>
{
    public OrderItemRequestValidator()
    {
        RuleFor(v => v.ProductId)
            .NotEmpty().WithMessage("ProductId không được để trống.");

        RuleFor(v => v.Quantity)
            .GreaterThan(0).WithMessage("Số lượng mua phải lớn hơn 0.");
    }
}