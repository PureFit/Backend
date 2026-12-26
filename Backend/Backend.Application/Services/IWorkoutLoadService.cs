using Backend.Application.DTOs.TrainingSet;

namespace Backend.Application.Services;

public interface IWorkoutLoadService
{
    /// <summary>
    /// Triggers AI load calculation for the given workout.
    /// Non-blocking: saves workout immediately, calculation runs in background.
    /// Uses content hash to skip if already calculated.
    /// </summary>
    Task TriggerAsync(Guid workoutId, Guid userId);

    /// <summary>
    /// Runs the actual AI calculation. Called from background (fire-and-forget or Hangfire job).
    /// Public so it can be invoked from background scope.
    /// </summary>
    Task RunCalculationJobAsync(Guid workoutId, Guid userId);

    /// <summary>
    /// Returns the latest result. Throws UnauthorizedAccessException if the workout
    /// does not belong to the requesting user.
    /// </summary>
    Task<WorkoutLoadDto> GetStatusAsync(Guid workoutId, Guid userId);
}
