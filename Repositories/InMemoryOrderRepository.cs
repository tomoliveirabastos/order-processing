using OrderProcessor.Domain;

namespace OrderProcessor.Repositories;

public sealed class InMemoryOrderRepository : OrderRepository
{
    private readonly object _sync = new();
    private readonly Dictionary<int, Customer> _customers = [];
    private readonly Dictionary<int, Order> _orders = [];
    private int _nextCustomerId = 1;
    private int _nextOrderId = 1;
    private int _nextItemId = 1;

    public override Task<Customer?> FindCustomerAsync(
        int customerId,
        CancellationToken cancellationToken)
    {
        lock (_sync)
        {
            _customers.TryGetValue(customerId, out var customer);
            return Task.FromResult(customer);
        }
    }

    public override Task<Customer> CreateCustomerAsync(
        string name,
        CustomerType customerType,
        CancellationToken cancellationToken)
    {
        lock (_sync)
        {
            var customer = new Customer
            {
                Id = _nextCustomerId++,
                Name = name,
                CustomerType = customerType
            };
            _customers[customer.Id] = customer;
            return Task.FromResult(customer);
        }
    }

    public override Task<Order> CreateOrderAsync(
        Customer customer,
        IReadOnlyCollection<(string ProductName, int Quantity, decimal UnitPrice)> items,
        CancellationToken cancellationToken)
    {
        lock (_sync)
        {
            var order = new Order
            {
                Id = _nextOrderId++,
                CustomerId = customer.Id,
                Customer = customer,
                Status = OrderStatus.Pending,
                CreatedAt = DateTimeOffset.UtcNow
            };

            foreach (var item in items)
            {
                order.Items.Add(new OrderItem
                {
                    Id = _nextItemId++,
                    OrderId = order.Id,
                    ProductName = item.ProductName,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice
                });
            }

            _orders[order.Id] = order;
            return Task.FromResult(order);
        }
    }

    public override Task<Order?> FindOrderAsync(
        int orderId,
        CancellationToken cancellationToken)
    {
        lock (_sync)
        {
            _orders.TryGetValue(orderId, out var order);
            return Task.FromResult(order);
        }
    }

    public override Task UpdateStatusAsync(
        Order order,
        OrderStatus status,
        CancellationToken cancellationToken)
    {
        lock (_sync)
        {
            order.Status = status;
            return Task.CompletedTask;
        }
    }
}
