namespace NexusCommerce.Application.Common.Exceptions;

/// <summary>
/// Ném khi một entity không tồn tại (hoặc đã bị soft-delete nên không nhìn thấy).
/// Tầng API sẽ bắt exception này và map thành HTTP 404 Not Found.
/// </summary>
public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }

    /// <summary>
    /// Convenience: tạo message chuẩn từ tên entity + khóa.
    /// VD: NotFoundException("Product", id) → 'Entity "Product" (abc-...) was not found.'
    /// </summary>
    public NotFoundException(string name, object key)
        : base($"Entity \"{name}\" ({key}) was not found.")
    {
    }
}