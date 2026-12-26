namespace Backend.Application.DTOs.Recovery;

/// <summary>
/// Returned by GET /api/recovery/current.
/// The client uses fatigue + workoutEndedAt + fullRecoveryHours to calculate
/// current fatigue and "time remaining" locally every minute.
/// Formula: fatigueNow = max(0, fatigue - hoursElapsed / fullRecoveryHours * 100)
/// </summary>
public class MuscleRecoveryDto
{
    public string MuscleId { get; set; } = null!;

    /// <summary>Fatigue 0–100 as assigned by AI at the moment the workout ended.</summary>
    public float Fatigue { get; set; }

    /// <summary>UTC ISO-8601 string — when the workout that produced this fatigue ended.</summary>
    public string WorkoutEndedAt { get; set; } = null!;

    /// <summary>Hours to fully recover from 100 % fatigue (48 or 72).</summary>
    public float FullRecoveryHours { get; set; }

    /// <summary>True when AI flagged this result as approximate.</summary>
    public bool AiApproximate { get; set; }

    /// <summary>
    /// "calculating" — recovery AI job still running (previous state shown if exists).
    /// "done" — final.
    /// </summary>
    public string Status { get; set; } = "done";
}
