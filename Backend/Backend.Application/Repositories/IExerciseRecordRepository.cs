using Backend.Core.Entities.TrainingRelated;

namespace Backend.Application.Repositories
{
    public interface IExerciseRecordRepository
    {
        Task<List<UserExerciseRecord>> GetByExerciseAsync(Guid userInfoId, Guid exerciseId);
        Task<UserExerciseRecord?> GetBestByExerciseAsync(Guid userInfoId, Guid exerciseId);
        Task AddRangeAsync(List<UserExerciseRecord> records);
        Task<List<UserExerciseRecord>> GetTopByWeightAsync(Guid userInfoId, int n = 3);
    }
}
