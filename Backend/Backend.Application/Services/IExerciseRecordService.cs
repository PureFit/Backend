using Backend.Application.Common;
using Backend.Application.DTOs.Records;

namespace Backend.Application.Services;

public interface IExerciseRecordService
{
    Task<BaseResponse<List<ExerciseRecordSummaryDto>>> SaveBatchAsync(Guid userId, SaveExerciseRecordsRequest request);
    Task<BaseResponse<ExerciseRecordSummaryDto>> GetSummaryAsync(Guid userId, Guid exerciseId);
    Task<BaseResponse<List<ExerciseRecordDto>>> GetHistoryAsync(Guid userId, Guid exerciseId);
    Task<BaseResponse<List<TopExerciseRecordDto>>> GetTopRecordsAsync(Guid userId, int n = 3);
}
