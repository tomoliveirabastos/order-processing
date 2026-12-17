using OrderProcessor.Domain;
using OrderProcessor.DTOs;
using OrderProcessor.Exceptions;
using OrderProcessor.Repositories;

namespace OrderProcessor.Services;

public sealed class OrderService(
    OrderRepository repository,
    IOrderDecisionClient orderDecisionClient)
{
    public async Task<OrderResponse> CreateAsync(
        CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ValidationException("At least one order item is required.");
        }

        var items = new List<(string ProductName, int Quantity, decimal UnitPrice)>(
            request.Items.Count);

        foreach (var item in request.Items)
        {
            if (string.IsNullOrWhiteSpace(item.ProductName))
            {
                throw new ValidationException("Product name is required.");
            }

            if (item.Quantity <= 0)
            {
                throw new ValidationException("Item quantity must be positive.");
            }

            if (item.UnitPrice <= 0)
            {
                throw new ValidationException("Item unit price must be positive.");
            }

            items.Add((
                item.ProductName.Trim(),
                item.Quantity,
                item.UnitPrice));
        }

        Customer customer;

        if (request.CustomerId.HasValue)
        {
            customer = await repository.FindCustomerAsync(
                request.CustomerId.Value,
                cancellationToken)
                ?? throw new ValidationException(
                    $"Customer {request.CustomerId.Value} does not exist.");
        }
        else
        {
            if (request.Customer is null)
            {
                throw new ValidationException(
                    "Customer information or an existing customer ID is required.");
            }

            if (string.IsNullOrWhiteSpace(request.Customer.Name))
            {
                throw new ValidationException("Customer name is required.");
            }

            if (request.Customer.CustomerType is null)
            {
                throw new ValidationException("A valid customer type is required.");
            }

            customer = await repository.CreateCustomerAsync(
                request.Customer.Name.Trim(),
                request.Customer.CustomerType.Value,
                cancellationToken);
        }

        var order = await repository.CreateOrderAsync(
            customer,
            items,
            cancellationToken);
        return Map(order);
    }

    public async Task<OrderResponse> GetAsync(
        int orderId,
        CancellationToken cancellationToken)
    {
        var order = await repository.FindOrderAsync(orderId, cancellationToken)
            ?? throw new OrderNotFoundException(orderId);
        return Map(order);
    }

    public async Task<OrderResponse> ProcessAsync(
        int orderId,
        CancellationToken cancellationToken)
    {
        var order = await repository.FindOrderAsync(orderId, cancellationToken)
            ?? throw new OrderNotFoundException(orderId);

        if (order.Status != OrderStatus.Pending)
        {
            throw new OrderCannotBeProcessedException(orderId, order.Status);
        }

        var decision = await orderDecisionClient.EvaluateAsync(
            orderId,
            cancellationToken);
        var statusHandler = OrderStatusHandler.FromDecision(decision.ToString());

        if (!statusHandler.CanTransitionFrom(order.Status))
        {
            throw new OrderCannotBeProcessedException(orderId, order.Status);
        }

        await repository.UpdateStatusAsync(
            order,
            statusHandler.Status,
            cancellationToken);
        return Map(order);
    }

    private static OrderResponse Map(Order order)
    {
        return new OrderResponse(
            order.Id,
            order.CustomerId,
            order.Status,
            order.CreatedAt,
            new CustomerResponse(
                order.Customer.Id,
                order.Customer.Name,
                order.Customer.CustomerType),
            order.Items
                .Select(item => new OrderItemResponse(
                    item.Id,
                    item.OrderId,
                    item.ProductName,
                    item.Quantity,
                    item.UnitPrice,
                    item.LineTotal))
                .ToList(),
            order.TotalAmount);
    }
}
