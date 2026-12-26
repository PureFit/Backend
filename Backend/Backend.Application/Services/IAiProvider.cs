namespace Backend.Application.Services;

public interface IAiProvider
{
    /// <summary>
    /// Sends a prompt to the configured AI provider and returns the text response.
    /// Returns null if the kill switch is active or limits are exceeded.
    /// Throws on failure after retries.
    /// </summary>
    Task<string?> CompleteAsync(string prompt, AiRequestOptions options, CancellationToken ct = default);
}

public record AiRequestOptions(
    string RequestType,  // "exercise_eval" | "workout_load" | "recovery"
    Guid UserId,
    double TemperatureOverride = -1  // -1 means use config default
);
