using Backend.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[Authorize]
[Route("api/workout-load")]
public class WorkoutLoadController : BaseController
{
    private readonly IWorkoutLoadService _loadService;

    public WorkoutLoadController(IWorkoutLoadService loadService)
    {
        _loadService = loadService;
    }

    /// <summary>
    /// Returns current AI load calculation state for a workout.
    /// Status: "calculating" | "done" | "failed"
    /// </summary>
    [HttpGet("{workoutId}")]
    public async Task<IActionResult> GetLoad(Guid workoutId)
    {
        try
        {
            var result = await _loadService.GetStatusAsync(workoutId, GetUserIdFromClaims());
            return Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    /// <summary>
    /// Trigger (re-trigger) AI load calculation.
    /// Call this when user exits edit mode OR to retry after failure.
    /// POST /api/workout-load/{id}/recalculate
    /// POST /api/workout-load/{id}/trigger  (alias, kept for backwards compat)
    /// </summary>
    [HttpPost("{workoutId}/recalculate")]
    [HttpPost("{workoutId}/trigger")]
    public async Task<IActionResult> TriggerLoad(Guid workoutId)
    {
        await _loadService.TriggerAsync(workoutId, GetUserIdFromClaims());
        return Ok(new { triggered = true });
    }
}
