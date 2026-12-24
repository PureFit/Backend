using Backend.Application.Common;
using Backend.Application.DTOs.Chat;
using Backend.Application.Services;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Backend.Infrastructure.Services;

public class AIChatService : IAIChatService
{
    private readonly IChatHistoryCache _historyCache;
    private readonly IUsageLimiterService _usageLimiter;
    private readonly IChatToolProvider _toolProvider;
    private readonly IChatAgentLoop _agentLoop;

    private static readonly Regex ActionBlockRegex =
        new(@"<action>(.*?)</action>", RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex SuggestBlockRegex =
        new(@"<suggest>(.*?)</suggest>", RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly JsonSerializerOptions CaseInsensitive =
        new() { PropertyNameCaseInsensitive = true };

    public AIChatService(
        IChatHistoryCache historyCache,
        IUsageLimiterService usageLimiter,
        IChatToolProvider toolProvider,
        IChatAgentLoop agentLoop)
    {
        _historyCache = historyCache;
        _usageLimiter = usageLimiter;
        _toolProvider = toolProvider;
        _agentLoop    = agentLoop;
    }

    public async Task<BaseResponse<AIChatResponse>> ChatAsync(Guid userId, AIChatRequest request)
    {
        var denied = await _usageLimiter.CheckAsync(userId);
        if (denied.HasValue)
            return BaseResponse<AIChatResponse>.Fail(denied.Value);

        var history  = await _historyCache.GetAsync(userId);
        var tools    = _toolProvider.GetTools();
        var messages = new List<ChatMessageDto>(history)
        {
            new() { Role = "user", Content = request.Message }
        };

        var result = await _agentLoop.RunAsync(messages, tools, userId);

        var finalMessage = StripBlock<ChatReplaceAction> (result.FinalContent, ActionBlockRegex,  out var action);
            finalMessage = StripBlock<ChatSuggestAction>(finalMessage,         SuggestBlockRegex, out var suggestAction);

        await _historyCache.AppendAsync(userId, new ChatMessageDto { Role = "user",      Content = request.Message });
        await _historyCache.AppendAsync(userId, new ChatMessageDto { Role = "assistant", Content = finalMessage });
        await _usageLimiter.RecordAsync(userId, result.TotalTokens);

        return BaseResponse<AIChatResponse>.Ok(new AIChatResponse
        {
            Message       = finalMessage,
            Action        = action,
            SuggestAction = suggestAction
        });
    }

    public Task ClearHistoryAsync(Guid userId) => _historyCache.ClearAsync(userId);

    public Task<UserUsageDto> GetUsageAsync(Guid userId) => _usageLimiter.GetUsageAsync(userId);

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string StripBlock<T>(string text, Regex regex, out T? parsed) where T : class
    {
        var match = regex.Match(text);
        if (!match.Success) { parsed = null; return text; }

        try   { parsed = JsonSerializer.Deserialize<T>(match.Groups[1].Value.Trim(), CaseInsensitive); }
        catch { parsed = null; }

        return regex.Replace(text, "").Trim();
    }
}
