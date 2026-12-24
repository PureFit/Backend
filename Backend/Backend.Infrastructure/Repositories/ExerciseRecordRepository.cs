using Backend.Application.Repositories;
using Backend.Core.Entities.TrainingRelated;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public class ExerciseRecordRepository : IExerciseRecordRepository
{
    private readonly AppDbContext _db;

    public ExerciseRecordRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<UserExerciseRecord>> GetByExerciseAsync(Guid userInfoId, Guid exerciseId)
    {
        return await _db.UserExerciseRecords
            .Where(r => r.UserInfoId == userInfoId && r.ExerciseId == exerciseId)
            .OrderByDescending(r => r.Date)
            .ToListAsync();
    }

    public async Task<UserExerciseRecord?> GetBestByExerciseAsync(Guid userInfoId, Guid exerciseId)
    {
        return await _db.UserExerciseRecords
            .Where(r => r.UserInfoId == userInfoId && r.ExerciseId == exerciseId)
            .OrderByDescending(r => r.EstimatedOneRepMaxKg ?? r.AchievedWeightKg ?? 0)
            .FirstOrDefaultAsync();
    }

    public async Task<List<UserExerciseRecord>> GetTopByWeightAsync(Guid userInfoId, int n = 3)
    {
        var all = await _db.UserExerciseRecords
            .Include(r => r.Exercise)
            .Where(r => r.UserInfoId == userInfoId && r.AchievedWeightKg != null)
            .OrderByDescending(r => r.AchievedWeightKg)
            .ToListAsync();

        return all
            .GroupBy(r => r.ExerciseId)
            .Select(g => g.First())
            .OrderByDescending(r => r.AchievedWeightKg)
            .Take(n)
            .ToList();
    }

    public async Task AddRangeAsync(List<UserExerciseRecord> records)
    {
        await _db.UserExerciseRecords.AddRangeAsync(records);
        await _db.SaveChangesAsync();
    }
}
