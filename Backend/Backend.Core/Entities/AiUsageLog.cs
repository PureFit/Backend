namespace Backend.Core.Entities;

/// <summary>
/// Anonymous telemetry log for AI calls. Contains no PII — no names, emails,
/// exercise details. UserId is a Guid used only for per-user rate limiting.
/// </summary>
public class AiUsageLog
{
    public Guid Id { get; set; }

    /// <summary>"exercise_eval" | "workout_load" | "recovery"</summary>
    public string RequestType { get; set; } = null!;

    /// <summary>Anonymized — only stored to enforce per-user daily limits.</summary>
    public Guid UserId { get; set; }

    public string Model { get; set; } = null!;
    public int PromptTokens { get; set; }
    public int CompletionTokens { get; set; }
    public decimal EstimatedCostUsd { get; set; }
    public bool Success { get; set; }
    public bool FromCache { get; set; }
    public int DurationMs { get; set; }
    public DateTime CreatedAt { get; set; }
}
