using Backend.Application.DTOs.Excercises;
using Backend.Application.Repositories;
using Backend.Application.Services;
using Backend.Core.Entities.TrainingRelated;
using Backend.Core.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Backend.Infrastructure.Services;

public class ChatToolExecutor : IChatToolExecutor
{
    private readonly IProfileService _profileService;
    private readonly IPlanService _planService;
    private readonly ITrainingSetService _trainingSetService;
    private readonly IExerciseService _exerciseService;
    private readonly IExerciseRecordService _exerciseRecordService;
    private readonly IExerciseRepository _exerciseRepository;
    private readonly IEmbeddingClient _embeddingClient;
    private readonly AppDbContext _db;

    public ChatToolExecutor(
        IProfileService profileService,
        IPlanService planService,
        ITrainingSetService trainingSetService,
        IExerciseService exerciseService,
        IExerciseRecordService exerciseRecordService,
        IExerciseRepository exerciseRepository,
        IEmbeddingClient embeddingClient,
        AppDbContext db)
    {
        _profileService = profileService;
        _planService = planService;
        _trainingSetService = trainingSetService;
        _exerciseService = exerciseService;
        _exerciseRecordService = exerciseRecordService;
        _exerciseRepository = exerciseRepository;
        _embeddingClient = embeddingClient;
        _db = db;
    }

    public Task<string> ExecuteAsync(string toolName, string argumentsJson, Guid userId) =>
        toolName switch
        {
            "get_user_profile"             => GetUserProfileAsync(userId),
            "get_active_plan"              => GetActivePlanAsync(userId),
            "get_today_workout"            => GetTodayWorkoutAsync(userId),
            "get_muscle_recovery_status"   => GetMuscleRecoveryStatusAsync(userId),
            "search_exercises"             => SearchExercisesAsync(argumentsJson),
            "get_exercise_record"          => GetExerciseRecordAsync(userId, argumentsJson),
            "search_exercises_semantic"    => SearchExercisesSemanticAsync(argumentsJson),
            _                              => Task.FromResult("{\"error\":\"unknown tool\"}")
        };

    // ── existing tools ────────────────────────────────────────────────────────

    private async Task<string> GetUserProfileAsync(Guid userId)
    {
        var result = await _profileService.GetProfileAsync(userId);
        if (!result.Success || result.Data is null)
            return "{\"error\":\"profile not found\"}";

        var p = result.Data;
        var age = CalculateAge(p.DateOfBirth);

        return JsonSerializer.Serialize(new
        {
            sex = p.Sex,
            age_years = age,
            weight_kg = p.WeightKg,
            height_cm = p.HeightCm,
            fitness_level = p.FitnessLevel
        });
    }

    private async Task<string> GetActivePlanAsync(Guid userId)
    {
        var result = await _planService.GetPlanAsync(userId);
        if (!result.Success || result.Data is null)
            return "{\"no_active_plan\":true}";

        var plan = result.Data;
        var currentWeek = plan.Weeks.FirstOrDefault(w => w.WeekStatus == "InProgress")
                       ?? plan.Weeks.FirstOrDefault();

        return JsonSerializer.Serialize(new
        {
            plan_type = plan.PlanType,
            plan_sub_type = plan.PlanSubType,
            weeks_duration = plan.WeeksDuration,
            current_week = currentWeek?.WeekNumber ?? 1,
            upcoming_trainings = currentWeek?.PlanTrainings.Select(t => new
            {
                planned_date = t.StartPlannedDate,
                training_name = t.TrainingSet?.Name,
                is_completed = t.IsCompleted
            })
        });
    }

    // ── new tools ─────────────────────────────────────────────────────────────

