using Backend.Core.Entities.ExerciseRelated;

namespace Backend.Core.Entities.TrainingRelated
{
    public class UserExerciseRecord
    {
        public Guid Id { get; set; }

        public Guid UserInfoId { get; set; }
        public UserInfo UserInfo { get; set; } = null!;

        public Guid ExerciseId { get; set; }
        public Exercise Exercise { get; set; } = null!;

        public DateTime Date { get; set; }

        public float? AchievedWeightKg { get; set; }
        public int? AchievedReps { get; set; }
        public int? AchievedDurationSeconds { get; set; }

        /// <summary>Only set when reps == 1 (true 1RM lift)</summary>
        public float? RealOneRepMaxKg { get; set; }

        /// <summary>Epley formula: weight × (1 + reps / 30)</summary>
        public float? EstimatedOneRepMaxKg { get; set; }

        public Guid? TrainingSessionId { get; set; }
        public TrainingSession? TrainingSession { get; set; }
    }
}
