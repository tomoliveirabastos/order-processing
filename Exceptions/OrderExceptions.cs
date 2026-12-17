using OrderProcessor.Domain;

namespace OrderProcessor.Exceptions;

public sealed class ValidationException(string message) : Exception(message);

public sealed class OrderNotFoundException(int orderId)
    : Exception($"Order {orderId} was not found.");

public sealed class OrderCannotBeProcessedException(int orderId, OrderStatus status)
    : Exception($"Order {orderId} cannot be processed while its status is {status}.");

public sealed class NodeRedIntegrationException(string message, Exception? innerException = null)
    : Exception(message, innerException);

