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
}

public class MuscleLoadItem
{
    public string Id { get; set; } = null!;
    public int Load { get; set; }
}
