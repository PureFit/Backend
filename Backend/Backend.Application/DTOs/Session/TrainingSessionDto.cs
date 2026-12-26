using Backend.Core.Enums;

namespace Backend.Application.DTOs.Session;

public class TrainingSessionDto
{
    public Guid Id { get; set; }
    public SessionStatus Status { get; set; }
    public DateTime Start { get; set; }
    public DateTime? End { get; set; }
    public int? DurationMinutes { get; set; }
    public Guid TrainingSetId { get; set; }
    public string TrainingSetName { get; set; } = "";
    public Guid? PlanTrainingId { get; set; }
    public int LastStepIndex { get; set; }
}

public class SaveProgressRequest
{
    public int StepIndex { get; set; }
}

public class FinishSessionRequest
{
    /// <summary>
    /// Optional: "как прошло?" answer. Expected values: "легко" | "в самый раз" | "тяжело".
    /// If not provided, the server proceeds without it after 60 s.
    /// </summary>
    public string? Feeling { get; set; }
}

public class StartSessionRequest
{
    public Guid TrainingSetId { get; set; }
    public Guid? PlanTrainingId { get; set; }
}

public class SessionHistoryResponse
{
    public List<TrainingSessionDto> Items { get; set; } = [];
    public int TotalCount { get; set; }
}
