using System.Text.Json.Serialization;
using OrderProcessor.Domain;

namespace OrderProcessor.DTOs;

public sealed class CreateCustomerRequest
{
    public string? Name { get; init; }
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public CustomerType? CustomerType { get; init; }
}

public sealed class CreateOrderItemRequest
{
    public string? ProductName { get; init; }
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
}

public sealed class CreateOrderRequest
{
    public int? CustomerId { get; init; }
    public CreateCustomerRequest? Customer { get; init; }
    public List<CreateOrderItemRequest>? Items { get; init; }
}

public sealed record CustomerResponse(
    int Id,
    string Name,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    CustomerType CustomerType);

public sealed record OrderItemResponse(
    int Id,
    int OrderId,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public sealed record OrderResponse(
    int Id,
    int CustomerId,
    [property: JsonConverter(typeof(JsonStringEnumConverter))]
    OrderStatus Status,
    DateTimeOffset CreatedAt,
    CustomerResponse Customer,
    List<OrderItemResponse> Items,
    decimal TotalAmount);
