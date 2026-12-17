namespace OrderProcessor.Domain;

public sealed class Order
{
    public int Id { get; init; }
    public int CustomerId { get; init; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public Customer Customer { get; init; } = null!;
    public List<OrderItem> Items { get; init; } = [];
    public decimal TotalAmount => Items.Sum(item => item.LineTotal);
}
