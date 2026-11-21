using System.Globalization;
using System.Text.Json;
using Auth0rize.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Auth0rize.Infrastructure.AI;

/// <summary>
/// Consulta al proveedor configurado el catálogo de modelos disponibles (endpoint /models),
/// normaliza la respuesta y marca cuáles son gratuitos.
/// </summary>
public sealed class AiModelCatalogService(IAiConfigService aiConfigService, IHttpClientFactory httpClientFactory,
    ILogger<AiModelCatalogService> logger)
    : IAiModelCatalogService
{
    private static readonly string[] ValidProviders = ["groq", "cerebras", "openrouter", "ollama"];

    private static readonly Dictionary<string, string> DefaultBaseUrls =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["groq"] = "https://api.groq.com/openai/v1",
            ["cerebras"] = "https://api.cerebras.ai/v1",
            ["openrouter"] = "https://openrouter.ai/api/v1",
            ["ollama"] = "https://ollama.com/v1"
        };

    /// <summary>Tokens que identifican modelos que no son de chat (STT/TTS, embeddings, guardias, generación de imagen o música...).</summary>
    private static readonly string[] NonChatTokens =
        ["whisper", "tts", "stt", "embed", "rerank", "guard", "moderation", "audio", "image", "safety", "orpheus", "lyria"];

    public async Task<AiModelsResponse> ListAsync(AiModelsRequest request, CancellationToken cancellationToken = default)
    {
        var provider = string.IsNullOrWhiteSpace(request.Provider)
            ? null
            : request.Provider.Trim().ToLowerInvariant();

        if (provider is not null && !ValidProviders.Contains(provider))
            throw new ValidationException("Provider", "El proveedor debe ser groq, cerebras, openrouter u ollama.");

        var stored = aiConfigService.GetStoredSettings();
        if (provider is null) provider = stored?.Provider?.ToLowerInvariant() ?? "groq";

        // La clave guardada solo sirve si pertenece al mismo proveedor que se está consultando.
        var storedMatches = stored is not null &&
                             string.Equals(stored.Provider, provider, StringComparison.OrdinalIgnoreCase);

        var apiKey = !string.IsNullOrWhiteSpace(request.ApiKey)
            ? request.ApiKey.Trim()
            : storedMatches ? stored!.ApiKey : string.Empty;

        var baseUrl = !string.IsNullOrWhiteSpace(request.BaseUrl)
            ? request.BaseUrl.Trim().TrimEnd('/')
            : storedMatches && !string.IsNullOrWhiteSpace(stored!.BaseUrl)
                ? stored.BaseUrl.TrimEnd('/')
                : DefaultBaseUrls[provider];

        if (provider != "ollama" && string.IsNullOrEmpty(apiKey))
            throw new DomainException("AI_KEY_REQUIRED", "Configura la clave del API del proveedor para poder listar sus modelos.");

        var body = await FetchModelListAsync(provider, baseUrl, apiKey, cancellationToken);
        logger.LogDebug("MODELS_RAW[{Provider}] {Length} bytes", provider, body.Length);
        var models = ParseModels(provider, body)
            .OrderBy(m => m.Free ? 0 : 1)
            .ThenBy(m => m.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (models.Count == 0)
            throw new DomainException("AI_MODELS_EMPTY", "El proveedor no devolvió modelos de texto disponibles.");

        return new AiModelsResponse
        {
            Provider = provider,
            BaseUrl = baseUrl,
            Models = models
        };
    }

    private async Task<string> FetchModelListAsync(string provider, string baseUrl, string apiKey, CancellationToken cancellationToken)
    {
        var candidates = new List<string> { $"{baseUrl}/models" };
        if (provider == "ollama")
        {
            // Ollama local expone su propio listado si la URL base no lleva /v1.
            var root = baseUrl.EndsWith("/v1", StringComparison.OrdinalIgnoreCase)
                ? baseUrl[..^3].TrimEnd('/')
                : baseUrl;
            candidates.Add($"{root}/api/tags");
        }

        var client = httpClientFactory.CreateClient("ai");
        client.Timeout = TimeSpan.FromSeconds(20);

        Exception? lastConnectError = null;
        string? lastErrorBody = null;
        var lastStatus = 502;

        foreach (var url in candidates)
        {
            try
            {
                using var message = new HttpRequestMessage(HttpMethod.Get, url);
                message.Headers.Accept.ParseAdd("application/json");
                if (!string.IsNullOrEmpty(apiKey))
                    message.Headers.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", apiKey);

                using var response = await client.SendAsync(message, cancellationToken);
                var body = await response.Content.ReadAsStringAsync(cancellationToken);

                if (response.IsSuccessStatusCode) return body;

                lastStatus = (int)response.StatusCode;
                lastErrorBody = body;
                if (response.StatusCode != System.Net.HttpStatusCode.NotFound) break;
            }
            catch (HttpRequestException ex)
            {
                lastConnectError = ex;
            }
            catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
            {
                lastConnectError = new HttpRequestException("tiempo de espera agotado", ex);
            }
        }

        if (lastConnectError is not null)
            throw new DomainException("AI_MODELS_UNREACHABLE", $"No se pudo conectar con el proveedor de IA: {lastConnectError.Message}");

        throw new DomainException("AI_MODELS_FAILED",
            $"El proveedor de IA respondió {lastStatus} al listar los modelos: {Truncate(lastErrorBody ?? string.Empty, 300)}");
    }

    private static List<AiModelInfo> ParseModels(string provider, string body)
    {
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object) return [];

        // Formato nativo de Ollama (/api/tags)
        if (root.TryGetProperty("models", out var tags) && tags.ValueKind == JsonValueKind.Array)
            return ParseOllamaTags(tags);

        // Formato OpenAI compatible (/models): Groq, Cerebras, OpenRouter y Ollama (/v1/models)
        if (!root.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array) return [];

        var result = new List<AiModelInfo>();
        foreach (var item in data.EnumerateArray())
        {
            var id = GetString(item, "id");
            if (string.IsNullOrWhiteSpace(id)) continue;
            if (GetBool(item, "active") == false) continue;
            if (!IsChatModel(id)) continue;
            if (!HasOnlyTextOutput(item)) continue;

            var name = GetString(item, "name") ?? id;
            if (!IsChatModel(name)) continue;

            result.Add(new AiModelInfo
            {
                Id = id,
                Name = name,
                Free = IsFree(provider, id, GetPricing(item)),
                ContextLength = GetLong(item, "context_length") ?? GetLong(item, "context_window")
            });
        }

        return result;
    }

    private static List<AiModelInfo> ParseOllamaTags(JsonElement tags)
    {
        var result = new List<AiModelInfo>();
        foreach (var item in tags.EnumerateArray())
        {
            var id = GetString(item, "name") ?? GetString(item, "model");
            if (string.IsNullOrWhiteSpace(id) || !IsChatModel(id)) continue;

            result.Add(new AiModelInfo
            {
                Id = id,
                Name = id,
                Free = true,
                ContextLength = GetLong(item, "context_length")
            });
        }

        return result;
    }

    /// <summary>
    /// OpenRouter marca los gratuitos con sufijo ":free" o precio de entrada 0.
    /// Groq, Cerebras y Ollama ofrecen todo su catálogo en el plan gratuito (con límites de tasa).
    /// </summary>
    private static bool IsFree(string provider, string id, string? pricingPrompt)
    {
        if (provider != "openrouter") return true;
        if (id.EndsWith(":free", StringComparison.OrdinalIgnoreCase)) return true;
        return decimal.TryParse(pricingPrompt, NumberStyles.Float, CultureInfo.InvariantCulture, out var price) && price == 0m;
    }

    private static bool IsChatModel(string idOrName) =>
        !NonChatTokens.Any(token => idOrName.Contains(token, StringComparison.OrdinalIgnoreCase));

    /// <summary>Un modelo de chat genera texto como única salida (descarta transcripción, voz, imagen o música).</summary>
    private static bool HasOnlyTextOutput(JsonElement item)
    {
        // Groq lo informa en la raíz; OpenRouter dentro de "architecture".
        var outputs = GetArray(item, "output_modalities");
        if (outputs is null &&
            item.TryGetProperty("architecture", out var arch) &&
            arch.ValueKind == JsonValueKind.Object)
        {
            outputs = GetArray(arch, "output_modalities");
        }

        if (outputs is null) return true;   // proveedor sin metadata (Cerebras, Ollama)
        if (outputs.Count == 0) return true;
        return outputs.Count == 1 && outputs[0] == "text";
    }

    private static List<string>? GetArray(JsonElement element, string property)
    {
        if (element.ValueKind != JsonValueKind.Object ||
            !element.TryGetProperty(property, out var value) ||
            value.ValueKind != JsonValueKind.Array)
            return null;

        var items = new List<string>();
        foreach (var item in value.EnumerateArray())
            if (item.ValueKind == JsonValueKind.String)
                items.Add(item.GetString() ?? string.Empty);
        return items;
    }

    private static bool? GetBool(JsonElement element, string property) =>
        element.ValueKind == JsonValueKind.Object &&
        element.TryGetProperty(property, out var value) &&
        value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? value.GetBoolean()
            : null;

    private static string? GetPricing(JsonElement item)
    {
        if (!item.TryGetProperty("pricing", out var pricing) || pricing.ValueKind != JsonValueKind.Object) return null;
        return GetString(pricing, "prompt");
    }

    private static string? GetString(JsonElement element, string property) =>
        element.ValueKind == JsonValueKind.Object &&
        element.TryGetProperty(property, out var value) &&
        value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static long? GetLong(JsonElement element, string property)
    {
        if (element.ValueKind != JsonValueKind.Object || !element.TryGetProperty(property, out var value)) return null;
        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetInt64(out var number) => number,
            JsonValueKind.String when long.TryParse(value.GetString(), out var number) => number,
            _ => null
        };
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength] + "...";
}
