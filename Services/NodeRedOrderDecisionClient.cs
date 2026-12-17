using System.Net.Http.Json;
using System.Text.Json;
using OrderProcessor.Domain;
using OrderProcessor.Exceptions;

namespace OrderProcessor.Services;

public sealed class NodeRedOrderDecisionClient(
    HttpClient httpClient,
    IConfiguration configuration) : IOrderDecisionClient
{
    public async Task<OrderStatus> EvaluateAsync(
        int orderId,
        CancellationToken cancellationToken)
    {
        var endpoint = configuration["NodeRed:EvaluateOrderEndpoint"]
            ?? throw new InvalidOperationException(
                "Node-RED endpoint 'EvaluateOrderEndpoint' is not configured.");

        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                endpoint,
                new { orderId },
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw new NodeRedIntegrationException(
                    $"Node-RED returned HTTP {(int)response.StatusCode}.");
            }

            var result = await response.Content.ReadFromJsonAsync<EvaluationResponse>(
                cancellationToken);

            if (result is null || result.OrderId != orderId)
            {
                throw new NodeRedIntegrationException(
                    "Node-RED returned an invalid order evaluation.");
            }

            if (!Enum.TryParse<OrderStatus>(
                    result.Decision,
                    ignoreCase: true,
                    out var status)
                || status == OrderStatus.Pending
                || !Enum.IsDefined(status))
            {
                throw new NodeRedIntegrationException(
                    "Node-RED returned an unsupported order decision.");
            }

            return status;
        }
        catch (HttpRequestException exception)
        {
            throw new NodeRedIntegrationException(
                "Unable to communicate with Node-RED.",
                exception);
        }
        catch (JsonException exception)
        {
            throw new NodeRedIntegrationException(
                "Node-RED returned an invalid response.",
                exception);
        }
    }

    private sealed record EvaluationResponse(int OrderId, string Decision);
}
