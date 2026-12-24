using Backend.Application.Common;
using Backend.Application.DTOs.Plan;
using Backend.Application.Services;
using Microsoft.Extensions.Logging;

namespace Backend.Infrastructure.Services;

public class PlanGenerator : IPlanGenerator
{
    private readonly IPlanSkeletonGenerator _skeletonGenerator;
    private readonly IExerciseSlotResolver _slotResolver;
    private readonly ILogger<PlanGenerator> _logger;

    public PlanGenerator(
        IPlanSkeletonGenerator skeletonGenerator,
        IExerciseSlotResolver slotResolver,
        ILogger<PlanGenerator> logger)
    {
        _skeletonGenerator = skeletonGenerator;
        _slotResolver = slotResolver;
        _logger = logger;
    }

    public async Task<BaseResponse<PlanFullDto>> GeneratePlanAsync(GeneratePlanRequest request)
    {
        try
        {
            var skeleton = await _skeletonGenerator.GenerateAsync(request);
            var plan = await _slotResolver.ResolveAsync(skeleton, request.AvailableEquipment);
            return BaseResponse<PlanFullDto>.Ok(plan);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Plan generation failed. Type: {PlanType}, SubType: {PlanSubType}",
                request.PlanType, request.PlanSubType);
            return BaseResponse<PlanFullDto>.Fail(ErrorEnums.PlanGenerationFailed);
        }
    }

    public async Task<BaseResponse<PlanSkeletonDto>> GenerateSkeletonAsync(GeneratePlanRequest request)
    {
        try
        {
            var skeleton = await _skeletonGenerator.GenerateAsync(request);
            return BaseResponse<PlanSkeletonDto>.Ok(skeleton);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Skeleton generation failed. Type: {PlanType}, SubType: {PlanSubType}",
                request.PlanType, request.PlanSubType);
            return BaseResponse<PlanSkeletonDto>.Fail(ErrorEnums.PlanGenerationFailed);
        }
    }

    public async Task<BaseResponse<PlanFullDto>> ResolveSkeletonAsync(PlanSkeletonDto skeleton, List<string> availableEquipment)
    {
        try
        {
            var plan = await _slotResolver.ResolveAsync(skeleton, availableEquipment);
            return BaseResponse<PlanFullDto>.Ok(plan);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Skeleton resolution failed.");
            return BaseResponse<PlanFullDto>.Fail(ErrorEnums.PlanGenerationFailed);
        }
    }
}
