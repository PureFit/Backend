namespace Backend.Application.DTOs.TrainingSet;

public class ExerciseEntryResponse
{
    public Guid Id { get; set; }
    public Guid ExerciseId { get; set; }
    public string? ExerciseName { get; set; }
    public string? ExerciseImageUrl { get; set; }
    public Guid ExerciseTypeId { get; set; }
    public int Order { get; set; }
    public int? Reps { get; set; }
    public int? DurationSeconds { get; set; }
    public float? DistanceMeters { get; set; }
    public float? WeightKg { get; set; }
    public float? SpeedKmh { get; set; }
    /// <summary>Intensity for DurationOnly cardio: 1=Easy, 2=Medium, 3=Hard.</summary>
    public int? Intensity { get; set; }
    public int RestAfterCurrentEntrySeconds { get; set; }
    public List<ExerciseIntervalResponse> Intervals { get; set; } = [];
}
