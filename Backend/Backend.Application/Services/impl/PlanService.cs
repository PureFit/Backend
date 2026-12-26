using System.Text.Json;
using Backend.Application.Common;
using Backend.Application.DTOs.Plan;
using Backend.Application.Repositories;
using Backend.Application.Services;
using Backend.Core.Entities;
using Backend.Core.Entities.TrainingRelated;
using Backend.Core.Enums;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Services.impl;

public class PlanService : IPlanService
{
    private readonly IUserInfoRepository _userInfoRepository;
    private readonly IPlanRepository _planRepository;
    private readonly IPlanGenerator _planGenerator;
    private readonly IPlanScheduler _planScheduler;
    private readonly ICacheService _cacheService;
    private readonly IExerciseRepository _exerciseRepository;
    private readonly IAchievementService _achievementService;
    private readonly IWorkoutLoadService _workoutLoadService;
    private readonly ILogger<PlanService> _logger;

    public PlanService(
        IUserInfoRepository userInfoRepository,
        IPlanRepository planRepository,
        IPlanGenerator planGenerator,
        IPlanScheduler planScheduler,
        ICacheService cacheService,
        IExerciseRepository exerciseRepository,
        IAchievementService achievementService,
        IWorkoutLoadService workoutLoadService,
        ILogger<PlanService> logger)
    {
        _userInfoRepository = userInfoRepository;
        _planRepository = planRepository;
        _planGenerator = planGenerator;
        _planScheduler = planScheduler;
        _cacheService = cacheService;
        _exerciseRepository = exerciseRepository;
        _achievementService = achievementService;
        _workoutLoadService = workoutLoadService;
        _logger = logger;
    }

