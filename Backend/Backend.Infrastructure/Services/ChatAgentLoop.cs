using Backend.Application.DTOs.Chat;
using Backend.Application.Services;
using Microsoft.Extensions.Logging;

namespace Backend.Infrastructure.Services;

public class ChatAgentLoop : IChatAgentLoop
{
    private readonly IAIService _aiService;
    private readonly IChatPromptBuilder _promptBuilder;
    private readonly IChatToolExecutor _toolExecutor;
    private readonly ILogger<ChatAgentLoop> _logger;

    public ChatAgentLoop(
        IAIService aiService,
        IChatPromptBuilder promptBuilder,
        IChatToolExecutor toolExecutor,
        ILogger<ChatAgentLoop> logger)
    {
        _aiService      = aiService;
        _promptBuilder  = promptBuilder;
        _toolExecutor   = toolExecutor;
        _logger         = logger;
    }

    private const int MaxIterations = 8;

    public async Task<AgentLoopResult> RunAsync(
        List<ChatMessageDto> messages,
        IReadOnlyList<ToolDefinition> tools,
        Guid userId)
    {
        int totalTokens = 0;
        int iteration   = 0;
        AIResponse response;

        _logger.LogInformation("[CHAT] user={UserId} history={Count} msgs", userId, messages.Count);

        while (true)
        {
            iteration++;
            var prompt  = _promptBuilder.Build(messages, tools);
            response    = await _aiService.ChatAsync(prompt);
            totalTokens += response.TokensUsed;

            if (!response.HasToolCalls)
            {
                _logger.LogInformation("[CHAT] iter={Iter} → no tool calls, returning answer. tokens={Tokens}", iteration, totalTokens);
                break;
            }

            if (iteration >= MaxIterations)
            {
                _logger.LogWarning("[CHAT] iter={Iter} → max iterations reached, forcing stop", iteration);
                // Force a final answer without tools
                messages.Add(new ChatMessageDto { Role = "assistant", ToolCalls = response.ToolCalls });
                messages.Add(new ChatMessageDto { Role = "user", Content = "Enough tool calls. Summarize what you found and answer directly without calling any more tools." });
                var finalPrompt = _promptBuilder.Build(messages, []);
                response = await _aiService.ChatAsync(finalPrompt);
                totalTokens += response.TokensUsed;
                break;
            }

            var toolNames = string.Join(", ", response.ToolCalls!.Select(c => c.Name));
            _logger.LogInformation("[CHAT] iter={Iter} → tool calls: [{Tools}]", iteration, toolNames);

            messages.Add(new ChatMessageDto
            {
                Role      = "assistant",
                ToolCalls = response.ToolCalls
            });

            foreach (var call in response.ToolCalls!)
            {
                var result = await _toolExecutor.ExecuteAsync(call.Name, call.ArgumentsJson, userId);
                _logger.LogInformation("[CHAT] tool={Tool} result_len={Len}", call.Name, result.Length);
                messages.Add(new ChatMessageDto
                {
                    Role       = "tool",
                    ToolCallId = call.Id,
                    Content    = result
                });
            }
        }

        return new AgentLoopResult(response.Content!, totalTokens);
    }
}
