namespace NexusCommerce.Domain.Enums;

public enum OrderStatus
{
    /// <summary>
    /// Đơn vừa được tạo, chờ khách thanh toán.
    /// Đặt = 0 để giá trị mặc định của int là Pending (hợp logic nghiệp vụ).
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Khách đã thanh toán thành công.
    /// </summary>
    Paid = 1,

    /// <summary>
    /// Đơn đã được giao cho đơn vị vận chuyển.
    /// </summary>
    Shipped = 2,

    /// <summary>
    /// Khách đã nhận được hàng.
    /// </summary>
    Delivered = 3,

    /// <summary>
    /// Khách đã hủy đơn hàng.
    /// </summary>
    Canceled = 4
}
