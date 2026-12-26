using Backend.Infrastructure.Persistence;
using Backend.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Backend.Controllers;

/// <summary>
/// Admin endpoints for AI observability and kill switch.
/// Protected by AdminKey header (same mechanism as Hangfire dashboard).
/// </summary>
[ApiController]
[Route("api/admin")]
public class AdminAiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AdminAiController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    private bool IsAuthorized()
    {
        var key = _config["AdminSettings:SecretKey"] ?? "";
        return Request.Headers.TryGetValue("X-Admin-Key", out var hdr) && hdr == key;
    }

    // ── GET /api/admin/ai-stats?fromDate=2026-01-01 ───────────────────────────

    [HttpGet("ai-stats")]
    public async Task<IActionResult> GetStats([FromQuery] DateTime? fromDate)
    {
        if (!IsAuthorized()) return Unauthorized();

        var from = fromDate?.ToUniversalTime() ?? DateTime.UtcNow.AddDays(-30);

        var logs = await _db.AiUsageLogs
            .Where(l => l.CreatedAt >= from)
            .ToListAsync();

        var byType = logs
            .GroupBy(l => l.RequestType)
            .ToDictionary(g => g.Key, g => new
            {
                calls     = g.Count(),
                errors    = g.Count(l => !l.Success),
                cacheHits = g.Count(l => l.FromCache),
                costUsd   = g.Sum(l => l.EstimatedCostUsd)
            });

        var total = logs.Count;
        var avgMs = total > 0 ? (int)logs.Average(l => l.DurationMs) : 0;

        return Ok(new
        {
            totalCalls    = total,
            errors        = logs.Count(l => !l.Success),
            cacheHits     = logs.Count(l => l.FromCache),
            avgDurationMs = avgMs,
            totalCostUsd  = logs.Sum(l => l.EstimatedCostUsd),
            aiEnabled     = AiProvider.IsDisabled == false,
            byType
        });
    }

    // ── POST /api/admin/ai-settings ───────────────────────────────────────────

    [HttpPost("ai-settings")]
    public IActionResult UpdateSettings([FromBody] AiSettingsRequest request)
    {
        if (!IsAuthorized()) return Unauthorized();

        AiProvider.SetEnabled(request.Enabled);

        return Ok(new
        {
            aiEnabled = request.Enabled,
            message   = request.Enabled
                ? "AI enabled"
                : "AI disabled — app will show last saved numbers"
        });
    }

    public class AiSettingsRequest
    {
        public bool Enabled { get; set; }
    }
}
