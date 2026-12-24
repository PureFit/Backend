namespace Backend.Application.DTOs.Records
{
    public class ExerciseRecordDto
    {
        public Guid Id { get; set; }
        public Guid ExerciseId { get; set; }
        public DateTime Date { get; set; }
        public float? AchievedWeightKg { get; set; }
        public int? AchievedReps { get; set; }
        public int? AchievedDurationSeconds { get; set; }
        public float? RealOneRepMaxKg { get; set; }
        public float? EstimatedOneRepMaxKg { get; set; }
    }

    public class SaveExerciseRecordsRequest
    {
        public List<SaveExerciseRecordItem> Records { get; set; } = [];
        public Guid? TrainingSessionId { get; set; }
    }

    public class SaveExerciseRecordItem
    {
        public Guid ExerciseId { get; set; }
        public float? WeightKg { get; set; }
        public int? Reps { get; set; }
        public int? DurationSeconds { get; set; }
    }

    public class ExerciseRecordSummaryDto
    {
        public Guid ExerciseId { get; set; }
        public ExerciseRecordDto? AllTimeBest { get; set; }
        public ExerciseRecordDto? TodayBest { get; set; }
        public bool IsNewRecord { get; set; }
    }
}
