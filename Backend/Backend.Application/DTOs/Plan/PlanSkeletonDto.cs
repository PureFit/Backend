namespace Backend.Application.DTOs.Plan;

/// <summary>
/// Скелет плана — структура с параметрами тренировок, но без конкретных упражнений.
/// Gemini возвращает это на первом этапе генерации.
/// </summary>
public class PlanSkeletonDto
{
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public List<SkeletonWeekDto> Weeks { get; set; } = [];
}

public class SkeletonWeekDto
{
    public int WeekNumber { get; set; }
    public string Alias { get; set; } = "";
    public string Description { get; set; } = null!;
    public int LoadPercent { get; set; } = 50;
    public List<SkeletonTrainingDto> Trainings { get; set; } = [];
}

public class SkeletonTrainingDto
{
    public int TrainingNumber { get; set; }
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public int EstimatedDurationMinutes { get; set; }
    public List<SkeletonBlockDto> Blocks { get; set; } = [];
}

public class SkeletonBlockDto
{
    public int Order { get; set; }
    public string? Name { get; set; }
    public int SetsCount { get; set; }
    public int RestBetweenSetsSeconds { get; set; }
    public int RestAfterBlockSeconds { get; set; }
    public List<ExerciseSlotDto> Slots { get; set; } = [];
}

/// <summary>
/// Слот упражнения: семантическое описание для векторного поиска + параметры выполнения.
/// </summary>
public class ExerciseSlotDto
{
    public int Order { get; set; }

    /// <summary>
    /// Описание для векторного поиска. Формат: "[equipment] [movement] [muscles] [type]"
    /// Пример: "barbell squat muscles: quadriceps glutes equipment: barbell compound"
    /// </summary>
    public string SlotDescription { get; set; } = null!;

    public int? Reps { get; set; }
    public int? DurationSeconds { get; set; }
    public float? DistanceMeters { get; set; }
    public float? WeightKg { get; set; }
    public float? SpeedKmh { get; set; }
    public int RestAfterCurrentEntrySeconds { get; set; }
    public List<ExerciseIntervalFullDto> Intervals { get; set; } = [];
    public string? Notes { get; set; }
}
