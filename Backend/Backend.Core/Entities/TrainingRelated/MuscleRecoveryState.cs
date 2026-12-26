namespace Backend.Core.Entities.TrainingRelated;

/// <summary>
/// One row per user per muscle. Upserted after each completed workout.
/// The client applies time-decay locally using the formula:
///   fatigueNow = max(0, Fatigue - hoursElapsed / FullRecoveryHours * 100)
/// </summary>
public class MuscleRecoveryState
{
    /// <summary>FK → User.Id (the main auth user, NOT UserInfo.Id).</summary>
    public Guid UserId { get; set; }

    /// <summary>Muscle identifier matching SvgMuscleIds (e.g. "chest", "quads").</summary>
    public string MuscleId { get; set; } = null!;

    /// <summary>Fatigue 0–100 as assigned by AI at the moment the workout ended.</summary>
    public float Fatigue { get; set; }

    /// <summary>UTC time when the workout that produced this state ended.</summary>
    public DateTime WorkoutEndedAt { get; set; }

    /// <summary>Hours for this muscle to recover from 100 % fatigue to 0 %.</summary>
    public float FullRecoveryHours { get; set; }

    /// <summary>True when AI flagged the result as approximate (personal bests unknown).</summary>
    public bool AiApproximate { get; set; }

    /// <summary>When this row was last written (for diagnostics).</summary>
    public DateTime CalculatedAt { get; set; }
}
