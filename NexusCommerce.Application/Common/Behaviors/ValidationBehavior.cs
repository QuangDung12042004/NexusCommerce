using FluentValidation;
using MediatR;
using ValidationException = NexusCommerce.Application.Common.Exceptions.ValidationException;

namespace NexusCommerce.Application.Common.Behaviors;

/// <summary>
/// Pipeline Behavior tự động chạy TRƯỚC mọi Request (Command/Query).
/// Nó tìm tất cả Validator tương ứng với Request, chạy chúng, 
/// và ném ValidationException nếu có lỗi.
/// </summary>
public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    // Inject TẤT CẢ các Validator của TRequest (thường là 1, nhưng thiết kế cho nhiều)
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (_validators.Any())
        {
            var context = new ValidationContext<TRequest>(request);

            // Chạy song song tất cả validator
            var validationResults = await Task.WhenAll(
                _validators.Select(v => v.ValidateAsync(context, cancellationToken)));

            // Gom tất cả lỗi lại
            var failures = validationResults
                .SelectMany(r => r.Errors)
                .Where(f => f != null)
                .ToList();

            // Nếu có lỗi -> Chặn đứng, ném Exception, KHÔNG BAO GIỜ gọi next() (Handler)
            if (failures.Count != 0)
            {
                throw new ValidationException(failures);
            }
        }

        // Nếu không có lỗi -> Mở cổng cho Request đi tiếp vào Handler
        return await next();
    }
}