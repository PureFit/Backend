using Backend.Application.DTOs.Plan;

namespace Backend.Application.Services;

public interface IPlanSkeletonGenerator
{
    Task<PlanSkeletonDto> GenerateAsync(GeneratePlanRequest request);
}
