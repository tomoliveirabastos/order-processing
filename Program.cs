using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using OrderProcessor.Exceptions;
using OrderProcessor.Persistence;
using OrderProcessor.Repositories;
using OrderProcessor.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<OrderExceptionHandler>();


var connectionString = builder.Configuration.GetConnectionString("OrderProcessor")
    ?? throw new InvalidOperationException(
        "Connection string 'OrderProcessor' is not configured.");
builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddScoped<OrderRepository, PostgresOrderRepository>();
builder.Services.AddScoped<OrderService>();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// app.UseHttpsRedirection();

app.MapPost("/api/orders", async (
    OrderProcessor.DTOs.CreateOrderRequest request,
    OrderService orderService,
    CancellationToken cancellationToken) =>
{
    var order = await orderService.CreateAsync(request, cancellationToken);
    return Results.Created($"/api/orders/{order.Id}", order);
});

app.MapGet("/api/orders/{id:int}", async (
    int id,
    OrderService orderService,
    CancellationToken cancellationToken) =>
{
    var order = await orderService.GetAsync(id, cancellationToken);
    return Results.Ok(order);
});

app.Run();

public partial class Program;
