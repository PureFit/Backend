using Backend.Application.Common;
using Backend.Application.DTOs.Plan;

namespace Backend.Application.Services;

public interface IPlanService
{
    Task<BaseResponse<bool>> HasPlanAsync(Guid userId);
    Task<BaseResponse<string?>> GetPlanStatusAsync(Guid userId);
    Task<BaseResponse<PlanStatusDto>> GetPlanStatusRichAsync(Guid userId);
    Task<BaseResponse<PlanDto>> GetPlanAsync(Guid userId);
    Task<BaseResponse<bool>> CreatePlanAsync(Guid userId, CreatePlanRequest request);
    Task<BaseResponse<bool>> DeletePlanAsync(Guid userId);
    Task<BaseResponse<bool>> RescheduleTrainingAsync(Guid userId, Guid trainingId, DateTime newStartDate);

    /// <summary>
    /// Есть ли хотя бы одна завершённая тренировка по данному сету от этого юзера.
    /// </summary>
    Task<BaseResponse<bool>> HasCompletedSessionForSetAsync(Guid userId, Guid trainingSetId);
}
