namespace Backend.Application.Common;

/// <summary>
/// Full-recovery hours per muscle group.
/// legs+glutes = 72 h, everything else = 48 h.
/// Can be extended with per-muscle overrides.
/// </summary>
public static class RecoveryConfig
{
    public const float DefaultRecoveryHours = 48f;
    public const float LegsGlutesRecoveryHours = 72f;

    /// <summary>Muscles that belong to the legs/glutes group and need 72 h.</summary>
    private static readonly HashSet<string> LegsGlutesMuscles = new(StringComparer.OrdinalIgnoreCase)
    {
        "quads", "hamstrings", "glutes", "calves", "adductors", "abductors", "shins"
    };

    /// <summary>Returns full recovery hours for the given muscle id.</summary>
    public static float GetFullRecoveryHours(string muscleId) =>
        LegsGlutesMuscles.Contains(muscleId) ? LegsGlutesRecoveryHours : DefaultRecoveryHours;

    /// <summary>
    /// Time-based linear decay: fatigue_now = max(0, fatigue - hoursElapsed / fullRecoveryHours * 100).
    /// </summary>
    public static float ApplyDecay(float fatigue, DateTime workoutEndedAt, float fullRecoveryHours, DateTime atTime)
    {
        var hoursElapsed = (float)(atTime - workoutEndedAt).TotalHours;
        var decayed = fatigue - hoursElapsed / fullRecoveryHours * 100f;
        return Math.Max(0f, decayed);
    }
}
