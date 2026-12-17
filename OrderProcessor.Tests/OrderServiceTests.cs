using OrderProcessor.Domain;
using OrderProcessor.DTOs;
using OrderProcessor.Exceptions;
using OrderProcessor.Repositories;
using OrderProcessor.Services;

namespace OrderProcessor.Tests;

public sealed class OrderServiceTests
{

    [Fact]
    public async Task CreateUsingExistingCustomerKeepsRelationship()
    {
        var repository = new InMemoryOrderRepository();
        var customer = await repository.CreateCustomerAsync(
            "Existing",
            CustomerType.Regular,
            CancellationToken.None);
        var service = new OrderService(repository);

        var created = await service.CreateAsync(new CreateOrderRequest
        {
            CustomerId = customer.Id,
            Items =
            [
                new CreateOrderItemRequest
                {
                    ProductName = "Book",
                    Quantity = 1,
                    UnitPrice = 12m
                }
            ]
        }, CancellationToken.None);

        Assert.Equal(customer.Id, created.CustomerId);
        Assert.Equal("Existing", created.Customer.Name);
    }

    [Fact]
    public async Task GetReturnsNotFoundForUnknownOrder()
    {
        var service = new OrderService(new InMemoryOrderRepository());

        await Assert.ThrowsAsync<OrderNotFoundException>(
            () => service.GetAsync(999, CancellationToken.None));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(-1, 10)]
    public async Task CreateRejectsInvalidItemValues(int quantity, decimal unitPrice)
    {
        var service = new OrderService(new InMemoryOrderRepository());

        await Assert.ThrowsAsync<ValidationException>(
            () => service.CreateAsync(new CreateOrderRequest
            {
                Customer = new CreateCustomerRequest
                {
                    Name = "Ada",
                    CustomerType = CustomerType.Regular
                },
                Items =
                [
                    new CreateOrderItemRequest
                    {
                        ProductName = "Invalid",
                        Quantity = quantity,
                        UnitPrice = unitPrice
                    }
                ]
            }, CancellationToken.None));
    }
}
