using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using NexusCommerce.Domain.Exceptions;

namespace NexusCommerce.Domain.Entities;

public partial class Product
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public string Slug { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public decimal Price { get; private set; }
    public bool IsActive { get; private set; }
    public bool IsDeleted { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public uint RowVersion { get; private set; }
    public Inventory? Inventory { get; private set; }

    private Product() { }

    public Product(string name, string description, decimal price)
    {
        ValidateName(name);
        ValidatePrice(price);

        Id = Guid.NewGuid();
        Name = name.Trim();
        Slug = GenerateSlug(Name);
        Description = description?.Trim() ?? string.Empty;
        Price = price;
        IsActive = true;
        IsDeleted = false;
        CreatedAt = DateTime.UtcNow;
    }

    public void Update(string name, string description)
    {
        ValidateName(name);

        Name = name.Trim();
        Slug = GenerateSlug(Name);
        Description = description?.Trim() ?? string.Empty;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdatePrice(decimal price)
    {
        ValidatePrice(price);

        Price = price;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate()
    {
        if (IsDeleted)
        {
            throw new DomainException("Không thể kích hoạt sản phẩm đã bị xóa.");
        }

        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SoftDelete()
    {
        IsDeleted = true;
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public void DecreaseStock(int quantity)
    {
        if (IsDeleted)
        {
            throw new DomainException($"Sản phẩm '{Name}' đã bị xóa.");
        }
        if (!IsActive)
        {
            throw new DomainException($"Sản phẩm '{Name}' hiện đang ngừng bán.");
        }
        if (Inventory is null)
        {
            throw new DomainException($"Sản phẩm '{Name}' chưa được khởi tạo tồn kho.");
        }

        Inventory.DecreaseStock(quantity);
    }

    private static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Tên sản phẩm không được để trống.");
        }
    }

    private static void ValidatePrice(decimal price)
    {
        if (price < 0)
        {
            throw new DomainException("Giá sản phẩm không được âm.");
        }
    }

    private static string GenerateSlug(string input)
    {
        var normalized = input
            .Replace('đ', 'd')
            .Replace('Đ', 'd')
            .Normalize(NormalizationForm.FormD);

        var sb = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(ch);
            }
        }

        var slug = NonAlphanumericRegex().Replace(sb.ToString().ToLowerInvariant(), "-").Trim('-');
        return string.IsNullOrEmpty(slug) ? Guid.NewGuid().ToString("N")[..8] : slug;
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphanumericRegex();
}
