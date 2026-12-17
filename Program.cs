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
builder.Services.AddHttpClient<IOrderDecisionClient, NodeRedOrderDecisionClient>(
    (serviceProvider, client) =>
    {
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();
        var baseUrl = configuration["NodeRed:BaseUrl"]
            ?? throw new InvalidOperationException(
                "Node-RED base URL is not configured.");
        var timeoutSeconds = configuration.GetValue<int>(
            "NodeRed:TimeoutSeconds",
            10);

        client.BaseAddress = new Uri(baseUrl);
        client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
    });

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

// app.UseHttpsRedirection

app.MapGet("/", () => Results.Ok(new { status = "Ok" }));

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

app.MapPost("/api/orders/{id:int}/process", async (
    int id,
    OrderService orderService,
    CancellationToken cancellationToken) =>
{
    var order = await orderService.ProcessAsync(id, cancellationToken);
    return TypedResults.Ok(order);
})
    .WithName("ProcessOrder")
    .WithSummary("Process an order")
    .WithDescription("Requests an evaluation from Node-RED and saves the resulting decision as the order status.")
    .Produces<OrderProcessor.DTOs.OrderResponse>(StatusCodes.Status200OK)
    .ProducesProblem(StatusCodes.Status404NotFound)
    .ProducesProblem(StatusCodes.Status409Conflict)
    .ProducesProblem(StatusCodes.Status502BadGateway);

app.Run();

public partial class Program;
