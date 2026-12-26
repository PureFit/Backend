using Backend.Application.DTOs.Excercises;
using Backend.Application.DTOs.Plan;
using Backend.Application.Services;
using Backend.Core.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Backend.Application.Common;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Backend.Infrastructure.Services;

public class ExerciseAiEvaluatorService : IExerciseAiEvaluator
{
    private const int CurrentPromptVersion = 1;
    private const int BatchSize = 5;
    private const int DelayBetweenBatchesMs = 1000;

    private readonly AppDbContext _db;
    private readonly GeminiClient _ai;
    private readonly GeminiSettings _settings;
    private readonly ILogger<ExerciseAiEvaluatorService> _logger;

    private static readonly JsonSerializerOptions _jsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    public ExerciseAiEvaluatorService(
        AppDbContext db,
        GeminiClient ai,
        IOptions<GeminiSettings> settings,
        ILogger<ExerciseAiEvaluatorService> logger)
    {
        _db = db;
        _ai = ai;
        _settings = settings.Value;
        _logger = logger;
    }

    // ─── Public API ─────────────────────────────────────────────────────────

    public async Task<bool> EvaluateAsync(Guid exerciseTypeId, CancellationToken ct = default)
    {
        var exerciseType = await _db.ExerciseTypes
            .Include(t => t.Exercise)
                .ThenInclude(e => e.ExerciseMuscles)
                    .ThenInclude(em => em.Muscle)
            .Include(t => t.Exercise)
                .ThenInclude(e => e.ExerciseEquipments)
                    .ThenInclude(ee => ee.Equipment)
            .FirstOrDefaultAsync(t => t.Id == exerciseTypeId, ct);

        if (exerciseType is null)
        {
            _logger.LogWarning("ExerciseAiEvaluator: ExerciseType {Id} not found", exerciseTypeId);
            return false;
        }

        var allMuscleIds = await _db.Muscles.Select(m => m.Name).ToListAsync(ct);

        return await EvaluateInternalAsync(exerciseType, allMuscleIds, dryRun: false, ct);
    }

    public async Task PopulateAllAsync(bool forceRefresh = false, bool dryRun = false, CancellationToken ct = default)
    {
        var allMuscleIds = await _db.Muscles.Select(m => m.Name).ToListAsync(ct);

        var query = _db.ExerciseTypes
            .Include(t => t.Exercise)
                .ThenInclude(e => e.ExerciseMuscles)
                    .ThenInclude(em => em.Muscle)
            .Include(t => t.Exercise)
                .ThenInclude(e => e.ExerciseEquipments)
                    .ThenInclude(ee => ee.Equipment)
            .AsQueryable();

        if (!forceRefresh)
            query = query.Where(t => t.AiDifficulty == null);

        var types = await query.OrderBy(t => t.Exercise.Name).ToListAsync(ct);

        _logger.LogInformation(
            "ExerciseAiEvaluator: {Count} exercise types to evaluate (forceRefresh={Force}, dryRun={Dry})",
            types.Count, forceRefresh, dryRun);

        int succeeded = 0, failed = 0;

        for (int i = 0; i < types.Count; i += BatchSize)
        {
            if (ct.IsCancellationRequested) break;

            var batch = types.Skip(i).Take(BatchSize).ToList();

            foreach (var t in batch)
            {
                if (ct.IsCancellationRequested) break;

                var ok = await EvaluateInternalAsync(t, allMuscleIds, dryRun, ct);
                if (ok) succeeded++; else failed++;
            }

            _logger.LogInformation(
                "ExerciseAiEvaluator: batch {B}/{Total} done — ok={Ok} fail={Fail}",
                i / BatchSize + 1, (types.Count - 1) / BatchSize + 1, succeeded, failed);

            if (i + BatchSize < types.Count)
                await Task.Delay(DelayBetweenBatchesMs, ct);
        }

        _logger.LogInformation("ExerciseAiEvaluator: finished — ok={Ok} fail={Fail}", succeeded, failed);
    }