    public async Task<BaseResponse<bool>> CreatePlanAsync(Guid userId, CreatePlanRequest request)
    {
        var userInfo = await _userInfoRepository.GetByUserIdAsync(userId);
        if (userInfo == null)
            return BaseResponse<bool>.Fail(ErrorEnums.UserNotFound);

        if (userInfo.CurrentPlanId != null)
        {
            var existingStatus = await _planRepository.GetStatusByIdAsync(userInfo.CurrentPlanId.Value);
            if (existingStatus == PlanStatus.Active || existingStatus == PlanStatus.Completed || existingStatus == PlanStatus.Paused)
                return BaseResponse<bool>.Fail(ErrorEnums.PlanAlreadyExists);

            // Generating/Failed/SkeletonReady — зависший или упавший план, чистим и продолжаем
            await _planRepository.DeleteByIdAsync(userInfo.CurrentPlanId.Value);
            userInfo.CurrentPlanId = null;
            await _userInfoRepository.UpdateAsync(userInfo);
        }

        // ── Создаём placeholder сразу, чтобы клиент мог поллить статус ──────────
        if (!Enum.TryParse<PlanType>(request.PlanType, true, out var planTypeEarly))
            planTypeEarly = PlanType.Mix;
        if (!Enum.TryParse<PlanSubType>(request.PlanSubType, true, out var planSubTypeEarly))
            planSubTypeEarly = PlanSubType.Custom;

        var placeholder = new AIPlan
        {
            Id                     = Guid.NewGuid(),
            Status                 = PlanStatus.Generating,
            WeeksDuration          = request.PlanDurationWeeks,
            Name                   = "Generating...",
            Description            = "",
            CreatedAt              = DateTime.UtcNow,
            PlanType               = planTypeEarly,
            PlanSubType            = planSubTypeEarly,
            GoalMetadata           = request.GoalMetadata,
            SessionsPerWeek        = request.SessionsPerWeek,
            SessionDurationMinutes = request.SessionDurationMinutes,
            PlanDurationWeeks      = request.PlanDurationWeeks,
            AvailableEquipment     = request.AvailableEquipment ?? [],
            FreeTextWish           = request.FreeTextWish,
            UserInfoId             = userInfo.Id
        };
        await _planRepository.AddAsync(placeholder);
        userInfo.CurrentPlanId = placeholder.Id;
        await _userInfoRepository.UpdateAsync(userInfo);

        // ── Фаза 1: генерация скелета (Gemini) ───────────────────────────────────
        var generateRequest = MapToGenerateRequest(request, userInfo);
        var skeletonResult = await _planGenerator.GenerateSkeletonAsync(generateRequest);
        if (!skeletonResult.Success || skeletonResult.Data == null)
        {
            placeholder.Status     = PlanStatus.Failed;
            await _planRepository.UpdateAsync(placeholder);
            userInfo.CurrentPlanId = null;
            await _userInfoRepository.UpdateAsync(userInfo);
            return BaseResponse<bool>.Fail(ErrorEnums.PlanGenerationFailed);
        }

        // Сохраняем скелет для клиентского polling и меняем статус
        var today = DateOnly.FromDateTime(DateTime.Today);
        var skeletonWeeks = skeletonResult.Data.Weeks.Select(w => new PlanWeekSkeletonDto
        {
            WeekNumber  = w.WeekNumber,
            Alias       = w.Alias,
            Description = w.Description,
            LoadPercent = w.LoadPercent,
            StartDate   = today.AddDays((w.WeekNumber - 1) * 7).ToString("yyyy-MM-dd"),
            EndDate     = today.AddDays(w.WeekNumber * 7 - 1).ToString("yyyy-MM-dd")
        }).ToList();

        placeholder.SkeletonWeeksJson = JsonSerializer.Serialize(skeletonWeeks);
        placeholder.Status = PlanStatus.SkeletonReady;
        await _planRepository.UpdateAsync(placeholder);

        // ── Фаза 2: резолюция упражнений по эмбеддингам ───────────────────────
        var resolveResult = await _planGenerator.ResolveSkeletonAsync(skeletonResult.Data, request.AvailableEquipment ?? []);
        if (!resolveResult.Success || resolveResult.Data == null)
        {
            placeholder.Status     = PlanStatus.Failed;
            await _planRepository.UpdateAsync(placeholder);
            userInfo.CurrentPlanId = null;
            await _userInfoRepository.UpdateAsync(userInfo);
            return BaseResponse<bool>.Fail(ErrorEnums.PlanGenerationFailed);
        }

        // Упражнения подобраны — сообщаем клиенту, финальная сборка ещё идёт
        placeholder.Status = PlanStatus.ExercisesReady;
        await _planRepository.UpdateAsync(placeholder);

        var scheduled = await _planScheduler.ScheduleAsync(resolveResult.Data, userId, request.SessionDurationMinutes);

        var briefs = await _cacheService.GetAsync<List<ExerciseBrief>>(CacheKeys.ExercisesBrief)
            ?? await _exerciseRepository.GetExercisesBriefAsync();
        _logger.LogInformation("ExerciseBriefs loaded: {Count}", briefs.Count);
        var exerciseTypeMap = briefs.ToDictionary(b => b.Id, b => b.Types);

        var plan = MapToAIPlan(scheduled, request, userInfo, exerciseTypeMap);

        // Assign aliases from skeleton
        var aliasMap = skeletonResult.Data.Weeks.ToDictionary(w => w.WeekNumber, w => w.Alias);
        foreach (var weekPlan in plan.WeekPlans)
        {
            if (aliasMap.TryGetValue(weekPlan.NumberInPlan, out var alias))
                weekPlan.Alias = alias;
        }

        var totalEntries = plan.WeekPlans.SelectMany(w => w.PlanTrainings)
            .SelectMany(t => t.TrainingSet.SetBlocks)
            .SelectMany(b => b.ExerciseEntries).Count();
        _logger.LogInformation("Plan mapped: {Weeks} weeks, {Entries} exercise entries total", plan.WeekPlans.Count, totalEntries);

        // Сохраняем полный план, переключаем CurrentPlanId, удаляем placeholder
        await _planRepository.AddAsync(plan);

        var firstWeek = plan.WeekPlans.OrderBy(w => w.NumberInPlan).FirstOrDefault();
        if (firstWeek != null)
        {
            plan.CurrentWeekId = firstWeek.Id;
            await _planRepository.UpdateAsync(plan);
        }

        userInfo.CurrentPlanId = plan.Id;
        await _userInfoRepository.UpdateAsync(userInfo);
        await _planRepository.DeleteByIdAsync(placeholder.Id);

        await _achievementService.CheckAndGrantAsync(userId, AchievementType.CreatePlan);

        // Trigger AI load calculation for all AI-generated training sets (batch, fire-and-forget).
        var allSets = plan.WeekPlans
            .SelectMany(w => w.PlanTrainings)
            .Select(t => t.TrainingSet)
            .Where(ts => ts != null)
            .ToList();

        foreach (var ts in allSets)
            await _workoutLoadService.TriggerAsync(ts.Id, userId);

        return BaseResponse<bool>.Ok(true);
    }

