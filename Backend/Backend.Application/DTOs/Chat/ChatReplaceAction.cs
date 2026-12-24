namespace Backend.Application.DTOs.Chat;

/// <summary>
/// Structured exercise replacement action emitted by the AI trainer.
/// Parsed from &lt;action&gt;...&lt;/action&gt; JSON block in AI response.
/// </summary>
public class ChatReplaceAction
{
    public Guid FromEntryId { get; set; }
    public Guid FromExerciseId { get; set; }
    public string FromName { get; set; } = null!;

    public Guid ToExerciseId { get; set; }
    public Guid ToExerciseTypeId { get; set; }
    public string ToName { get; set; } = null!;
    public string? ToGifUrl { get; set; }

    public Guid SetId { get; set; }
    public Guid BlockId { get; set; }

    public int SetsCount { get; set; }
    public int Reps { get; set; }
    public float? WeightKg { get; set; }
    public string? WeightNote { get; set; }
    public string? WeightReasoning { get; set; }
}
