using FluentValidation;

namespace NexusCommerce.Application.Products.Queries;

public class GetProductsQueryValidator : AbstractValidator<GetProductsQuery>
{
    public GetProductsQueryValidator()
    {
        RuleFor(q => q.PageIndex)
            .GreaterThanOrEqualTo(1).WithMessage("PageIndex phải lớn hơn hoặc bằng 1.");

        RuleFor(q => q.PageSize)
            .InclusiveBetween(1, 100).WithMessage("PageSize phải nằm trong khoảng từ 1 đến 100.");

        RuleFor(q => q.MinPrice)
            .GreaterThanOrEqualTo(0).WithMessage("Giá tối thiểu không được âm.")
            .When(q => q.MinPrice.HasValue);

        RuleFor(q => q.MaxPrice)
            .GreaterThanOrEqualTo(0).WithMessage("Giá tối đa không được âm.")
            .When(q => q.MaxPrice.HasValue);

        RuleFor(q => q.MaxPrice)
            .GreaterThanOrEqualTo(q => q.MinPrice!.Value)
            .WithMessage("Giá tối đa phải lớn hơn hoặc bằng giá tối thiểu.")
            .When(q => q.MinPrice.HasValue && q.MaxPrice.HasValue);
    }
}