    public async Task<BaseResponse<PlanDto>> GetPlanAsync(Guid userId)
    {
        var userInfo = await _userInfoRepository.GetByUserIdAsync(userId);
        if (userInfo == null)
            return BaseResponse<PlanDto>.Fail(ErrorEnums.UserNotFound);

        if (userInfo.CurrentPlanId == null)
            return BaseResponse<PlanDto>.Fail(ErrorEnums.PlanNotFound);

        var plan = await _planRepository.GetByIdWithDetailsAsync(userInfo.CurrentPlanId.Value);
        if (plan == null)
            return BaseResponse<PlanDto>.Fail(ErrorEnums.PlanNotFound);

        return BaseResponse<PlanDto>.Ok(MapToPlanDto(plan));
    }

    public async Task<BaseResponse<bool>> DeletePlanAsync(Guid userId)
    {
        var userInfo = await _userInfoRepository.GetByUserIdAsync(userId);
        if (userInfo == null)
            return BaseResponse<bool>.Fail(ErrorEnums.UserNotFound);

        if (userInfo.CurrentPlanId == null)
            return BaseResponse<bool>.Fail(ErrorEnums.PlanNotFound);

        var planId = userInfo.CurrentPlanId.Value;

        userInfo.CurrentPlanId = null;
        await _userInfoRepository.UpdateAsync(userInfo);
        await _planRepository.DeleteByIdAsync(planId);

        return BaseResponse<bool>.Ok(true);
    }

    public async Task<BaseResponse<bool>> RescheduleTrainingAsync(Guid userId, Guid trainingId, DateTime newStartDate)
    {
        var userInfo = await _userInfoRepository.GetByUserIdAsync(userId);
        if (userInfo == null) return BaseResponse<bool>.Fail(ErrorEnums.UserNotFound);
        if (userInfo.CurrentPlanId == null) return BaseResponse<bool>.Fail(ErrorEnums.PlanNotFound);

        var plan = await _planRepository.GetByIdWithDetailsAsync(userInfo.CurrentPlanId.Value);
        if (plan == null) return BaseResponse<bool>.Fail(ErrorEnums.PlanNotFound);

        var training = plan.WeekPlans
            .SelectMany(w => w.PlanTrainings)
            .FirstOrDefault(t => t.Id == trainingId);
        if (training == null) return BaseResponse<bool>.Fail(ErrorEnums.TrainingNotFound);

        var duration = (training.EndPlannedDate - training.StartPlannedDate).TotalMinutes;
        training.StartPlannedDate = DateTime.SpecifyKind(newStartDate, DateTimeKind.Utc);
        training.EndPlannedDate = DateTime.SpecifyKind(newStartDate.AddMinutes(duration), DateTimeKind.Utc);

        await _planRepository.UpdateAsync(plan);
        return BaseResponse<bool>.Ok(true);
    }

