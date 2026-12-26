using Backend.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[Authorize]
[Route("api/recovery")]
public class RecoveryController : BaseController
{
    private readonly IRecoveryService _recoveryService;

    public RecoveryController(IRecoveryService recoveryService)
    {
        _recoveryService = recoveryService;
    }

    /// <summary>
    /// Returns the current muscle recovery state for the authenticated user.
    /// Each item contains fatigue, workoutEndedAt (UTC), and fullRecoveryHours so the
    /// client can apply time-decay locally every minute:
    ///   fatigueNow = max(0, fatigue - hoursElapsed / fullRecoveryHours * 100)
    /// </summary>
    [HttpGet("current")]
    public async Task<IActionResult> GetCurrent()
    {
        var userId = GetUserIdFromClaims();
        var result = await _recoveryService.GetCurrentRecoveryAsync(userId);
        return Ok(result);
    }
}
