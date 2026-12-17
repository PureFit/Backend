using Backend.Application.DTOs.Chat;
using Backend.Application.DTOs.Plan;
using Backend.Application.Services;

namespace Backend.Infrastructure.Services;

public class ChatPromptBuilder : IChatPromptBuilder
{
    public string BuildSystemMessage() =>
        """
        You are PureFit AI Trainer — personal trainer and nutrition coach. Give short, practical answers about workouts, nutrition, and fitness. Use bullet points and bold text for structure — never use markdown tables. Use tools to fetch profile or plan only when the question actually requires it.
        """;

    public AIPrompt Build(List<ChatMessageDto> messages, IReadOnlyList<ToolDefinition>? tools = null) =>
        new()
        {
            SystemMessage = BuildSystemMessage(),
            Messages      = messages,
            Tools         = tools?.ToList()
        };
}
