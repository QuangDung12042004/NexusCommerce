using FluentValidation;

namespace NexusCommerce.Application.Products.Commands;

/// <summary>
/// Class chứa các rule validate cho CreateProductCommand.
/// Tách biệt hoàn toàn với Command, giữ cho Command sạch sẽ (chỉ chứa data).
/// </summary>
public class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(v => v.Name)
            .NotEmpty().WithMessage("Tên sản phẩm là bắt buộc.")
            .MaximumLength(200).WithMessage("Tên sản phẩm không được vượt quá 200 ký tự.");

        RuleFor(v => v.Description)
            .MaximumLength(2000).WithMessage("Mô tả không được vượt quá 2000 ký tự.");

        RuleFor(v => v.Price)
            .GreaterThanOrEqualTo(0).WithMessage("Giá sản phẩm không được âm.");

        RuleFor(v => v.InitialStock)
            .GreaterThanOrEqualTo(0).WithMessage("Tồn kho ban đầu không được âm.");
    }
}