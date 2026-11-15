using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexusCommerce.Application.Common;
using NexusCommerce.Application.Common.Behaviors;
using NexusCommerce.Application.Common.Exceptions;
using NexusCommerce.Application.Common.Interfaces;
using NexusCommerce.Application.Products.Commands;
using NexusCommerce.Application.Products.Queries;
using NexusCommerce.Infrastructure.Persistence;

Console.WriteLine("=== DAY 12: COMMAND + FLUENTVALIDATION + PIPELINE ===\n");

var services = new ServiceCollection();

// 1. Đăng ký DbContext
services.AddDbContext<ApplicationDbContext>(opt =>
    opt.UseNpgsql("Host=localhost;Port=5432;Database=nexus_commerce;Username=nexus_user;Password=nexus_secret_123"));
services.AddScoped<IApplicationDbContext>(provider =>
    provider.GetRequiredService<ApplicationDbContext>());

services.AddLogging();

// 2. Đăng ký MediatR
services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(PingQuery).Assembly));

// 3. Đăng ký FluentValidation (tự động quét assembly tìm các class kế thừa AbstractValidator)
services.AddValidatorsFromAssembly(typeof(CreateProductCommand).Assembly);

// 4. ĐĂNG KÝ PIPELINE BEHAVIOR (Cực kỳ quan trọng!)
// Bảo MediatR: "Mỗi khi có request, hãy chạy ValidationBehavior trước khi chạy Handler"
services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

var provider = services.BuildServiceProvider();

using var scope = provider.CreateScope();
var sender = scope.ServiceProvider.GetRequiredService<ISender>();

// ===== TEST 1: DỮ LIỆU HỢP LỆ =====
Console.WriteLine("[TEST 1] Tạo sản phẩm hợp lệ...");
try
{
    var validCommand = new CreateProductCommand
    {
        Name = "Ao Thun Dep Trai",
        Description = "Chat cotton 100%",
        Price = 150000,
        InitialStock = 50
    };

    var newId = await sender.Send(validCommand);
    Console.WriteLine($"✅ Tạo thành công! Product ID: {newId}");
}
catch (Exception ex)
{
    Console.WriteLine($"❌ Lỗi không mong muốn: {ex.Message}");
}

// ===== TEST 2: DỮ LIỆU RÁC (BỊ CHẶN Ở CỔNG) =====
Console.WriteLine("\n[TEST 2] Tạo sản phẩm RÁC (Tên rỗng, Giá âm)...");
try
{
    var invalidCommand = new CreateProductCommand
    {
        Name = "", // Lỗi: Rỗng
        Description = "Mo ta",
        Price = -5000, // Lỗi: Giá âm
        InitialStock = 10
    };

    await sender.Send(invalidCommand);
    Console.WriteLine("❌ LỖI HỆ THỐNG: Đáng lẽ phải bị chặn bởi ValidationBehavior!");
}
catch (NexusCommerce.Application.Common.Exceptions.ValidationException ex)
{
    Console.WriteLine("✅ Chặn thành công ở ValidationBehavior! Chi tiết lỗi:");
    foreach (var error in ex.Errors)
    {
        Console.WriteLine($"   - Thuộc tính [{error.Key}]:");
        foreach (var msg in error.Value)
        {
            Console.WriteLine($"      + {msg}");
        }
    }
}

// ===== TEST 3: KIỂM TRA LẠI DB (QUERY) =====
Console.WriteLine("\n[TEST 3] Query lại danh sách để xem sản phẩm mới...");
var list = await sender.Send(new GetProductsQuery { PageIndex = 1, PageSize = 5 });
Console.WriteLine($"Tổng số sản phẩm hiện có: {list.TotalCount}");
foreach (var p in list.Items) Console.WriteLine($"   - {p.Name} | {p.Price}");

Console.WriteLine("\n=== HOÀN TẤT DAY 12 ===");