using Backend.Application.Common;
using Backend.Application.DTOs.TrainingSet;
using Backend.Application.Mappers;
using Backend.Application.Repositories;
using Backend.Application.Services;
using Backend.Core.Entities.TrainingRelated;
using Backend.Core.Enums;
using Microsoft.Extensions.Logging;

namespace Backend.Application.Services.impl;

public class TrainingSetService : ITrainingSetService
{
    private readonly ITrainingSetRepository _repo;
    private readonly IUserInfoRepository _userInfoRepository;
    private readonly IExerciseRepository _exerciseRepository;
    private readonly IMuscleCalculatorService _muscleCalculator;
    private readonly IAchievementService _achievementService;
    private readonly ISetLikeRepository _likeRepo;
    private readonly IWorkoutLoadService _workoutLoadService;
    private readonly ILogger<TrainingSetService> _logger;

    public TrainingSetService(
        ITrainingSetRepository repo,
        IUserInfoRepository userInfoRepository,
        IExerciseRepository exerciseRepository,
        IMuscleCalculatorService muscleCalculator,
        IAchievementService achievementService,
        ISetLikeRepository likeRepo,
        IWorkoutLoadService workoutLoadService,
        ILogger<TrainingSetService> logger)
    {
        _repo = repo;
        _userInfoRepository = userInfoRepository;
        _exerciseRepository = exerciseRepository;
        _muscleCalculator = muscleCalculator;
        _achievementService = achievementService;
        _likeRepo = likeRepo;
        _workoutLoadService = workoutLoadService;
        _logger = logger;
    }

    private static bool ValidateMeasurements(MeasureCategory category, int? reps, int? durationSeconds, float? distanceMeters, float? speedKmh)
    {
        return category switch
        {
            MeasureCategory.RepsBased     => reps.HasValue,
            MeasureCategory.DurationOnly  => durationSeconds.HasValue,
            MeasureCategory.DistanceBased => (distanceMeters.HasValue && durationSeconds.HasValue) ||
                                             (distanceMeters.HasValue && speedKmh.HasValue) ||
                                             (durationSeconds.HasValue && speedKmh.HasValue),
            _ => false
        };
    }

    public async Task<BaseResponse<TrainingSetResponse>> GetTrainingSetByIdAsync(Guid setId, Guid userId)
    {
        try
        {
            var setDb = await _repo.GetByIdAsync(setId);

            if (setDb is null)
            {
                _logger.LogWarning("Training set {SetId} not found", setId);
                return BaseResponse<TrainingSetResponse>.Fail(ErrorEnums.NotFound);
            }

            if (setDb.SetAccessType == SetAccessType.Private && setDb.CreatedByUserId != null && setDb.CreatedByUserId != userId)
            {
                _logger.LogWarning("User {UserId} attempted to access private training set {SetId}", userId, setId);
                return BaseResponse<TrainingSetResponse>.Fail(ErrorEnums.Forbidden);
            }

            var dto = setDb.ToDto();
            var (totalSessions, uniqueUsers) = await _repo.GetSessionCountsAsync(setId);
            dto.TotalSessionsCount = totalSessions;
            dto.UniqueUsersCount = uniqueUsers;

            var (likes, dislikes) = await _likeRepo.GetCountsAsync(setId);
            dto.LikesCount = likes;
            dto.DislikesCount = dislikes;
            var userVote = await _likeRepo.GetBySetAndUserAsync(setId, userId);
            dto.UserVote = userVote is null ? null : userVote.IsLike ? "Like" : "Dislike";

            var userInfo = await _userInfoRepository.GetByUserIdAsync(userId);
            if (userInfo is not null)
            {
                var muscleResult = await _muscleCalculator.CalculateForSetAsync(setId, (float)userInfo.WeightKg);
                if (muscleResult.Success)
                {
                    dto.MusclePercentages = muscleResult.Data.MusclePercentages.ToDictionary(k => k.Key, v => v.Value * 100f);
                    dto.BodyPartPercentages = muscleResult.Data.BodyPartPercentages.ToDictionary(k => k.Key, v => v.Value * 100f);
                }
            }

            return BaseResponse<TrainingSetResponse>.Ok(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "GetTrainingSetByIdAsync failed for SetId={SetId}", setId);
            return BaseResponse<TrainingSetResponse>.Fail(ErrorEnums.UnknownError);
        }
    }

