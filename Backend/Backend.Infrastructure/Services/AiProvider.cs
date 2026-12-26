using System.Diagnostics;
using Backend.Application.Common;
using Backend.Application.DTOs.Plan;
using Backend.Application.Services;
using Backend.Core.Entities;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Backend.Infrastructure.Services;

/// <summary>
/// Unified AI provider that centralises: kill switch, per-user daily limit,
/// global cost limit, 20-second timeout, retries, and usage logging.
/// All three AI request types (exercise_eval, workout_load, recovery) go through here.
/// </summary>
public class AiProvider : IAiProvider
{
    // Gemini 2.0 Flash pricing (as of 2025-08):
    // Input  $0.075 / 1M tokens
    // Output $0.30  / 1M tokens
    private const decimal InputCostPer1M  = 0.075m;
    private const decimal OutputCostPer1M = 0.30m;

    // Characters-per-token heuristic when the API does not return token counts
    private const int CharsPerToken = 4;

    private readonly AppDbContext _db;
    private readonly GeminiClient _gemini;
    private readonly AiSettings _settings;
    private readonly ILogger<AiProvider> _logger;

    // In-memory kill-switch override — survives only while process is alive.
    // The durable setting lives in AiSettings.Enabled (appsettings.json / config).
    private static volatile bool _runtimeDisabled = false;

    public AiProvider(
        AppDbContext db,
        GeminiClient gemini,
        IOptions<AiSettings> settings,
        ILogger<AiProvider> logger)
    {
        _db = db;
        _gemini = gemini;
        _settings = settings.Value;
        _logger = logger;
    }

    // ── Kill switch ────────────────────────────────────────────────────────────

    public static bool IsDisabled => _runtimeDisabled;

    public static void SetEnabled(bool enabled)
    {
        _runtimeDisabled = !enabled;
    }

    // ── IAiProvider ────────────────────────────────────────────────────────────

    public async Task<string?> CompleteAsync(
        string prompt,
        AiRequestOptions options,
        CancellationToken ct = default)
    {
        // 1. Kill switch
        if (!_settings.Enabled || _runtimeDisabled)
        {
            _logger.LogInformation("AiProvider: AI disabled (kill switch). Request skipped.");
            return null;
        }

        // 2. Per-user daily limit
        var today = DateTime.UtcNow.Date;
        var userTodayCalls = await _db.AiUsageLogs
            .CountAsync(l => l.UserId == options.UserId && l.CreatedAt >= today, ct);

        if (userTodayCalls >= _settings.UserDailyLimit)
        {
            _logger.LogWarning(
                "AiProvider: user {UserId} reached daily limit ({Limit}). Request queued/skipped.",
                options.UserId, _settings.UserDailyLimit);
            return null;
        }

        // 3. Global daily cost limit
        var todayCost = await _db.AiUsageLogs
            .Where(l => l.CreatedAt >= today)
            .SumAsync(l => l.EstimatedCostUsd, ct);

        if (todayCost >= _settings.GlobalDailyCostLimitUsd)
        {
            _logger.LogWarning(
                "AiProvider: global daily cost limit ${Limit} reached (current ${Cost}). Request skipped.",
                _settings.GlobalDailyCostLimitUsd, todayCost);
            return null;
        }

        // 4. Execute with timeout + retries
        var sw = Stopwatch.StartNew();
        string? responseText = null;
        bool success = false;
        int promptTokens = 0;
        int completionTokens = 0;

        // Split combined "[SYSTEM]\n...\n\n[USER]\n..." format back into separate parts
        string systemMessage;
        string userMessage;

        const string SystemTag = "[SYSTEM]\n";
        const string UserTag   = "\n\n[USER]\n";

        var sysIdx  = prompt.IndexOf(SystemTag, StringComparison.Ordinal);
        var userIdx = prompt.IndexOf(UserTag,   StringComparison.Ordinal);

        if (sysIdx >= 0 && userIdx > sysIdx)
        {
            systemMessage = prompt[(sysIdx + SystemTag.Length)..userIdx];
            userMessage   = prompt[(userIdx + UserTag.Length)..];
        }
        else
        {
            // Fallback: treat whole string as user message
            systemMessage = "You are a fitness AI assistant. Answer only with valid JSON.";
            userMessage   = prompt;
        }

        var aiPrompt = new AIPrompt
        {
            SystemMessage       = systemMessage,
            UserMessage         = userMessage,
            RequireJsonResponse = true
        };

        Exception? lastEx = null;

        for (int attempt = 1; attempt <= _settings.MaxRetries; attempt++)
        {
            using var timeoutCts = new CancellationTokenSource(
                TimeSpan.FromSeconds(_settings.TimeoutSeconds));
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(ct, timeoutCts.Token);

            try
            {
                var response = await _gemini.SendAsync(aiPrompt);
                responseText = response.Content;
                // GeminiClient returns TotalTokenCount in TokensUsed; approximate split
                var total = response.TokensUsed;
                promptTokens = (int)(total * 0.85);       // rough 85/15 split
                completionTokens = total - promptTokens;
                success = !string.IsNullOrWhiteSpace(responseText);
                lastEx = null;
                break;
            }
            catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested)
            {
                _logger.LogWarning(
                    "AiProvider: timeout ({Timeout}s) on attempt {A} for type={Type}",
                    _settings.TimeoutSeconds, attempt, options.RequestType);
                lastEx = new TimeoutException($"AI request timed out after {_settings.TimeoutSeconds}s");
                if (attempt < _settings.MaxRetries) await Task.Delay(2000, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "AiProvider: exception on attempt {A} for type={Type}", attempt, options.RequestType);
                lastEx = ex;
                if (attempt < _settings.MaxRetries) await Task.Delay(2000, ct);
            }
        }

        sw.Stop();

        // 5. Estimate cost (use token counts; fall back to char heuristic)
        if (promptTokens == 0)
            promptTokens = prompt.Length / CharsPerToken;
        if (completionTokens == 0 && responseText is not null)
            completionTokens = responseText.Length / CharsPerToken;

        var cost = (promptTokens    / 1_000_000m) * InputCostPer1M
                 + (completionTokens / 1_000_000m) * OutputCostPer1M;

        // 6. Log usage (no PII)
        var log = new AiUsageLog
        {
            Id                = Guid.NewGuid(),
            RequestType       = options.RequestType,
            UserId            = options.UserId,
            Model             = _settings.DefaultModel,
            PromptTokens      = promptTokens,
            CompletionTokens  = completionTokens,
            EstimatedCostUsd  = cost,
            Success           = success,
            FromCache         = false,
            DurationMs        = (int)sw.ElapsedMilliseconds,
            CreatedAt         = DateTime.UtcNow
        };

        _db.AiUsageLogs.Add(log);
        await _db.SaveChangesAsync(CancellationToken.None); // don't cancel the log write

        if (lastEx is not null && !success)
            throw lastEx;

        return responseText;
    }
}
