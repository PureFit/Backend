using Backend.Application.DTOs.Records;
using Backend.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[Authorize]
[Route("api/me/exercise-records")]
public class ExerciseRecordController : BaseController
{
    private readonly IExerciseRecordService _recordService;

    public ExerciseRecordController(IExerciseRecordService recordService)
    {
        _recordService = recordService;
    }

    /// <summary>Save a batch of exercise results after finishing a workout</summary>
    [HttpPost("batch")]
    public async Task<IActionResult> SaveBatch([FromBody] SaveExerciseRecordsRequest request)
    {
        var userId = GetUserIdFromClaims();
        var result = await _recordService.SaveBatchAsync(userId, request);
        return result.Success ? Ok(result) : HandleError(result);
    }

    /// <summary>Get best record for a specific exercise</summary>
    [HttpGet("{exerciseId:guid}")]
    public async Task<IActionResult> GetSummary(Guid exerciseId)
    {
        var userId = GetUserIdFromClaims();
        var result = await _recordService.GetSummaryAsync(userId, exerciseId);
        return result.Success ? Ok(result) : HandleError(result);
    }

    [HttpGet("{exerciseId:guid}/history")]
    public async Task<IActionResult> GetHistory(Guid exerciseId)
    {
        var userId = GetUserIdFromClaims();
        var result = await _recordService.GetHistoryAsync(userId, exerciseId);
        return result.Success ? Ok(result) : HandleError(result);
    }

    [HttpGet("top")]
    public async Task<IActionResult> GetTopRecords([FromQuery] int n = 3)
    {
        var result = await _recordService.GetTopRecordsAsync(GetUserIdFromClaims(), n);
        return result.Success ? Ok(result) : HandleError(result);
    }
}