    public async Task<BaseResponse<TrainingSetPagedResult>> GetTrainingSetsByFilterAsync(TrainingSetFilter filter, Guid userId)
    {
        try
        {
            var matchingSets = await _repo.GetByFilterAsync(filter, userId);

            var allIds = matchingSets.Items.Select(s => s.Id).ToList();

            var publicIds = matchingSets.Items
                .Where(s => s.SetAccessType == Core.Enums.SetAccessType.Public)
                .Select(s => s.Id)
                .ToList();

            var countsBulk = publicIds.Count > 0
                ? await _repo.GetSessionCountsBulkAsync(publicIds)
                : new Dictionary<Guid, (int, int)>();

            Dictionary<Guid, (int Likes, int Dislikes)> likesBulk = allIds.Count > 0
                ? await _likeRepo.GetCountsBulkAsync(allIds)
                : new Dictionary<Guid, (int Likes, int Dislikes)>();
            Dictionary<Guid, bool?> votesBulk = allIds.Count > 0
                ? await _likeRepo.GetUserVotesBulkAsync(userId, allIds)
                : new Dictionary<Guid, bool?>();

            var items = matchingSets.Items.Select(s =>
            {
                var dto = s.ToDto();
                if (countsBulk.TryGetValue(s.Id, out var counts))
                {
                    dto.TotalSessionsCount = counts.Item1;
                    dto.UniqueUsersCount   = counts.Item2;
                }
                if (likesBulk.TryGetValue(s.Id, out var lc))
                {
                    dto.LikesCount    = lc.Likes;
                    dto.DislikesCount = lc.Dislikes;
                }
                if (votesBulk.TryGetValue(s.Id, out var vote))
                    dto.UserVote = vote.HasValue ? (vote.Value ? "Like" : "Dislike") : null;
                return dto;
            }).ToList();

            return BaseResponse<TrainingSetPagedResult>.Ok(new TrainingSetPagedResult
            {
                Items = items,
                TotalCount = matchingSets.TotalCount,
                Page = filter.Page,
                PageSize = filter.PageSize
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "GetTrainingSetsByFilterAsync failed");
            return BaseResponse<TrainingSetPagedResult>.Fail(ErrorEnums.UnknownError);
        }
    }

    public async Task<BaseResponse<bool>> CreateTrainingSet(CreateSetRequest request)
    {
        try
        {
            var set = new TrainingSet
            {
                Id = Guid.NewGuid(),
                Name = request.Name,
                Description = request.Description,
                ImageUrl = request.ImageUrl,
                SetAccessType = request.SetAccessType,
                TrainingType = request.TrainingType,
                BodyPartFocus = request.BodyPartFocus,
                CreatedByUserId = request.UserId,
                CreatedAt = DateTime.UtcNow
            };

            await _repo.AddAsync(set);
            await _achievementService.CheckAndGrantAsync(request.UserId, AchievementType.CreateFirstSet);
            await _workoutLoadService.TriggerAsync(set.Id, request.UserId);
            return BaseResponse<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "CreateTrainingSet failed for UserId={UserId}", request.UserId);
            return BaseResponse<bool>.Fail(ErrorEnums.UnknownError);
        }
    }