    public async Task<List<ExerciseAiReviewDto>> GetAiReviewAsync(CancellationToken ct = default)
    {
        var types = await _db.ExerciseTypes
            .Include(t => t.Exercise)
                .ThenInclude(e => e.ExerciseMuscles)
                    .ThenInclude(em => em.Muscle)
            .Where(t => t.AiDifficulty != null)
            .OrderBy(t => t.AiDifficulty)
            .ToListAsync(ct);

        // Compute median difficulty to flag outliers
        var difficulties = types.Select(t => t.AiDifficulty!.Value).OrderBy(d => d).ToList();
        var median = difficulties.Count > 0
            ? difficulties[difficulties.Count / 2]
            : 50;

        var result = new List<ExerciseAiReviewDto>(types.Count);

        foreach (var t in types)
        {
            var catalogPrimary = t.Exercise.ExerciseMuscles
                .Where(em => em.Role == MuscleRole.Primary)
                .Select(em => em.Muscle.Name)
                .ToList();

            List<AiMuscleShare>? shares = null;
            try
            {
                if (!string.IsNullOrEmpty(t.AiMuscleSharesJson))
                    shares = JsonSerializer.Deserialize<List<AiMuscleShare>>(t.AiMuscleSharesJson, _jsonOpts);
            }
            catch { /* ignore malformed */ }

            string? disputeReason = null;

            // Flag: difficulty far from median (> 25 points off)
            if (Math.Abs(t.AiDifficulty!.Value - median) > 25 && difficulties.Count >= 5)
                disputeReason = $"Difficulty {t.AiDifficulty} is far from median {median}";

            // Flag: top AI muscle doesn't appear in catalog primary muscles
            if (shares?.Count > 0 && catalogPrimary.Count > 0)
            {
                var topAiMuscle = shares.OrderByDescending(s => s.Share).First().Id;
                if (!catalogPrimary.Any(m => m.Equals(topAiMuscle, StringComparison.OrdinalIgnoreCase)))
                {
                    var conflict = $"Top AI muscle '{topAiMuscle}' not in catalog primaries [{string.Join(", ", catalogPrimary)}]";
                    disputeReason = disputeReason is null ? conflict : disputeReason + "; " + conflict;
                }
            }

            result.Add(new ExerciseAiReviewDto
            {
                ExerciseTypeId = t.Id,
                ExerciseName = t.Exercise.Name,
                MeasureCategory = t.MeasureCategory.ToString(),
                AiDifficulty = t.AiDifficulty,
                AiMuscleSharesJson = t.AiMuscleSharesJson,
                AiPromptVersion = t.AiPromptVersion,
                AiModel = t.AiModel,
                AiEvaluatedAt = t.AiEvaluatedAt,
                AiVerifiedByHuman = t.AiVerifiedByHuman,
                IsDisputed = disputeReason is not null,
                DisputeReason = disputeReason,
                CatalogPrimaryMuscles = catalogPrimary
            });
        }

        return result;
    }

    // ─── Internals ───────────────────────────────────────────────────────────

    private async Task<bool> EvaluateInternalAsync(
        Core.Entities.ExerciseRelated.ExerciseType exerciseType,
        List<string> allMuscleIds,
        bool dryRun,
        CancellationToken ct)
    {
        var prompt = BuildPrompt(exerciseType, allMuscleIds);

        if (dryRun)
        {
            _logger.LogInformation(
                "ExerciseAiEvaluator [DRY-RUN] Would send for '{Name}' ({Category}):\n{Prompt}",
                exerciseType.Exercise.Name, exerciseType.MeasureCategory, prompt.UserMessage);
            return true;
        }

        // Try up to 2 times
        for (int attempt = 1; attempt <= 2; attempt++)
        {
            try
            {
                var response = await _ai.SendAsync(prompt);
                if (string.IsNullOrWhiteSpace(response.Content))
                {
                    _logger.LogWarning("ExerciseAiEvaluator: empty response for '{Name}' attempt {A}", exerciseType.Exercise.Name, attempt);
                    continue;
                }

                var parsed = ParseAndValidate(response.Content, allMuscleIds);
                if (parsed is null)
                {
                    _logger.LogWarning("ExerciseAiEvaluator: invalid response for '{Name}' attempt {A}: {Raw}", exerciseType.Exercise.Name, attempt, response.Content);
                    if (attempt < 2) await Task.Delay(2000, ct);
                    continue;
                }

                // Persist
                var musclesJson = JsonSerializer.Serialize(parsed.Muscles);
                await _db.ExerciseTypes
                    .Where(t => t.Id == exerciseType.Id)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(t => t.AiDifficulty, parsed.Difficulty)
                        .SetProperty(t => t.AiMuscleSharesJson, musclesJson)
                        .SetProperty(t => t.AiPromptVersion, CurrentPromptVersion)
                        .SetProperty(t => t.AiModel, _settings.Model)
                        .SetProperty(t => t.AiEvaluatedAt, DateTime.UtcNow)
                        .SetProperty(t => t.AiVerifiedByHuman, false),
                    ct);

                _logger.LogInformation(
                    "ExerciseAiEvaluator: saved '{Name}' difficulty={D} muscles={M}",
                    exerciseType.Exercise.Name, parsed.Difficulty, parsed.Muscles.Count);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ExerciseAiEvaluator: exception for '{Name}' attempt {A}", exerciseType.Exercise.Name, attempt);
                if (attempt < 2) await Task.Delay(2000, ct);
            }
        }

