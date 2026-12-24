namespace Backend.Application.DTOs.Chat;

/// <summary>
/// Exercise recommendation cards emitted by the AI trainer via &lt;suggest&gt;...&lt;/suggest&gt;.
/// </summary>
public class ChatSuggestAction
{
    public List<ExerciseSuggestionItem> Exercises { get; set; } = [];
}

public class ExerciseSuggestionItem
{
    public Guid Id { get; set; }
    public Guid ExerciseTypeId { get; set; }
    public string Name { get; set; } = null!;
    public string? NameRu { get; set; }
    public string? GifUrl { get; set; }
    public string? Category { get; set; }
    public List<string> BodyParts { get; set; } = [];
    public List<string> PrimaryMuscles { get; set; } = [];
    public List<string> Equipments { get; set; } = [];
}
