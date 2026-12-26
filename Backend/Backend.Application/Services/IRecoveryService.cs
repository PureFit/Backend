using Backend.Application.DTOs.Recovery;

namespace Backend.Application.Services;

public interface IRecoveryService
{
    /// <summary>
    /// Triggers background AI call to calculate fatigue after a completed workout session.
    /// Non-blocking: fires and forgets in a new DI scope.
    /// Waits up to 60 s for a "feeling" answer; proceeds without it if not provided in time.
    /// </summary>
    Task TriggerAfterWorkoutAsync(Guid sessionId, Guid userId, string? feeling);

    /// <summary>
    /// Runs the actual AI calculation. Called from background scope.
    /// </summary>
    Task RunCalculationJobAsync(Guid sessionId, Guid userId, string? feeling);

    /// <summary>
    /// Returns the current recovery state for each muscle, with time-decay applied
    /// to show fatigue_now. Status = "calculating" if a job is still running.
    /// </summary>
    Task<List<MuscleRecoveryDto>> GetCurrentRecoveryAsync(Guid userId);

    /// <summary>
    /// Returns fatigueBefore for each muscle at the given moment in time
    /// (applies decay from last stored state).
    /// </summary>
    Task<Dictionary<string, float>> GetFatigueBeforeAsync(Guid userId, DateTime atTime);

    /// <summary>
    /// Recalculates recovery for the user starting from fromDate (max 7 days back).
    /// Runs in background.
    /// </summary>
    Task RecalculateFromDateAsync(Guid userId, DateTime fromDate);
}
