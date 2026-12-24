namespace Backend.Application.DTOs.Chat;

public class AIChatResponse
{
    public string Message { get; set; } = null!;
    public ChatReplaceAction? Action { get; set; }
    public ChatSuggestAction? SuggestAction { get; set; }
}
