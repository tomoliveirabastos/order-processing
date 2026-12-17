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
        var service = new OrderService(repository, new StubOrderDecisionClient());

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
        var service = new OrderService(
            new InMemoryOrderRepository(),
            new StubOrderDecisionClient());

        await Assert.ThrowsAsync<OrderNotFoundException>(
            () => service.GetAsync(999, CancellationToken.None));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(-1, 10)]
    public async Task CreateRejectsInvalidItemValues(int quantity, decimal unitPrice)
    {
        var service = new OrderService(
            new InMemoryOrderRepository(),
            new StubOrderDecisionClient());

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

    [Fact]
    public async Task ProcessSavesDecisionReturnedByNodeRed()
    {
        var repository = new InMemoryOrderRepository();
        var customer = await repository.CreateCustomerAsync(
            "Ada",
            CustomerType.Regular,
            CancellationToken.None);
        var order = await repository.CreateOrderAsync(
            customer,
            [("Book", 1, 12m)],
            CancellationToken.None);
        var decisionClient = new StubOrderDecisionClient(OrderStatus.RequiresApproval);
        var service = new OrderService(repository, decisionClient);

        var processed = await service.ProcessAsync(order.Id, CancellationToken.None);

        Assert.Equal(OrderStatus.RequiresApproval, processed.Status);
        Assert.Equal(OrderStatus.RequiresApproval, order.Status);
        Assert.Equal(order.Id, decisionClient.LastOrderId);
    }

    [Fact]
    public async Task ProcessReturnsNotFoundWithoutCallingNodeRedForUnknownOrder()
    {
        var decisionClient = new StubOrderDecisionClient();
        var service = new OrderService(new InMemoryOrderRepository(), decisionClient);

        await Assert.ThrowsAsync<OrderNotFoundException>(
            () => service.ProcessAsync(999, CancellationToken.None));

        Assert.Null(decisionClient.LastOrderId);
    }

    [Fact]
    public async Task ProcessCanUpdateAnOrderThatWasAlreadyProcessed()
    {
        var repository = new InMemoryOrderRepository();
        var customer = await repository.CreateCustomerAsync(
            "Ada",
            CustomerType.Regular,
            CancellationToken.None);
        var order = await repository.CreateOrderAsync(
            customer,
            [("Book", 1, 12m)],
            CancellationToken.None);
        await repository.UpdateStatusAsync(
            order,
            OrderStatus.Rejected,
            CancellationToken.None);

        var decisionClient = new StubOrderDecisionClient(OrderStatus.Approved);
        var service = new OrderService(repository, decisionClient);

        var processed = await service.ProcessAsync(order.Id, CancellationToken.None);

        Assert.Equal(OrderStatus.Approved, processed.Status);
        Assert.Equal(order.Id, decisionClient.LastOrderId);
    }

    private sealed class StubOrderDecisionClient(
        OrderStatus decision = OrderStatus.Approved) : IOrderDecisionClient
    {
        public int? LastOrderId { get; private set; }

        public Task<OrderStatus> EvaluateAsync(
            int orderId,
            CancellationToken cancellationToken)
        {
            LastOrderId = orderId;
            return Task.FromResult(decision);
        }
    }
}
