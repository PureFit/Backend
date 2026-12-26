namespace Backend.Core.Entities.TrainingRelated;

public class WorkoutLoadResult
{
    public Guid Id { get; set; }

    public Guid TrainingSetId { get; set; }
    public TrainingSet TrainingSet { get; set; } = null!;

    /// <summary>SHA-256 of normalized workout content (exercises + values + bests + prompt version + model).</summary>
    public string ContentHash { get; set; } = null!;

    /// <summary>True if calculation failed after all retries. When true, other fields except Id/TrainingSetId/CalculatedAt are empty/default.</summary>
    public bool IsFailed { get; set; }

    /// <summary>JSON array of {muscleId, load} objects.</summary>
    public string MuscleMappingJson { get; set; } = "[]";

    /// <summary>Overall workout intensity 0–100.</summary>
    public int Overall { get; set; }

    /// <summary>One-sentence summary up to 90 chars.</summary>
    public string Summary { get; set; } = "";

    /// <summary>True when personal bests were unknown and AI estimated values.</summary>
    public bool Approximate { get; set; }

    public string Model { get; set; } = null!;
    public int PromptVersion { get; set; }

    public DateTime CalculatedAt { get; set; }
}
