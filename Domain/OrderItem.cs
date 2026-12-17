namespace OrderProcessor.Domain;

public sealed class OrderItem
{
    public int Id { get; init; }
    public int OrderId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal LineTotal => Quantity * UnitPrice;
}
