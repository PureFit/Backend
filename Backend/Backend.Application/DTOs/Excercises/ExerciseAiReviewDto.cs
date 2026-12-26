namespace Backend.Application.DTOs.Excercises;

public class ExerciseAiReviewDto
{
    public Guid ExerciseTypeId { get; set; }
    public string ExerciseName { get; set; } = null!;
    public string MeasureCategory { get; set; } = null!;
    public int? AiDifficulty { get; set; }
    public string? AiMuscleSharesJson { get; set; }
    public int? AiPromptVersion { get; set; }
    public string? AiModel { get; set; }
    public DateTime? AiEvaluatedAt { get; set; }
    public bool AiVerifiedByHuman { get; set; }

    /// <summary>
    /// True when the difficulty is far from the median of similar exercises,
    /// or the top AI muscle doesn't match any catalog primary muscle for the exercise.
    /// </summary>
    public bool IsDisputed { get; set; }
    public string? DisputeReason { get; set; }

    public List<string> CatalogPrimaryMuscles { get; set; } = [];
}
