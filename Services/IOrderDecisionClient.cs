using OrderProcessor.Domain;

namespace OrderProcessor.Services;

public interface IOrderDecisionClient
{
    Task<OrderStatus> EvaluateAsync(int orderId, CancellationToken cancellationToken);
}
