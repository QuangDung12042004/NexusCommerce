using FluentValidation.Results;

namespace NexusCommerce.Application.Common.Exceptions;

/// <summary>
/// Ném khi dữ liệu đầu vào (Command/Query) vi phạm các rule của FluentValidation.
/// Tầng API sẽ bắt exception này và map thành HTTP 400 Bad Request + Problem Details.
/// </summary>
public class ValidationException : Exception
{
    /// <summary>
    /// Dictionary chứa danh sách lỗi: Key là tên Property, Value là mảng các thông báo lỗi.
    /// VD: { "Name": ["Tên không được để trống", "Tên tối đa 200 ký tự"] }
    /// </summary>
    public IDictionary<string, string[]> Errors { get; }

    public ValidationException()
        : base("One or more validation failures have occurred.")
    {
        Errors = new Dictionary<string, string[]>();
    }

    public ValidationException(IEnumerable<ValidationFailure> failures)
        : this()
    {
        // Group các lỗi theo tên Property
        Errors = failures
            .GroupBy(e => e.PropertyName, e => e.ErrorMessage)
            .ToDictionary(failureGroup => failureGroup.Key, failureGroup => failureGroup.ToArray());
    }
}