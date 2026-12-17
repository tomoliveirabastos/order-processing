namespace OrderProcessor.Exceptions;

public sealed class ValidationException(string message) : Exception(message);

public sealed class OrderNotFoundException(int orderId)
    : Exception($"Order {orderId} was not found.");

public sealed class NodeRedIntegrationException(string message, Exception? innerException = null)
    : Exception(message, innerException);

