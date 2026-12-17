namespace OrderProcessor.Domain;

public abstract class OrderStatusHandler
{
    public abstract OrderStatus Status { get; }

    public virtual bool CanTransitionFrom(OrderStatus currentStatus) =>
        currentStatus == OrderStatus.Pending;

    public static OrderStatusHandler FromDecision(string decision)
    {
        if (!Enum.TryParse<OrderStatus>(decision, ignoreCase: true, out var status))
        {
            throw new ArgumentException("Unsupported order decision.", nameof(decision));
        }

        return status switch
        {
            OrderStatus.Approved => new ApprovedStatusHandler(),
            OrderStatus.Rejected => new RejectedStatusHandler(),
            OrderStatus.RequiresApproval => new RequiresApprovalStatusHandler(),
            _ => throw new ArgumentException("Unsupported order decision.", nameof(decision))
        };
    }
}

public sealed class ApprovedStatusHandler : OrderStatusHandler
{
    public override OrderStatus Status => OrderStatus.Approved;
}

public sealed class RejectedStatusHandler : OrderStatusHandler
{
    public override OrderStatus Status => OrderStatus.Rejected;
}

public sealed class RequiresApprovalStatusHandler : OrderStatusHandler
{
    public override OrderStatus Status => OrderStatus.RequiresApproval;
}
