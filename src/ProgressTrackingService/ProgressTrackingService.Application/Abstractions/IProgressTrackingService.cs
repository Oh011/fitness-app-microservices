using Shared.Results;
using ProgressTrackingService.Application.Dtos;

namespace ProgressTrackingService.Application.Abstractions;

public interface IProgressTrackingService
{
    Task<Result<LogWorkoutResponse>> LogWorkoutAsync(long userId, LogWorkoutRequest request, CancellationToken ct = default);
    Task<Result<WeightEntryDto>> LogWeightAsync(long userId, LogWeightRequest request, CancellationToken ct = default);
    Task<Result<ProgressOverviewDto>> GetProgressAsync(long userId, CancellationToken ct = default);
    Task<Result<IReadOnlyList<WeightEntryDto>>> GetWeightHistoryAsync(long userId, CancellationToken ct = default);
    Task<Result<IReadOnlyList<UserAchievementDto>>> GetAchievementsAsync(long userId, CancellationToken ct = default);
    Task<Result<ProgressStatsDto>> GetStatsAsync(long userId, CancellationToken ct = default);
}