    public async Task<BaseResponse<string?>> GetPlanStatusAsync(Guid userId)
    {
        var userInfo = await _userInfoRepository.GetByUserIdAsync(userId);
        if (userInfo == null)
            return BaseResponse<string?>.Fail(ErrorEnums.UserNotFound);

        if (userInfo.CurrentPlanId == null)
            return BaseResponse<string?>.Ok(null);

        var status = await _planRepository.GetStatusByIdAsync(userInfo.CurrentPlanId.Value);
        return BaseResponse<string?>.Ok(status?.ToString());
    }

    public async Task<BaseResponse<bool>> HasPlanAsync(Guid userId)
    {
        var userInfo = await _userInfoRepository.GetByUserIdAsync(userId);
        if (userInfo == null)
            return BaseResponse<bool>.Fail(ErrorEnums.UserNotFound);

        return BaseResponse<bool>.Ok(userInfo.CurrentPlanId != null);
    }

    public async Task<BaseResponse<PlanStatusDto>> GetPlanStatusRichAsync(Guid userId)
    {
        var userInfo = await _userInfoRepository.GetByUserIdAsync(userId);
        if (userInfo == null)
            return BaseResponse<PlanStatusDto>.Fail(ErrorEnums.UserNotFound);

        if (userInfo.CurrentPlanId == null)
            return BaseResponse<PlanStatusDto>.Ok(new PlanStatusDto { Status = "None" });

        var plan = await _planRepository.GetByIdAsync(userInfo.CurrentPlanId.Value);
        if (plan == null)
            return BaseResponse<PlanStatusDto>.Ok(new PlanStatusDto { Status = "None" });

        List<PlanWeekSkeletonDto>? skeletonWeeks = null;
        if ((plan.Status == PlanStatus.SkeletonReady || plan.Status == PlanStatus.ExercisesReady) && plan.SkeletonWeeksJson != null)
        {
            skeletonWeeks = JsonSerializer.Deserialize<List<PlanWeekSkeletonDto>>(plan.SkeletonWeeksJson);
        }

        return BaseResponse<PlanStatusDto>.Ok(new PlanStatusDto
        {
            Status                 = plan.Status.ToString(),
            PlanType               = plan.PlanType.ToString(),
            PlanSubType            = plan.PlanSubType.ToString(),
            SessionsPerWeek        = plan.SessionsPerWeek,
            SessionDurationMinutes = plan.SessionDurationMinutes,
            PlanDurationWeeks      = plan.PlanDurationWeeks,
            GoalMetadata           = plan.GoalMetadata,
            SkeletonWeeks          = skeletonWeeks
        });
    }

    public async Task<BaseResponse<bool>> HasCompletedSessionForSetAsync(Guid userId, Guid trainingSetId)
    {
        var user = await _userInfoRepository.GetByUserIdAsync(userId);
        if (user == null)
        {
            _logger.LogWarning("User not found for ID {UserId}", userId);
            return BaseResponse<bool>.Fail(ErrorEnums.UserNotFound);
        }

        var isTrainingDone = await _planRepository.HasCompletedSessionForSetAsync(trainingSetId, user.Id);
        return BaseResponse<bool>.Ok(isTrainingDone);
    }

    private static GeneratePlanRequest MapToGenerateRequest(CreatePlanRequest request, UserInfo userInfo)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var age = today.Year - userInfo.DateOfBirth.Year;
        if (userInfo.DateOfBirth > today.AddYears(-age)) age--;

