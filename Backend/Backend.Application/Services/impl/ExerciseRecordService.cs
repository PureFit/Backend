using Backend.Application.Common;
using Backend.Application.DTOs.Records;
using Backend.Application.Repositories;
using Backend.Application.Services;
using Backend.Core.Entities.TrainingRelated;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Services.impl;

public class ExerciseRecordService : IExerciseRecordService
{
    private readonly IExerciseRecordRepository _recordRepo;
    private readonly IUserInfoRepository _userInfoRepo;
    private readonly ILogger<ExerciseRecordService> _logger;

    public ExerciseRecordService(
        IExerciseRecordRepository recordRepo,
        IUserInfoRepository userInfoRepo,
        ILogger<ExerciseRecordService> logger)
    {
        _recordRepo = recordRepo;
        _userInfoRepo = userInfoRepo;
        _logger = logger;
    }

    public async Task<BaseResponse<List<ExerciseRecordSummaryDto>>> SaveBatchAsync(Guid userId, SaveExerciseRecordsRequest request)
    {
        try
        {
            var userInfo = await _userInfoRepo.GetByUserIdAsync(userId);
            if (userInfo is null)
                return BaseResponse<List<ExerciseRecordSummaryDto>>.Fail(ErrorEnums.UserNotFound);

            var now = DateTime.UtcNow;
            var records = new List<UserExerciseRecord>();

            foreach (var item in request.Records)
            {
                if (item.WeightKg is null && item.Reps is null && item.DurationSeconds is null)
                    continue;

                float? estimated = null;
                float? real = null;

                if (item.WeightKg.HasValue && item.Reps.HasValue && item.Reps.Value > 0)
                {
                    estimated = item.WeightKg.Value * (1f + item.Reps.Value / 30f);
                    if (item.Reps.Value == 1)
                        real = item.WeightKg.Value;
                }

                records.Add(new UserExerciseRecord
                {
                    Id = Guid.NewGuid(),
                    UserInfoId = userInfo.Id,
                    ExerciseId = item.ExerciseId,
                    Date = now,
                    AchievedWeightKg = item.WeightKg,
                    AchievedReps = item.Reps,
                    AchievedDurationSeconds = item.DurationSeconds,
                    RealOneRepMaxKg = real,
                    EstimatedOneRepMaxKg = estimated,
                    TrainingSessionId = request.TrainingSessionId
                });
            }

            await _recordRepo.AddRangeAsync(records);

            // Build summaries per unique exercise
            var grouped = records.GroupBy(r => r.ExerciseId);
            var summaries = new List<ExerciseRecordSummaryDto>();

            foreach (var group in grouped)
            {
                var exerciseId = group.Key;
                var allTimeBest = await _recordRepo.GetBestByExerciseAsync(userInfo.Id, exerciseId);
                var todayBest = group.OrderByDescending(r => r.EstimatedOneRepMaxKg ?? r.AchievedWeightKg ?? 0).FirstOrDefault();

                // Check if today's best beats the previous all-time best
                bool isNewRecord = false;
                if (todayBest?.EstimatedOneRepMaxKg.HasValue == true && allTimeBest != null)
                {
                    // allTimeBest is the new record (just saved), compare with previously saved records
                    // since we just added the new records, we need to compare todayBest's estimated 1RM
                    // against the previous best — we do this by checking if todayBest is the allTimeBest
                    isNewRecord = allTimeBest.Id == todayBest.Id;
                }
                else if (todayBest != null && allTimeBest?.Id == todayBest.Id)
                {
                    isNewRecord = true;
                }

                summaries.Add(new ExerciseRecordSummaryDto
                {
                    ExerciseId = exerciseId,
                    TodayBest = todayBest is null ? null : ToDto(todayBest),
                    AllTimeBest = allTimeBest is null ? null : ToDto(allTimeBest),
                    IsNewRecord = isNewRecord
                });
            }

            return BaseResponse<List<ExerciseRecordSummaryDto>>.Ok(summaries);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving exercise records for user {UserId}", userId);
            return BaseResponse<List<ExerciseRecordSummaryDto>>.Fail(ErrorEnums.UnknownError);
        }
    }

    public async Task<BaseResponse<ExerciseRecordSummaryDto>> GetSummaryAsync(Guid userId, Guid exerciseId)
    {
        try
        {
            var userInfo = await _userInfoRepo.GetByUserIdAsync(userId);
            if (userInfo is null)
                return BaseResponse<ExerciseRecordSummaryDto>.Fail(ErrorEnums.UserNotFound);

            var best = await _recordRepo.GetBestByExerciseAsync(userInfo.Id, exerciseId);
            var summary = new ExerciseRecordSummaryDto
            {
                ExerciseId = exerciseId,
                AllTimeBest = best is null ? null : ToDto(best),
                IsNewRecord = false
            };

            return BaseResponse<ExerciseRecordSummaryDto>.Ok(summary);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting record summary for exercise {ExerciseId}", exerciseId);
            return BaseResponse<ExerciseRecordSummaryDto>.Fail(ErrorEnums.UnknownError);
        }
    }

    public async Task<BaseResponse<List<ExerciseRecordDto>>> GetHistoryAsync(Guid userId, Guid exerciseId)
    {
        try
        {
            var userInfo = await _userInfoRepo.GetByUserIdAsync(userId);
            if (userInfo is null)
                return BaseResponse<List<ExerciseRecordDto>>.Fail(ErrorEnums.UserNotFound);

            var records = await _recordRepo.GetByExerciseAsync(userInfo.Id, exerciseId);
            var dtos = records
                .OrderByDescending(r => r.Date)
                .Select(ToDto)
                .ToList();

            return BaseResponse<List<ExerciseRecordDto>>.Ok(dtos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting history for exercise {ExerciseId}", exerciseId);
            return BaseResponse<List<ExerciseRecordDto>>.Fail(ErrorEnums.UnknownError);
        }
    }

    public async Task<BaseResponse<List<TopExerciseRecordDto>>> GetTopRecordsAsync(Guid userId, int n = 3)
    {
        try
        {
            var userInfo = await _userInfoRepo.GetByUserIdAsync(userId);
            if (userInfo is null)
                return BaseResponse<List<TopExerciseRecordDto>>.Fail(ErrorEnums.UserNotFound);

            var records = await _recordRepo.GetTopByWeightAsync(userInfo.Id, n);
            var dtos = records.Select(r => new TopExerciseRecordDto
            {
                ExerciseId    = r.ExerciseId,
                ExerciseName  = r.Exercise.Name,
                ExerciseNameRu = r.Exercise.NameRu,
                BestWeightKg  = r.AchievedWeightKg ?? 0f,
                BestReps      = r.AchievedReps
            }).ToList();

            return BaseResponse<List<TopExerciseRecordDto>>.Ok(dtos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting top records for user {UserId}", userId);
            return BaseResponse<List<TopExerciseRecordDto>>.Fail(ErrorEnums.UnknownError);
        }
    }

    private static ExerciseRecordDto ToDto(UserExerciseRecord r) => new()
    {
        Id = r.Id,
        ExerciseId = r.ExerciseId,
        Date = r.Date,
        AchievedWeightKg = r.AchievedWeightKg,
        AchievedReps = r.AchievedReps,
        AchievedDurationSeconds = r.AchievedDurationSeconds,
        RealOneRepMaxKg = r.RealOneRepMaxKg,
        EstimatedOneRepMaxKg = r.EstimatedOneRepMaxKg
    };
}
