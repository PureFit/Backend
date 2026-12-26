using Backend.Application.DTOs.Excercises;
using Backend.Application.Common;

namespace Backend.Application.Services;

public interface IExerciseAiEvaluator
{
    /// <summary>
    /// Evaluates a single ExerciseType and persists the AI fields to DB.
    /// Returns false (and logs) if the AI response was invalid after one retry.
    /// </summary>
    Task<bool> EvaluateAsync(Guid exerciseTypeId, CancellationToken ct = default);

    /// <summary>
    /// Batch-evaluates all exercises without AiDifficulty (or all when forceRefresh).
    /// Processes batchSize items then waits delayBetweenBatchesMs before the next batch.
    /// When dryRun is true, logs what would be sent but writes nothing to DB.
    /// </summary>
    Task PopulateAllAsync(bool forceRefresh = false, bool dryRun = false, CancellationToken ct = default);

    /// <summary>
    /// Returns all evaluated ExerciseTypes sorted by AiDifficulty, with disputed ones flagged.
    /// </summary>
    Task<List<ExerciseAiReviewDto>> GetAiReviewAsync(CancellationToken ct = default);
}