        _logger.LogError("ExerciseAiEvaluator: NEEDS REVIEW — '{Name}' failed after 2 attempts", exerciseType.Exercise.Name);
        return false;
    }

    private static AIPrompt BuildPrompt(
        Core.Entities.ExerciseRelated.ExerciseType exerciseType,
        List<string> allMuscleIds)
    {
        var exercise = exerciseType.Exercise;

        var measureLabel = exerciseType.MeasureCategory switch
        {
            MeasureCategory.RepsBased     => "повторы",
            MeasureCategory.DistanceBased => "дистанция",
            MeasureCategory.DurationOnly  => "время",
            _                             => exerciseType.MeasureCategory.ToString()
        };

        var equipment = exercise.ExerciseEquipments.Count > 0
            ? string.Join(", ", exercise.ExerciseEquipments.Select(ee => ee.Equipment.Name))
            : "bodyweight";

        var primaryMuscles   = exercise.ExerciseMuscles.Where(em => em.Role == MuscleRole.Primary)  .Select(em => em.Muscle.Name).ToList();
        var secondaryMuscles = exercise.ExerciseMuscles.Where(em => em.Role == MuscleRole.Secondary).Select(em => em.Muscle.Name).ToList();

        var muscleList = string.Join(", ", allMuscleIds);

        var userMessage =
            $"""
            Упражнение: {exercise.Name}
            Тип: {measureLabel}
            Оборудование: {equipment}
            Мышцы по каталогу: основные {string.Join(", ", primaryMuscles)}, помогают {string.Join(", ", secondaryMuscles)}
            Разрешённые названия мышц: {muscleList}
            """;

        return new AIPrompt
        {
            SystemMessage =
                """
                Ты оцениваешь упражнение для фитнес-приложения. Ответ только JSON по схеме.

                difficulty: целое 0–100. Насколько тяжёл один обычный рабочий подход для
                человека среднего уровня. Для кардио подход = 10 минут в среднем темпе.
                Держись шкалы: растяжка груди 5, ходьба 12, подъём корпуса 35, гребля 55,
                жим лёжа 70, приседания со штангой 85, становая тяга 95.

                muscles: доли работающих мышц, целые числа, сумма 100.
                Только названия из списка. Мышцы с долей меньше 5 не указывай.

                Схема ответа: {"difficulty": 70, "muscles": [{"id": "...", "share": 60}]}
                """,
            UserMessage = userMessage,
            RequireJsonResponse = true
        };
    }

    private static AiEvalResult? ParseAndValidate(string raw, List<string> allowedMuscleIds)
    {
        try
        {
            // Strip possible markdown fences
            var json = raw.Trim();
            if (json.StartsWith("```")) json = json[(json.IndexOf('\n') + 1)..];
            if (json.EndsWith("```")) json = json[..json.LastIndexOf("```")];
            json = json.Trim();

            var doc = JsonSerializer.Deserialize<AiEvalResult>(json, _jsonOpts);
            if (doc is null) return null;

            // Validate difficulty
            if (doc.Difficulty < 0 || doc.Difficulty > 100) return null;

            // Validate muscle IDs
            if (doc.Muscles is null || doc.Muscles.Count == 0) return null;
            var allowed = new HashSet<string>(allowedMuscleIds, StringComparer.OrdinalIgnoreCase);
            doc.Muscles = doc.Muscles.Where(m => allowed.Contains(m.Id) && m.Share >= 5).ToList();
            if (doc.Muscles.Count == 0) return null;

            // Validate sum 97–103
            var sum = doc.Muscles.Sum(m => m.Share);
            if (sum < 97 || sum > 103) return null;

            // Normalize to exactly 100
            if (sum != 100)
            {
                var diff = 100 - sum;
                var biggest = doc.Muscles.OrderByDescending(m => m.Share).First();
                biggest.Share += diff;
            }

            return doc;
        }
        catch
        {
            return null;
        }
    }

    // ─── Internal DTOs ───────────────────────────────────────────────────────

    private class AiEvalResult
    {
        [JsonPropertyName("difficulty")]
        public int Difficulty { get; set; }

        [JsonPropertyName("muscles")]
        public List<AiMuscleShare> Muscles { get; set; } = [];
    }
}

public class AiMuscleShare
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = null!;

    [JsonPropertyName("share")]
    public int Share { get; set; }
}
