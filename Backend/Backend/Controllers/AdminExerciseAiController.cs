using Backend.Application.Services;
using Hangfire;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("api/admin/exercises")]
public class AdminExerciseAiController : ControllerBase
{
    private readonly string _adminKey;

    public AdminExerciseAiController(IConfiguration configuration)
    {
        _adminKey = configuration["AdminSettings:SecretKey"]
            ?? throw new InvalidOperationException("AdminSettings:SecretKey not configured.");
    }

    /// <summary>
    /// Triggers AI evaluation of all exercise types in the background.
    /// Pass dryRun=true to only log what would be sent without writing to DB.
    /// Pass forceRefresh=true to re-evaluate exercises that already have AiDifficulty.
    /// </summary>
    [HttpPost("evaluate-ai")]
    public IActionResult EvaluateAi(
        [FromHeader(Name = "X-Admin-Key")] string? adminKey,
        [FromQuery] bool dryRun = false,
        [FromQuery] bool forceRefresh = false)
    {
        if (adminKey != _adminKey)
            return Unauthorized();

        BackgroundJob.Enqueue<IExerciseAiEvaluator>(
            svc => svc.PopulateAllAsync(forceRefresh, dryRun, CancellationToken.None));

        return Accepted(new
        {
            message = "AI exercise evaluation started in background.",
            dryRun,
            forceRefresh
        });
    }

    /// <summary>
    /// Evaluates (or re-evaluates) a single ExerciseType by ID.
    /// Useful for auto-triggering after a new exercise is created.
    /// </summary>
    [HttpPost("{exerciseTypeId:guid}/evaluate-ai")]
    public async Task<IActionResult> EvaluateSingle(
        Guid exerciseTypeId,
        [FromHeader(Name = "X-Admin-Key")] string? adminKey,
        [FromServices] IExerciseAiEvaluator evaluator,
        CancellationToken ct)
    {
        if (adminKey != _adminKey)
            return Unauthorized();

        var ok = await evaluator.EvaluateAsync(exerciseTypeId, ct);
        return ok
            ? Ok(new { message = "Evaluation succeeded.", exerciseTypeId })
            : StatusCode(422, new { message = "Evaluation failed after retries. See logs.", exerciseTypeId });
    }

    /// <summary>
    /// Returns all evaluated exercises sorted by AiDifficulty, with disputed ones flagged.
    /// </summary>
    [HttpGet("ai-review")]
    public async Task<IActionResult> AiReview(
        [FromHeader(Name = "X-Admin-Key")] string? adminKey,
        [FromServices] IExerciseAiEvaluator evaluator,
        CancellationToken ct)
    {
        if (adminKey != _adminKey)
            return Unauthorized();

        var result = await evaluator.GetAiReviewAsync(ct);
        return Ok(result);
    }
}
