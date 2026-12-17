using Microsoft.EntityFrameworkCore;
using OrderProcessor.Domain;
using OrderProcessor.Persistence;

namespace OrderProcessor.Repositories;

public sealed class PostgresOrderRepository(OrderDbContext dbContext) : OrderRepository
{
    public override Task<Customer?> FindCustomerAsync(
        int customerId,
        CancellationToken cancellationToken)
    {
        return dbContext.Customers
            .SingleOrDefaultAsync(customer => customer.Id == customerId, cancellationToken);
    }

    public override async Task<Customer> CreateCustomerAsync(
        string name,
        CustomerType customerType,
        CancellationToken cancellationToken)
    {
        var customer = new Customer
        {
            Name = name,
            CustomerType = customerType
        };

        dbContext.Customers.Add(customer);
        await dbContext.SaveChangesAsync(cancellationToken);
        return customer;
    }

    public override async Task<Order> CreateOrderAsync(
        Customer customer,
        IReadOnlyCollection<(string ProductName, int Quantity, decimal UnitPrice)> items,
        CancellationToken cancellationToken)
    {
        var order = new Order
        {
            CustomerId = customer.Id,
            Customer = customer,
            Status = OrderStatus.Pending,
            CreatedAt = DateTimeOffset.UtcNow
        };

        foreach (var item in items)
        {
            order.Items.Add(new OrderItem
            {
                ProductName = item.ProductName,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice
            });
        }

        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync(cancellationToken);
        return order;
    }

    public override Task<Order?> FindOrderAsync(
        int orderId,
        CancellationToken cancellationToken)
    {
        return dbContext.Orders
            .Include(order => order.Customer)
            .Include(order => order.Items)
            .SingleOrDefaultAsync(order => order.Id == orderId, cancellationToken);
    }

    public override async Task UpdateStatusAsync(
        Order order,
        OrderStatus status,
        CancellationToken cancellationToken)
    {
        order.Status = status;
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
