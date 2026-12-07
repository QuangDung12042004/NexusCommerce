using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NexusCommerce.API.Middleware;
using NexusCommerce.Application.Common.Behaviors;
using NexusCommerce.Application.Common.Interfaces;
using NexusCommerce.Application.Orders.Commands;
using NexusCommerce.Application.Products.Commands;
using NexusCommerce.Application.Products.Queries;
using NexusCommerce.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddDbContext<ApplicationDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IApplicationDbContext>(sp =>
    sp.GetRequiredService<ApplicationDbContext>());

var applicationAssembly = typeof(CreateProductCommand).Assembly;
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(applicationAssembly));
builder.Services.AddValidatorsFromAssembly(applicationAssembly);
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapGet("/api/products", async ([AsParameters] GetProductsQuery query, ISender sender, CancellationToken ct) =>
    Results.Ok(await sender.Send(query, ct)));

app.MapGet("/api/products/{id:guid}", async (Guid id, ISender sender, CancellationToken ct) =>
    Results.Ok(await sender.Send(new GetProductByIdQuery(id), ct)));

app.MapPost("/api/products", async (CreateProductCommand command, ISender sender, CancellationToken ct) =>
{
    var id = await sender.Send(command, ct);
    return Results.Created($"/api/products/{id}", new { id });
});

app.MapPost("/api/orders", async (CreateOrderCommand command, ISender sender, CancellationToken ct) =>
{
    var id = await sender.Send(command, ct);
    return Results.Created($"/api/orders/{id}", new { id });
});

app.Run();
