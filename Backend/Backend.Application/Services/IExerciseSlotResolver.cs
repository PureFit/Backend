using Backend.Application.DTOs.Plan;

namespace Backend.Application.Services;

public interface IExerciseSlotResolver
{
    Task<PlanFullDto> ResolveAsync(PlanSkeletonDto skeleton, List<string> availableEquipment);
}
