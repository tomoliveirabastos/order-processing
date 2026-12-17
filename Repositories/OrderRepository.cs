using OrderProcessor.Domain;

namespace OrderProcessor.Repositories;

public abstract class OrderRepository
{
    public abstract Task<Customer?> FindCustomerAsync(
        int customerId,
        CancellationToken cancellationToken);

    public abstract Task<Customer> CreateCustomerAsync(
        string name,
        CustomerType customerType,
        CancellationToken cancellationToken);

    public abstract Task<Order> CreateOrderAsync(
        Customer customer,
        IReadOnlyCollection<(string ProductName, int Quantity, decimal UnitPrice)> items,
        CancellationToken cancellationToken);

    public abstract Task<Order?> FindOrderAsync(
        int orderId,
        CancellationToken cancellationToken);

    public abstract Task UpdateStatusAsync(
        Order order,
        OrderStatus status,
        CancellationToken cancellationToken);
}
