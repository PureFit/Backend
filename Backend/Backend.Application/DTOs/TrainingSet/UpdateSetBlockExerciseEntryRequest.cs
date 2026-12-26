namespace Backend.Application.DTOs.TrainingSet;

public class UpdateSetBlockExerciseEntryRequest
{
    public Guid EntryId { get; set; }
    public int? Reps { get; set; }
    public int? DurationSeconds { get; set; }
    public float? DistanceMeters { get; set; }
    public float? WeightKg { get; set; }
    public float? SpeedKmh { get; set; }
    /// <summary>Intensity for DurationOnly cardio: 1=Easy, 2=Medium, 3=Hard.</summary>
    public int? Intensity { get; set; }
    public int? RestAfterCurrentEntrySeconds { get; set; }
    public int? Order { get; set; }
    public List<AddIntervalRequest>? Intervals { get; set; }
}