        return new GeneratePlanRequest
        {
            PlanType = request.PlanType,
            PlanSubType = request.PlanSubType,
            GoalMetadata = request.GoalMetadata,
            SessionsPerWeek = request.SessionsPerWeek,
            SessionDurationMinutes = request.SessionDurationMinutes,
            PlanDurationWeeks = request.PlanDurationWeeks,
            AvailableEquipment = request.AvailableEquipment,
            FreeTextWish = request.FreeTextWish,
            Sex = userInfo.Sex.ToString(),
            AgeYears = age,
            WeightKg = (double)userInfo.WeightKg,
            HeightCm = (int)userInfo.HeightCm,
            FitnessLevel = userInfo.Level.ToString()
        };
    }

    private static AIPlan MapToAIPlan(ScheduledPlanDto scheduled, CreatePlanRequest request, UserInfo userInfo, Dictionary<Guid, List<ExerciseTypeBrief>> exerciseTypeMap)
    {
        if (!Enum.TryParse<PlanType>(request.PlanType, true, out var planType))
            planType = PlanType.Mix;
        if (!Enum.TryParse<PlanSubType>(request.PlanSubType, true, out var planSubType))
            planSubType = PlanSubType.Custom;

        var plan = new AIPlan
        {
            Id = Guid.NewGuid(),
            Status = PlanStatus.Active,
            Name = scheduled.Name,
            Description = scheduled.Description ?? "",
            CreatedAt = DateTime.UtcNow,
            PlanType = planType,
            PlanSubType = planSubType,
            GoalMetadata = request.GoalMetadata,
            SessionsPerWeek = request.SessionsPerWeek,
            SessionDurationMinutes = request.SessionDurationMinutes,
            PlanDurationWeeks = request.PlanDurationWeeks,
            AvailableEquipment = request.AvailableEquipment,
            FreeTextWish = request.FreeTextWish,
            WeeksDuration = scheduled.Weeks.Count,
            UserInfoId = userInfo.Id
        };

        plan.WeekPlans = scheduled.Weeks.Select(w =>
        {
            var weekPlan = new WeekPlan
            {
                Id = Guid.NewGuid(),
                NumberInPlan = w.WeekNumber,
                Description = w.Description,
                LoadPercent = w.LoadPercent,
                StartDate = w.StartDate,
                EndDate = w.EndDate,
                WeekStatus = w.WeekNumber == 1 ? WeekStatus.Active : WeekStatus.Future,
                AIPlanId = plan.Id
            };

            weekPlan.PlanTrainings = w.Trainings.Select(t =>
            {
                var trainingSet = BuildTrainingSet(t, userInfo.UserId, exerciseTypeMap);

                var planTraining = new PlanTraining
                {
                    Id = Guid.NewGuid(),
                    TrainingNumber = t.TrainingNumber,
                    Description = t.Description,
                    StartPlannedDate = t.StartPlannedDate,
                    EndPlannedDate = t.StartPlannedDate.AddMinutes(t.EstimatedDurationMinutes),
                    WeekPlanId = weekPlan.Id,
                    TrainingSet = trainingSet,
                    TrainingSetId = trainingSet.Id
                };

                trainingSet.PlanTrainingId = planTraining.Id;
                return planTraining;
            }).ToList();

            return weekPlan;
        }).ToList();

        return plan;
    }

    private static TrainingSet BuildTrainingSet(ScheduledTrainingDto training, Guid createdByUserId, Dictionary<Guid, List<ExerciseTypeBrief>> exerciseTypeMap)
    {
        var trainingSet = new TrainingSet
        {
            Id = Guid.NewGuid(),
            Name = training.Name,
            Description = training.Description,
            CreatedAt = DateTime.UtcNow,
            SetAccessType = SetAccessType.Private,
            CreatedByUserId = createdByUserId
        };

        trainingSet.SetBlocks = training.Blocks.Select(b =>
        {
            var block = new SetBlock
            {
                Id = Guid.NewGuid(),
                Order = b.Order,
                Name = b.Name,
                SetsCount = b.SetsCount,
                RestBetweenSetsSeconds = b.RestBetweenSetsSeconds,
                RestAfterBlockSeconds = b.RestAfterBlockSeconds,
                TrainingSetId = trainingSet.Id
            };

            block.ExerciseEntries = b.Exercises
                .Where(e => exerciseTypeMap.ContainsKey(e.ExerciseId))
                .Select(e =>
            {
                var types = exerciseTypeMap[e.ExerciseId];
                var typeId = ResolveExerciseTypeId(e, types);

                var entry = new ExerciseEntry
                {
                    Id = Guid.NewGuid(),
                    Order = e.Order,
                    ExerciseId = e.ExerciseId,
                    ExerciseTypeId = typeId,
                    Reps = e.Reps,
                    DurationSeconds = e.DurationSeconds,
                    DistanceMeters = e.DistanceMeters,
                    WeightKg = e.WeightKg,
                    SpeedKmh = e.SpeedKmh,
                    RestAfterCurrentEntrySeconds = e.RestAfterCurrentEntrySeconds,
                    SetBlockId = block.Id
                };

                entry.Intervals = e.Intervals.Select(i => new ExerciseInterval
                {
                    Id = Guid.NewGuid(),
                    Order = i.Order,
                    Reps = i.Reps,
                    DurationSeconds = i.DurationSeconds,
                    DistanceMeters = i.DistanceMeters,
                    WeightKg = i.WeightKg,
                    SpeedKmh = i.SpeedKmh,
                    ExerciseEntryId = entry.Id
                }).ToList();

                return entry;
            }).ToList();

            return block;
        }).ToList();

        return trainingSet;
    }

    private static Guid ResolveExerciseTypeId(ExerciseEntryFullDto e, List<ExerciseTypeBrief> types)
    {
        if (types.Count == 1) return types[0].Id;

        if (e.DurationSeconds.HasValue)
            return types.FirstOrDefault(t => t.Measure == "DurationOnly")?.Id ?? types[0].Id;

        if (e.DistanceMeters.HasValue)
            return types.FirstOrDefault(t => t.Measure == "DistanceBased")?.Id ?? types[0].Id;

        return types.FirstOrDefault(t => t.Measure == "RepsBased")?.Id ?? types[0].Id;
    }

    private static PlanDto MapToPlanDto(AIPlan plan) => new()
    {
        Id = plan.Id,
        Status = plan.Status.ToString(),
        Name = plan.Name,
        Description = plan.Description,
        WeeksDuration = plan.WeeksDuration,
        PlanType = plan.PlanType.ToString(),
        PlanSubType = plan.PlanSubType.ToString(),
        Weeks = plan.WeekPlans
            .OrderBy(w => w.NumberInPlan)
            .Select(w => new WeekPlanDto
            {
                Id = w.Id,
                WeekNumber = w.NumberInPlan,
                Description = w.Description,
                Alias = w.Alias,
                LoadPercent = w.LoadPercent,
                StartDate = w.StartDate.ToString("yyyy-MM-dd"),
                EndDate = w.EndDate.ToString("yyyy-MM-dd"),
                WeekStatus = w.WeekStatus.ToString(),
                PlanTrainings = w.PlanTrainings
                    .OrderBy(t => t.TrainingNumber)
                    .Select(t => new PlanTrainingDto
                    {
                        Id = t.Id,
                        TrainingNumber = t.TrainingNumber,
                        Description = t.Description,
                        StartPlannedDate = t.StartPlannedDate.ToString("o"),
                        EndPlannedDate = t.EndPlannedDate.ToString("o"),
                        TrainingSet = t.TrainingSet == null ? null : new TrainingSetSummaryDto
                        {
                            Id = t.TrainingSet.Id,
                            Name = t.TrainingSet.Name,
                            ImageUrl = t.TrainingSet.ImageUrl
                                ?? t.TrainingSet.SetBlocks?
                                    .OrderBy(b => b.Order)
                                    .SelectMany(b => b.ExerciseEntries.OrderBy(e => e.Order))
                                    .Select(e => e.Exercise != null ? (e.Exercise.ImageUrl ?? e.Exercise.GifUrl) : null)
                                    .FirstOrDefault(u => u != null),
                            ExerciseCount = t.TrainingSet.SetBlocks?.Sum(b => b.ExerciseEntries?.Count ?? 0) ?? 0
                        },
                        IsCompleted = t.TrainingSession != null && t.TrainingSession.Status == Backend.Core.Enums.SessionStatus.Completed,
                        CompletedSessionId = t.TrainingSession != null && t.TrainingSession.Status == Backend.Core.Enums.SessionStatus.Completed
                            ? t.TrainingSession.Id : (Guid?)null
                    }).ToList()
            }).ToList()
    };
}
