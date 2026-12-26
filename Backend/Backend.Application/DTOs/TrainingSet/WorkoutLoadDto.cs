namespace Backend.Application.DTOs.TrainingSet;

/// <summary>
/// Returned by GET /api/workout-load/{workoutId}.
/// status: "calculating" | "done" | "failed" | "not_found"
/// </summary>
public class WorkoutLoadDto
{
    public string Status { get; set; } = "calculating";
    public int? Overall { get; set; }
    public List<MuscleLoadItem> Muscles { get; set; } = [];
    public string? Summary { get; set; }
    public bool Approximate { get; set; }
    public DateTime? CalculatedAt { get; set; }

    /// <summary>
    /// When false the AI kill switch is active. Android should show
    /// "Нагрузка пока не считается" instead of a loading spinner.
    /// </summary>
    public bool AiEnabled { get; set; } = true;
}

public class MuscleLoadItem
{
    /// <summary>Canonical muscle ID, e.g. "pectoralis_major_sternal_head".</summary>
    public string Id { get; set; } = null!;
    public int Load { get; set; }
}
