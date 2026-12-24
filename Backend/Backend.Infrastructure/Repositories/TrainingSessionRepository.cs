using Backend.Application.Repositories;
using Backend.Core.Entities.TrainingRelated;
using Backend.Core.Enums;
using Backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Backend.Infrastructure.Repositories;

public class TrainingSessionRepository : ITrainingSessionRepository
{
    private readonly AppDbContext _db;

    public TrainingSessionRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Guid> CreateAsync(TrainingSession session)
    {
        await _db.TrainingSessions.AddAsync(session);
        await _db.SaveChangesAsync();
        return session.Id;
    }

    public async Task<TrainingSession?> GetByIdAsync(Guid sessionId, Guid userInfoId)
    {
        return await _db.TrainingSessions
            .Include(s => s.TrainingSet)
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserInfoId == userInfoId);
    }

    public async Task UpdateAsync(TrainingSession session)
    {
        _db.TrainingSessions.Update(session);
        await _db.SaveChangesAsync();
    }

    public async Task<(List<TrainingSession> Items, int TotalCount)> GetHistoryAsync(
        Guid userInfoId, int page, int pageSize)
    {
        var query = _db.TrainingSessions
            .Include(s => s.TrainingSet)
            .Where(s => s.UserInfoId == userInfoId)
            .OrderByDescending(s => s.Start);

        var total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public async Task<List<TrainingSession>> GetRecentCompletedForUsersAsync(IEnumerable<Guid> userInfoIds, int days = 7, int limit = 20)
    {
        var ids = userInfoIds.ToList();
        var since = DateTime.UtcNow.AddDays(-days);
        return await _db.TrainingSessions
            .Include(s => s.UserInfo).ThenInclude(ui => ui.User)
            .Include(s => s.TrainingSet).ThenInclude(ts => ts.SetBlocks).ThenInclude(b => b.ExerciseEntries)
            .Include(s => s.PlanTraining).ThenInclude(pt => pt!.TrainingSet).ThenInclude(ts => ts.SetBlocks).ThenInclude(b => b.ExerciseEntries)
            .Where(s => ids.Contains(s.UserInfoId)
                     && s.Status == SessionStatus.Completed
                     && s.End >= since)
            .OrderByDescending(s => s.End)
            .Take(limit)
            .ToListAsync();
    }

    public async Task<TrainingSession?> GetActiveBySetAsync(Guid trainingSetId, Guid userInfoId)
    {
        return await _db.TrainingSessions
            .Include(s => s.TrainingSet)
            .FirstOrDefaultAsync(s => s.TrainingSetId == trainingSetId
                                    && s.UserInfoId == userInfoId
                                    && s.Status == SessionStatus.InProgress);
    }
}