    private async Task<string> GetTodayWorkoutAsync(Guid userId)
    {
        var planResult = await _planService.GetPlanAsync(userId);
        if (!planResult.Success || planResult.Data is null)
            return "{\"no_active_plan\":true}";

        var plan = planResult.Data;
        var currentWeek = plan.Weeks.FirstOrDefault(w => w.WeekStatus == "InProgress")
                       ?? plan.Weeks.FirstOrDefault();

        if (currentWeek is null)
            return "{\"no_upcoming_workout\":true}";

        var upcoming = currentWeek.PlanTrainings
            .Where(t => !t.IsCompleted && t.TrainingSet != null)
            .OrderBy(t => t.StartPlannedDate)
            .FirstOrDefault();

        if (upcoming is null)
            return "{\"no_upcoming_workout\":true}";

        var setResult = await _trainingSetService.GetTrainingSetByIdAsync(upcoming.TrainingSet!.Id, userId);
        if (!setResult.Success || setResult.Data is null)
            return "{\"error\":\"training set not found\"}";

        var set = setResult.Data;
        return JsonSerializer.Serialize(new
        {
            plan_training_id = upcoming.Id,
            set_id = set.Id,
            set_name = set.Name,
            planned_date = upcoming.StartPlannedDate,
            blocks = set.SetBlocks.OrderBy(b => b.Order).Select(b => new
            {
                block_id = b.Id,
                sets_count = b.SetsCount,
                rest_between_sets_seconds = b.RestBetweenSetsSeconds,
                entries = b.ExerciseEntries.OrderBy(e => e.Order).Select(e => new
                {
                    entry_id = e.Id,
                    exercise_id = e.ExerciseId,
                    exercise_type_id = e.ExerciseTypeId,
                    exercise_name = e.ExerciseName,
                    reps = e.Reps,
                    weight_kg = e.WeightKg,
                    duration_seconds = e.DurationSeconds
                })
            })
        });
    }

    private async Task<string> GetMuscleRecoveryStatusAsync(Guid userId)
    {
        var userInfo = await _db.UserInfos
            .Include(u => u.WorkloadStats)
            .FirstOrDefaultAsync(u => u.UserId == userId);

        if (userInfo is null)
            return "{\"error\":\"user not found\"}";

        var muscleStats = userInfo.WorkloadStats
            .Where(s => s.Category == WorkloadStatCategory.Muscle)
            .ToList();

        if (muscleStats.Count == 0)
            return "{\"muscles\":[],\"note\":\"No training history yet\"}";

        var muscles = await _db.Muscles.ToListAsync();
        var now = DateTime.UtcNow;

        var items = muscleStats.Select(stat =>
        {
            var muscle = muscles.FirstOrDefault(m =>
                string.Equals(m.Name, stat.Name, StringComparison.OrdinalIgnoreCase));
            var hoursSince = (now - stat.LastUpdatedAt).TotalHours;
            var minHours = muscle?.RecoveryHoursMin ?? 48;
            var maxHours = muscle?.RecoveryHoursMax ?? 72;

            return new
            {
                muscle = stat.Name,
                hours_since_last_trained = Math.Round(hoursSince, 1),
                recovery_min_hours = minHours,
                recovery_max_hours = maxHours,
                is_recovered = hoursSince >= minHours,
                fully_recovered = hoursSince >= maxHours
            };
        }).OrderBy(x => x.hours_since_last_trained);

        return JsonSerializer.Serialize(new { muscles = items });
    }

    private async Task<string> SearchExercisesAsync(string argumentsJson)
    {
        string? keywords = null, bodyPart = null, muscle = null, equipment = null;
        try
        {
            using var doc = JsonDocument.Parse(argumentsJson);
            var root = doc.RootElement;
            if (root.TryGetProperty("keywords",  out var kw)) keywords  = kw.GetString();
            if (root.TryGetProperty("body_part", out var bp)) bodyPart  = bp.GetString();
            if (root.TryGetProperty("muscle",    out var mu)) muscle    = mu.GetString();
            if (root.TryGetProperty("equipment", out var eq)) equipment = eq.GetString();
        }
        catch { }

        var result = await _exerciseService.GetExercisesAsync(new ExerciseFilter
        {
            Keywords  = keywords,
            BodyPart  = bodyPart,
            Muscle    = muscle,
            Equipment = equipment,
            PageSize  = 10
        });

        if (!result.Success || result.Data is null)
            return "{\"exercises\":[]}";

        var exercises = result.Data.Items.Select(e => new
        {
            exercise_id      = e.Id,
            exercise_type_id = e.ExerciseTypes.FirstOrDefault()?.Id,
            name             = e.Name,
            name_ru          = e.NameRu,
            category         = e.Category,
            body_parts       = e.BodyParts,
            primary_muscles  = e.PrimaryMuscles,
            equipment        = e.Equipments.FirstOrDefault(),
            gif_url          = e.GifUrl
        });

        return JsonSerializer.Serialize(new { exercises });
    }