    public async Task<BaseResponse<bool>> UpdateTrainingSet(UpdateSetRequest request, Guid userId)
    {
        try
        {
            var set = await _repo.GetByIdAsync(request.SetId);
            if (set is null)
                return BaseResponse<bool>.Fail(ErrorEnums.NotFound);
            if (set.CreatedByUserId != userId)
                return BaseResponse<bool>.Fail(ErrorEnums.Forbidden);

            if (request.Name is not null) set.Name = request.Name;
            if (request.Description is not null) set.Description = request.Description;
            if (request.ImageUrl is not null) set.ImageUrl = request.ImageUrl;
            if (request.SetAccessType.HasValue) set.SetAccessType = request.SetAccessType.Value;
            if (request.TrainingType.HasValue) set.TrainingType = request.TrainingType;
            if (request.BodyPartFocus.HasValue) set.BodyPartFocus = request.BodyPartFocus;

            await _repo.UpdateAsync(set);
            // Re-trigger load calculation — content hash ensures we don't re-calculate if nothing exercise-related changed
            await _workoutLoadService.TriggerAsync(set.Id, userId);
            return BaseResponse<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "UpdateTrainingSet failed for SetId={SetId}", request.SetId);
            return BaseResponse<bool>.Fail(ErrorEnums.UnknownError);
        }
    }

    public async Task<BaseResponse<bool>> DeleteTrainingSet(Guid setId, Guid userId)
    {
        try
        {
            var set = await _repo.GetByIdAsync(setId);
            if (set is null)
                return BaseResponse<bool>.Fail(ErrorEnums.NotFound);
            if (set.CreatedByUserId != userId)
                return BaseResponse<bool>.Fail(ErrorEnums.Forbidden);

            await _repo.DeleteAsync(set);
            return BaseResponse<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DeleteTrainingSet failed for SetId={SetId}", setId);
            return BaseResponse<bool>.Fail(ErrorEnums.UnknownError);
        }
    }

    public async Task<BaseResponse<bool>> AddSetBlock(AddSetBlockRequest request)
    {
        try
        {
            var set = await _repo.GetByIdAsync(request.SetId);
            if (set is null)
                return BaseResponse<bool>.Fail(ErrorEnums.NotFound);
            if (set.CreatedByUserId != request.UserId)
                return BaseResponse<bool>.Fail(ErrorEnums.Forbidden);

            var nextOrder = set.SetBlocks.Count > 0 ? set.SetBlocks.Max(b => b.Order) + 1 : 1;

            await _repo.AddBlockAsync(new SetBlock
            {
                Id = Guid.NewGuid(),
                TrainingSetId = request.SetId,
                Name = string.IsNullOrWhiteSpace(request.Name) ? null : request.Name.Trim(),
                SetsCount = request.SetsCount,
                RestBetweenSetsSeconds = request.RestBetweenSetsSeconds,
                RestAfterBlockSeconds = request.RestAfterBlockSeconds,
                Order = nextOrder
            });

            return BaseResponse<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AddSetBlock failed for SetId={SetId}", request.SetId);
            return BaseResponse<bool>.Fail(ErrorEnums.UnknownError);
        }
    }

    public async Task<BaseResponse<bool>> UpdateSetBlock(UpdateSetBlockRequest request, Guid userId)
    {
        try
        {
            var block = await _repo.GetBlockByIdAsync(request.BlockId);
            if (block is null)
                return BaseResponse<bool>.Fail(ErrorEnums.NotFound);

            var set = await _repo.GetByIdAsync(block.TrainingSetId);
            if (set is null || set.CreatedByUserId != userId)
                return BaseResponse<bool>.Fail(ErrorEnums.Forbidden);

            var setsCountChanged = request.SetsCount.HasValue && request.SetsCount.Value != block.SetsCount;

            if (request.Name != null) block.Name = string.IsNullOrWhiteSpace(request.Name) ? null : request.Name.Trim();
            if (request.SetsCount.HasValue) block.SetsCount = request.SetsCount.Value;
            if (request.RestBetweenSetsSeconds.HasValue) block.RestBetweenSetsSeconds = request.RestBetweenSetsSeconds.Value;
            if (request.RestAfterBlockSeconds.HasValue) block.RestAfterBlockSeconds = request.RestAfterBlockSeconds.Value;
            if (request.Order.HasValue) block.Order = request.Order.Value;

            await _repo.UpdateBlockAsync(block);

            return BaseResponse<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "UpdateSetBlock failed for BlockId={BlockId}", request.BlockId);
            return BaseResponse<bool>.Fail(ErrorEnums.UnknownError);
        }
    }

    public async Task<BaseResponse<bool>> DeleteSetBlock(Guid blockId, Guid userId)
    {
        try
        {
            var block = await _repo.GetBlockByIdAsync(blockId);
            if (block is null)
                return BaseResponse<bool>.Fail(ErrorEnums.NotFound);

            var set = await _repo.GetByIdAsync(block.TrainingSetId);
            if (set is null || set.CreatedByUserId != userId)
                return BaseResponse<bool>.Fail(ErrorEnums.Forbidden);

            await _repo.DeleteBlockAsync(block);

            return BaseResponse<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DeleteSetBlock failed for BlockId={BlockId}", blockId);
            return BaseResponse<bool>.Fail(ErrorEnums.UnknownError);
        }
    }

    public async Task<BaseResponse<bool>> AddExerciseEntryToSetBlock(AddExerciseEntryToSetBlockRequest request)
    {
        try
        {
            var block = await _repo.GetBlockByIdAsync(request.BlockId);
            if (block is null)
                return BaseResponse<bool>.Fail(ErrorEnums.NotFound);

            var set = await _repo.GetByIdAsync(block.TrainingSetId);
            if (set is null || set.CreatedByUserId != request.UserId)
                return BaseResponse<bool>.Fail(ErrorEnums.Forbidden);

            var exerciseType = await _exerciseRepository.GetExerciseTypeAsync(request.ExerciseTypeId);
            if (exerciseType is null || exerciseType.ExerciseId != request.ExerciseId)
            {
                _logger.LogWarning("ExerciseTypeId {TypeId} does not belong to ExerciseId {ExerciseId}", request.ExerciseTypeId, request.ExerciseId);
                return BaseResponse<bool>.Fail(ErrorEnums.ValidationError);
            }

            if (!ValidateMeasurements(exerciseType.MeasureCategory, request.Reps, request.DurationSeconds, request.DistanceMeters, request.SpeedKmh))
            {
                _logger.LogWarning("Invalid measurements for MeasureCategory {Category}", exerciseType.MeasureCategory);
                return BaseResponse<bool>.Fail(ErrorEnums.ValidationError);
            }

            var nextOrder = block.ExerciseEntries.Count > 0 ? block.ExerciseEntries.Max(e => e.Order) + 1 : 1;

            await _repo.AddEntryAsync(new ExerciseEntry
            {
                Id = Guid.NewGuid(),
                SetBlockId = request.BlockId,
                ExerciseId = request.ExerciseId,
                ExerciseTypeId = request.ExerciseTypeId,
                Reps = request.Reps,
                DurationSeconds = request.DurationSeconds,
                DistanceMeters = request.DistanceMeters,
                WeightKg = request.WeightKg,
                SpeedKmh = request.SpeedKmh,
                Intensity = request.Intensity,
                RestAfterCurrentEntrySeconds = request.RestAfterCurrentEntrySeconds,
                Order = nextOrder,
                Intervals = request.Intervals.Select((iv, idx) => new ExerciseInterval
                {
                    Id = Guid.NewGuid(),
                    Order = idx + 1,
                    Reps = iv.Reps,
                    DurationSeconds = iv.DurationSeconds,
                    DistanceMeters = iv.DistanceMeters,
                    WeightKg = iv.WeightKg,
                    SpeedKmh = iv.SpeedKmh
                }).ToList()
            });

            await _workoutLoadService.TriggerAsync(block.TrainingSetId, request.UserId);
            return BaseResponse<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "AddExerciseEntryToSetBlock failed for BlockId={BlockId}", request.BlockId);
            return BaseResponse<bool>.Fail(ErrorEnums.UnknownError);
        }
    }

    public async Task<BaseResponse<bool>> UpdateSetBlockExerciseEntry(UpdateSetBlockExerciseEntryRequest request, Guid userId)
    {
        try
        {
            var entryDb = await _repo.GetEntryByIdAsync(request.EntryId);
            if (entryDb is null)
            {
                _logger.LogWarning("Exercise entry {EntryId} not found", request.EntryId);
                return BaseResponse<bool>.Fail(ErrorEnums.NotFound);
            }

            var block = await _repo.GetBlockByIdAsync(entryDb.SetBlockId);
            var set = block is not null ? await _repo.GetByIdAsync(block.TrainingSetId) : null;
            if (set is null || set.CreatedByUserId != userId)
            {
                _logger.LogWarning("User {UserId} has no permission to modify entry {EntryId}", userId, request.EntryId);
                return BaseResponse<bool>.Fail(ErrorEnums.Forbidden);
            }

            if (request.Reps.HasValue || request.DurationSeconds.HasValue || request.DistanceMeters.HasValue || request.SpeedKmh.HasValue)
            {
                var newReps     = request.Reps           ?? entryDb.Reps;
                var newDuration = request.DurationSeconds ?? entryDb.DurationSeconds;
                var newDistance = request.DistanceMeters  ?? entryDb.DistanceMeters;
                var newSpeed    = request.SpeedKmh        ?? entryDb.SpeedKmh;

                if (!ValidateMeasurements(entryDb.ExerciseType.MeasureCategory, newReps, newDuration, newDistance, newSpeed))
                {
                    _logger.LogWarning("Invalid measurements for MeasureCategory {Category} on entry {EntryId}", entryDb.ExerciseType.MeasureCategory, request.EntryId);
                    return BaseResponse<bool>.Fail(ErrorEnums.ValidationError);
                }
            }

            var volumeChanged = (request.Reps.HasValue && request.Reps != entryDb.Reps) ||
                                (request.DurationSeconds.HasValue && request.DurationSeconds != entryDb.DurationSeconds) ||
                                (request.DistanceMeters.HasValue && request.DistanceMeters != entryDb.DistanceMeters) ||
                                (request.WeightKg.HasValue && request.WeightKg != entryDb.WeightKg) ||
                                (request.SpeedKmh.HasValue && request.SpeedKmh != entryDb.SpeedKmh);

            if (request.Reps.HasValue) entryDb.Reps = request.Reps;
            if (request.DurationSeconds.HasValue) entryDb.DurationSeconds = request.DurationSeconds;
            if (request.DistanceMeters.HasValue) entryDb.DistanceMeters = request.DistanceMeters;
            if (request.WeightKg.HasValue) entryDb.WeightKg = request.WeightKg;
            if (request.SpeedKmh.HasValue) entryDb.SpeedKmh = request.SpeedKmh;
            if (request.Intensity.HasValue) entryDb.Intensity = request.Intensity;
            if (request.RestAfterCurrentEntrySeconds.HasValue) entryDb.RestAfterCurrentEntrySeconds = request.RestAfterCurrentEntrySeconds.Value;
            if (request.Order.HasValue) entryDb.Order = request.Order.Value;

            if (request.Intervals != null)
            {
                entryDb.Intervals.Clear();
                entryDb.Intervals.AddRange(request.Intervals.Select((iv, idx) => new ExerciseInterval
                {
                    Id = Guid.NewGuid(),
                    Order = idx + 1,
                    Reps = iv.Reps,
                    DurationSeconds = iv.DurationSeconds,
                    DistanceMeters = iv.DistanceMeters,
                    WeightKg = iv.WeightKg,
                    SpeedKmh = iv.SpeedKmh,
                    ExerciseEntryId = entryDb.Id
                }));
            }

            await _repo.UpdateEntryAsync(entryDb);

            if (volumeChanged && set.CreatedByUserId.HasValue)
                await _workoutLoadService.TriggerAsync(set.Id, set.CreatedByUserId.Value);

            return BaseResponse<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "UpdateSetBlockExerciseEntry failed for EntryId={EntryId}", request.EntryId);
            return BaseResponse<bool>.Fail(ErrorEnums.UnknownError);
        }
    }

    public async Task<BaseResponse<bool>> DeleteExerciseEntry(Guid entryId, Guid userId)
    {
        try
        {
            var entry = await _repo.GetEntryByIdAsync(entryId);
            if (entry is null)
                return BaseResponse<bool>.Fail(ErrorEnums.NotFound);

            var block = await _repo.GetBlockByIdAsync(entry.SetBlockId);
            var set = block is not null ? await _repo.GetByIdAsync(block.TrainingSetId) : null;
            if (set is null || set.CreatedByUserId != userId)
                return BaseResponse<bool>.Fail(ErrorEnums.Forbidden);

            await _repo.DeleteEntryAsync(entry);

            if (set!.CreatedByUserId.HasValue)
                await _workoutLoadService.TriggerAsync(set.Id, set.CreatedByUserId.Value);

            return BaseResponse<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "DeleteExerciseEntry failed for EntryId={EntryId}", entryId);
            return BaseResponse<bool>.Fail(ErrorEnums.UnknownError);
        }
    }

    public async Task<BaseResponse<List<TrainingSetResponse>>> GetPublicSetsByUserAsync(Guid createdByUserId, Guid currentUserId)
    {
        try
        {
            var sets = await _repo.GetPublicByUserAsync(createdByUserId);
            var ids = sets.Select(s => s.Id).ToList();

            var countsBulk = ids.Count > 0
                ? await _repo.GetSessionCountsBulkAsync(ids)
                : new Dictionary<Guid, (int, int)>();
            Dictionary<Guid, (int Likes, int Dislikes)> likesBulk = ids.Count > 0
                ? await _likeRepo.GetCountsBulkAsync(ids)
                : new Dictionary<Guid, (int Likes, int Dislikes)>();
            Dictionary<Guid, bool?> votesBulk = ids.Count > 0
                ? await _likeRepo.GetUserVotesBulkAsync(currentUserId, ids)
                : new Dictionary<Guid, bool?>();

            var result = sets.Select(s =>
            {
                var dto = s.ToDto();
                if (countsBulk.TryGetValue(s.Id, out var counts))
                {
                    dto.TotalSessionsCount = counts.Item1;
                    dto.UniqueUsersCount   = counts.Item2;
                }
                if (likesBulk.TryGetValue(s.Id, out var lc))
                {
                    dto.LikesCount    = lc.Likes;
                    dto.DislikesCount = lc.Dislikes;
                }
                if (votesBulk.TryGetValue(s.Id, out var vote))
                    dto.UserVote = vote.HasValue ? (vote.Value ? "Like" : "Dislike") : null;
                return dto;
            }).ToList();

            return BaseResponse<List<TrainingSetResponse>>.Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "GetPublicSetsByUserAsync failed for userId={UserId}", createdByUserId);
            return BaseResponse<List<TrainingSetResponse>>.Fail(ErrorEnums.UnknownError);
        }
    }

    public async Task<BaseResponse<bool>> VoteSetAsync(Guid setId, Guid userId, bool isLike)
    {
        try
        {
            var set = await _repo.GetByIdAsync(setId);
            if (set is null)
                return BaseResponse<bool>.Fail(ErrorEnums.NotFound);
            if (set.SetAccessType == SetAccessType.Private && set.CreatedByUserId != userId)
                return BaseResponse<bool>.Fail(ErrorEnums.Forbidden);

            var existing = await _likeRepo.GetBySetAndUserAsync(setId, userId);
            if (existing is null)
            {
                await _likeRepo.AddAsync(new SetLike
                {
                    Id = Guid.NewGuid(),
                    TrainingSetId = setId,
                    UserId = userId,
                    IsLike = isLike,
                    CreatedAt = DateTime.UtcNow
                });
            }
            else if (existing.IsLike == isLike)
            {
                await _likeRepo.DeleteAsync(existing);
            }
            else
            {
                existing.IsLike = isLike;
                await _likeRepo.UpdateAsync(existing);
            }

            return BaseResponse<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "VoteSetAsync failed for SetId={SetId}", setId);
            return BaseResponse<bool>.Fail(ErrorEnums.UnknownError);
        }
    }

    public async Task<BaseResponse<bool>> UnvoteSetAsync(Guid setId, Guid userId)
    {
        try
        {
            var existing = await _likeRepo.GetBySetAndUserAsync(setId, userId);
            if (existing is null)
                return BaseResponse<bool>.Fail(ErrorEnums.NotFound);

            await _likeRepo.DeleteAsync(existing);
            return BaseResponse<bool>.Ok(true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "UnvoteSetAsync failed for SetId={SetId}", setId);
            return BaseResponse<bool>.Fail(ErrorEnums.UnknownError);
        }
    }

    public async Task<BaseResponse<List<SetPickerDto>>> GetPickerSetsAsync(Guid userId, List<Guid>? ids = null)
    {
        try
        {
            var result = await _repo.GetPickerSetsAsync(userId, ids);
            return BaseResponse<List<SetPickerDto>>.Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "GetPickerSetsAsync failed");
            return BaseResponse<List<SetPickerDto>>.Fail(ErrorEnums.UnknownError);
        }
    }
}
