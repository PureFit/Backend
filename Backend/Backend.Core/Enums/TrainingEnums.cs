namespace Backend.Core.Enums;

public enum PlanStatus
{
    Generating = 0,
    Active = 1,
    Failed = 2,
    Completed = 3,
    Paused = 4,
    Archived = 5,
    SkeletonReady = 6,
    ExercisesReady = 7
}

public enum PlanType
{
    Performance,
    Mix,
    BodyComposition,
    AestheticShaping,
    HealthRehab
}

public enum PlanSubType
{
    // Performance
    Competitions,
    StrengthGain,
    Endurance,
    // Mix
    Custom,
    // BodyComposition
    FatLoss,
    Hypertrophy,
    // AestheticShaping
    BodyPartFocus,
    FullBodyRelief,
    // HealthRehab
    PostureAndBack,
    MobilityFlexibility,
    GFP
}

public enum WeekStatus
{
    Future,
    Active,
    Completed,
    Skipped
}

public enum SetAccessType
{
    Private,
    Public
}

public enum MeasureType
{
    Reps,
    DurationSeconds,
    DistanceMeters
}

public enum WorkloadStatCategory
{
    Muscle,
    BodyPart
}

public enum AchievementType
{
    CreateFirstSet,       // создал первый сет
    CreatePlan,           // создал план
    FinishPlanTraining,   // выполнил N треш с плана
    FinishPlanWeek,       // завершил N недель плана
    MuscleRawVolume       // накопил X объёма по мышце
}

public enum SessionStatus
{
    InProgress,
    Completed,
    Abandoned
}

public enum TrainingType
{
    Push,
    Pull,
    Strength,
    Hypertrophy,
    Cardio,
    Mobility
}

public enum BodyPartFocus
{
    FullBody,
    Chest,
    Back,
    Legs,
    Shoulders,
    Arms,
    Core
}

// RPE (Rate of Perceived Exertion) — субъективная оценка нагрузки от пользователя.
public enum PerceivedExertion
{
    VeryLight = 1,   // разминка, прогулка
    Light = 3,       // легко, можно говорить
    Moderate = 5,    // средне, дыхание учащённое
    Hard = 7,        // тяжело, говорить трудно
    VeryHard = 9,    // почти максимум
    Maximum = 10     // полная выкладка
}