    private async Task<string> GetExerciseRecordAsync(Guid userId, string argumentsJson)
    {
        Guid exerciseId = Guid.Empty;
        try
        {
            using var doc = JsonDocument.Parse(argumentsJson);
            if (doc.RootElement.TryGetProperty("exercise_id", out var idProp))
                Guid.TryParse(idProp.GetString(), out exerciseId);
        }
        catch { }

        if (exerciseId == Guid.Empty)
            return "{\"error\":\"exercise_id required\"}";

        var result = await _exerciseRecordService.GetSummaryAsync(userId, exerciseId);
        if (!result.Success || result.Data is null)
            return "{\"no_record\":true}";

        var s = result.Data;
        return JsonSerializer.Serialize(new
        {
            exercise_id      = s.ExerciseId,
            best_weight_kg   = s.AllTimeBest?.AchievedWeightKg,
            best_reps        = s.AllTimeBest?.AchievedReps,
            estimated_1rm_kg = s.AllTimeBest?.EstimatedOneRepMaxKg,
            real_1rm_kg      = s.AllTimeBest?.RealOneRepMaxKg,
            best_date        = s.AllTimeBest?.Date
        });
    }

    private async Task<string> SearchExercisesSemanticAsync(string argumentsJson)
    {
        string query = "";
        List<string> equipment = [];
        int topN = 3;

        try
        {
            using var doc = JsonDocument.Parse(argumentsJson);
            var root = doc.RootElement;
            if (root.TryGetProperty("query", out var qProp))
                query = qProp.GetString() ?? "";
            if (root.TryGetProperty("equipment", out var eqProp) && eqProp.ValueKind == JsonValueKind.Array)
                equipment = eqProp.EnumerateArray().Select(e => e.GetString() ?? "").Where(e => e.Length > 0).ToList();
            if (root.TryGetProperty("top_n", out var nProp))
                topN = Math.Clamp(nProp.GetInt32(), 1, 5);
        }
        catch { }

        if (string.IsNullOrWhiteSpace(query))
            return "{\"error\":\"query is required\"}";

        float[] vector;
        try
        {
            vector = await _embeddingClient.EmbedAsync(query, EmbeddingTaskType.RetrievalQuery);
        }
        catch (Exception ex)
        {
            return $"{{\"error\":\"embedding failed: {ex.Message}\"}}";
        }

        var briefs = await _exerciseRepository.SearchByEmbeddingAsync(vector, equipment, topN);

        // Enrich with gifUrl, nameRu, exerciseTypeId
        var enriched = new List<object>();
        foreach (var brief in briefs.Take(topN))
        {
            var details = await _exerciseService.GetExerciseByIdAsync(brief.Id);
            var d = details?.Data;
            enriched.Add(new
            {
                exercise_id      = brief.Id,
                exercise_type_id = brief.Types.FirstOrDefault()?.Id,
                name             = brief.Name,
                name_ru          = d?.NameRu,
                gif_url          = d?.GifUrl,
                category         = d?.Category,
                body_parts       = brief.BodyParts,
                primary_muscles  = brief.Muscles,
                equipment        = brief.Equipment
            });
        }

        return JsonSerializer.Serialize(new { exercises = enriched });
    }

    private static int CalculateAge(DateOnly dateOfBirth)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var age = today.Year - dateOfBirth.Year;
        if (dateOfBirth > today.AddYears(-age)) age--;
        return age;
    }
}
