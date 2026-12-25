namespace Backend.Application.DTOs.Plan;

public class PlanDto
{
    public Guid Id { get; set; }
    public string Status { get; set; } = null!;
    public string? Name { get; set; }
    public string? Description { get; set; }
    public int WeeksDuration { get; set; }
    public string PlanType { get; set; } = null!;
    public string PlanSubType { get; set; } = null!;
    public List<WeekPlanDto> Weeks { get; set; } = [];
}

public class WeekPlanDto
{
    public Guid Id { get; set; }
    public int WeekNumber { get; set; }
    public string Description { get; set; } = null!;
    public string Alias { get; set; } = "";
    public string StartDate { get; set; } = null!;
    public string EndDate { get; set; } = null!;
    public string WeekStatus { get; set; } = null!;
    public int LoadPercent { get; set; }
    public List<PlanTrainingDto> PlanTrainings { get; set; } = [];
}

/// <summary>
/// Ответ на GET /api/plan/status — богатый статус с данными скелета (если SkeletonReady).
/// </summary>
public class PlanStatusDto
{
    public string Status { get; set; } = null!;
    public string PlanType { get; set; } = null!;
    public string PlanSubType { get; set; } = null!;
    public int SessionsPerWeek { get; set; }
    public int SessionDurationMinutes { get; set; }
    public int PlanDurationWeeks { get; set; }
    public string? GoalMetadata { get; set; }
    public List<PlanWeekSkeletonDto>? SkeletonWeeks { get; set; }
}

public class PlanWeekSkeletonDto
{
    public int WeekNumber { get; set; }
    public string Alias { get; set; } = "";
    public string Description { get; set; } = null!;
    public int LoadPercent { get; set; }
    public string StartDate { get; set; } = null!;
    public string EndDate { get; set; } = null!;
}

public class PlanTrainingDto
{
    public Guid Id { get; set; }
    public int TrainingNumber { get; set; }
    public string Description { get; set; } = null!;
    public string StartPlannedDate { get; set; } = null!;
    public string EndPlannedDate { get; set; } = null!;
    public TrainingSetSummaryDto? TrainingSet { get; set; }
    public bool IsCompleted { get; set; }
    public Guid? CompletedSessionId { get; set; }
}

public class TrainingSetSummaryDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string? ImageUrl { get; set; }
    public int ExerciseCount { get; set; }
}
