namespace Backend.Application.DTOs.Records;

public class TopExerciseRecordDto
{
    public Guid ExerciseId { get; set; }
    public string ExerciseName { get; set; } = "";
    public string? ExerciseNameRu { get; set; }
    public float BestWeightKg { get; set; }
    public int? BestReps { get; set; }
}
