using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WarmupPlatform.InstanceManager;
using WarmupPlatform.Shared;

namespace WarmupPlatform.DialogEngine;

public static class DependencyInjection
{
    public static IServiceCollection AddDialogEngine(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.Configure<GeminiOptions>(configuration.GetSection("Gemini"));

        var options = configuration.GetSection("Gemini").Get<GeminiOptions>() ?? new GeminiOptions();
        var useStub = environment.IsDevelopment() && string.IsNullOrWhiteSpace(options.ApiKey);

        if (useStub)
        {
            services.AddSingleton<IGeminiClient, DevelopmentGeminiClient>();
        }
        else
        {
            if (string.IsNullOrWhiteSpace(options.ApiKey))
            {
                throw new InvalidOperationException("Gemini:ApiKey is required outside development fallback mode.");
            }

            services.AddHttpClient<IGeminiClient, GeminiHttpClient>(httpClient =>
            {
                httpClient.BaseAddress = new Uri("https://generativelanguage.googleapis.com/");
            });
        }

        services.AddScoped<DialogEngine>();
        return services;
    }
}

public interface IGeminiClient
{
    Task<string> GenerateTextAsync(string prompt, CancellationToken ct = default);
}

internal sealed class GeminiHttpClient(HttpClient httpClient, IOptions<GeminiOptions> options, ILogger<GeminiHttpClient> logger) : IGeminiClient
{
    public async Task<string> GenerateTextAsync(string prompt, CancellationToken ct = default)
    {
        var settings = options.Value;
        var endpoint = $"v1beta/models/{settings.Model}:generateContent?key={settings.ApiKey}";
        var payload = new
        {
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new[]
                    {
                        new { text = prompt }
                    }
                }
            },
            generationConfig = new
            {
                maxOutputTokens = settings.MaxOutputTokens
            }
        };

        using var response = await httpClient.PostAsJsonAsync(endpoint, payload, ct);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            logger.LogWarning("Gemini request failed with status {StatusCode}: {Body}", response.StatusCode, body);
            throw new ApiException("GEMINI_REQUEST_FAILED", "The Gemini request failed.", response.StatusCode);
        }

        using var document = await response.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: ct)
            ?? throw new ApiException("GEMINI_EMPTY_RESPONSE", "Gemini returned an empty response.");

        var text = document.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();

        return string.IsNullOrWhiteSpace(text) ? "Te respondo después." : text.Trim();
    }
}

internal sealed class DevelopmentGeminiClient(ILogger<DevelopmentGeminiClient> logger) : IGeminiClient
{
    public Task<string> GenerateTextAsync(string prompt, CancellationToken ct = default)
    {
        logger.LogDebug("DEV Gemini stub prompt length: {Length}", prompt.Length);

        var snippets = new[]
        {
            "Dale, suena bien. Contame un poco mas.",
            "Estoy en eso ahora, pero me interesa saber que pensas vos.",
            "Tiene sentido. Yo lo haria con calma para no forzarlo.",
            "Puede ser, aunque prefiero seguir con algo liviano."
        };

        return Task.FromResult(snippets[Random.Shared.Next(snippets.Length)]);
    }
}

public sealed class DialogEngine(WarmupPlatformDbContext dbContext, IGeminiClient geminiClient)
{
    public async Task<string> GenerateReplyAsync(
        SimulationProfile senderProfile,
        SimulationProfile receiverProfile,
        Guid sessionId,
        CancellationToken ct = default)
    {
        var recentMessages = await GetLastNMessages(sessionId, n: 5, ct);
        var shouldChangeTopic = DetectLoop(recentMessages, recentMessages.LastOrDefault()?.SenderId ?? Guid.Empty);

        var builder = new StringBuilder();
        builder.AppendLine(senderProfile.SystemPrompt);
        builder.AppendLine();
        builder.AppendLine($"Perfil del destinatario: nombre={receiverProfile.FullName}, ocupacion={receiverProfile.Occupation}, formalidad={receiverProfile.FormalityLevel}.");
        builder.AppendLine($"Intereses del remitente: {string.Join(", ", JsonDocumentFactory.ToStringArray(senderProfile.Interests))}.");
        builder.AppendLine("Historial reciente:");

        foreach (var message in recentMessages)
        {
            builder.AppendLine($"- {message.SenderId}: {message.Content}");
        }

        if (shouldChangeTopic)
        {
            builder.AppendLine("Cambia el tema de la conversacion abruptamente.");
        }

        builder.AppendLine("Responde en menos de 150 tokens, en tono natural, sin formato Markdown.");

        return await geminiClient.GenerateTextAsync(builder.ToString(), ct);
    }

    public bool DetectLoop(IEnumerable<Message> recentMessages, Guid senderId)
    {
        var senderMessages = recentMessages
            .Where(x => x.SenderId == senderId)
            .OrderByDescending(x => x.SentAt)
            .Take(2)
            .Select(x => x.Content)
            .ToList();

        if (senderMessages.Count < 2)
        {
            return false;
        }

        var first = BuildBigrams(senderMessages[0]);
        var second = BuildBigrams(senderMessages[1]);

        if (first.Count == 0 || second.Count == 0)
        {
            return false;
        }

        var shared = first.Intersect(second).Count();
        var denominator = Math.Max(first.Count, second.Count);
        return denominator > 0 && (shared / (double)denominator) > 0.70;
    }

    public async Task<List<Message>> GetLastNMessages(Guid sessionId, int n, CancellationToken ct = default)
        => await dbContext.Messages
            .AsNoTracking()
            .Where(x => x.SessionId == sessionId)
            .OrderByDescending(x => x.SentAt)
            .Take(n)
            .OrderBy(x => x.SentAt)
            .ToListAsync(ct);

    private static HashSet<string> BuildBigrams(string value)
    {
        var words = value
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => x.Trim().ToLowerInvariant())
            .Where(x => x.Length > 0)
            .ToArray();

        var result = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < words.Length - 1; index++)
        {
            result.Add($"{words[index]} {words[index + 1]}");
        }

        return result;
    }
}
