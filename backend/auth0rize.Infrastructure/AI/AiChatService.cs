using System.Text;
using System.Text.Json;

namespace Auth0rize.Infrastructure.AI;

public sealed class AiChatService(IAiConfigService aiConfigService, IHttpClientFactory httpClientFactory) : IAiChatService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public async Task<string> CompleteAsync(string prompt, CancellationToken cancellationToken = default)
    {
        var settings = aiConfigService.GetEffectiveSettings()
            ?? throw new InvalidOperationException("El servicio de IA no está configurado.");

        var client = httpClientFactory.CreateClient("ai");
        client.Timeout = TimeSpan.FromSeconds(30);

        var url = $"{settings.BaseUrl}/chat/completions";
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", settings.ApiKey);

        var payload = new
        {
            model = settings.Model,
            messages = new[] { new { role = "user", content = prompt } },
            max_tokens = 256
        };

        request.Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");

        using var response = await client.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"El proveedor de IA respondió {(int)response.StatusCode}: {Truncate(body, 300)}");

        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        if (root.TryGetProperty("choices", out var choices) &&
            choices.GetArrayLength() > 0 &&
            choices[0].TryGetProperty("message", out var message) &&
            message.TryGetProperty("content", out var content))
        {
            return content.GetString() ?? string.Empty;
        }

        throw new InvalidOperationException("Respuesta inesperada del proveedor de IA.");
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength] + "...";
}
