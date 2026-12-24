using Backend.Application.Common;
using Backend.Application.DTOs.Plan;
using Backend.Application.Services;
using Hangfire;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[Authorize]
[Route("api/plan")]
public class PlanController : BaseController
{
    private readonly IPlanService _planService;

    public PlanController(IPlanService planService)
    {
        _planService = planService;
    }

    [HttpGet("status")]
    public async Task<IActionResult> GetPlanStatus()
    {
        var userId = GetUserIdFromClaims();
        var result = await _planService.GetPlanStatusRichAsync(userId);
        return result.Success ? Ok(result) : HandleError(result);
    }

    [HttpGet("exists")]
    public async Task<IActionResult> HasPlan()
    {
        var userId = GetUserIdFromClaims();
        var result = await _planService.HasPlanAsync(userId);
        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetPlan()
    {
        var userId = GetUserIdFromClaims();
        var result = await _planService.GetPlanAsync(userId);
        return result.Success ? Ok(result) : HandleError(result);
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreatePlan([FromBody] CreatePlanRequest request)
    {
        var userId = GetUserIdFromClaims();

        // Быстрая валидация — план уже есть?
        var check = await _planService.HasPlanAsync(userId);
        if (!check.Success) return HandleError(check);
        if (check.Data == true) return Conflict(BaseResponse<bool>.Fail(ErrorEnums.PlanAlreadyExists));

        BackgroundJob.Enqueue<IPlanService>(svc => svc.CreatePlanAsync(userId, request));

        return Accepted(BaseResponse<bool>.Ok(true));
    }

    [HttpPatch("training/{trainingId}/reschedule")]
    public async Task<IActionResult> RescheduleTraining(Guid trainingId, [FromBody] RescheduleTrainingRequest request)
    {
        var userId = GetUserIdFromClaims();
        var result = await _planService.RescheduleTrainingAsync(userId, trainingId, request.NewStartDate);
        return result.Success ? Ok(result) : HandleError(result);
    }

    [HttpGet("set/{trainingSetId}/completed")]
    public async Task<IActionResult> HasCompletedSessionForSet(Guid trainingSetId)
    {
        var userId = GetUserIdFromClaims();
        var result = await _planService.HasCompletedSessionForSetAsync(userId, trainingSetId);
        return result.Success ? Ok(result) : HandleError(result);
    }

    [HttpDelete]
    public async Task<IActionResult> DeletePlan()
    {
        var userId = GetUserIdFromClaims();
        var result = await _planService.DeletePlanAsync(userId);
        return result.Success ? Ok(result) : HandleError(result);
    }
}
