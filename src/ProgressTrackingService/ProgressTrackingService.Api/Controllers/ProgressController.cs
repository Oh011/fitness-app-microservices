using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProgressTrackingService.Application.Abstractions;
using ProgressTrackingService.Application.Dtos;
using Shared.Constants;
using Shared.Errors;
using Shared.Responses;
using Shared.Results;

namespace ProgressTrackingService.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/progress")]
public sealed class ProgressController : ControllerBase
{
    private readonly IProgressTrackingService _service;

    public ProgressController(IProgressTrackingService service)
    {
        _service = service;
    }

    [HttpPost("workouts")]
    public async Task<ActionResult<ApiResponse<LogWorkoutResponse>>> LogWorkout(
        [FromBody] LogWorkoutRequest request,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(ApiResponse<LogWorkoutResponse>.Unauthorized("Invalid user identifier."));

        var result = await _service.LogWorkoutAsync(userId, request, ct);
        return ToActionResult(result);
    }

    [HttpPost("weight")]
    public async Task<ActionResult<ApiResponse<WeightEntryDto>>> LogWeight(
        [FromBody] LogWeightRequest request,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(ApiResponse<WeightEntryDto>.Unauthorized("Invalid user identifier."));

        var result = await _service.LogWeightAsync(userId, request, ct);
        return ToActionResult(result);
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<ProgressOverviewDto>>> GetMyProgress(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(ApiResponse<ProgressOverviewDto>.Unauthorized("Invalid user identifier."));

        var result = await _service.GetProgressAsync(userId, ct);
        return ToActionResult(result);
    }

    [HttpGet("{userId:long}")]
    public async Task<ActionResult<ApiResponse<ProgressOverviewDto>>> GetProgressByUser(long userId, CancellationToken ct)
    {
        var result = await _service.GetProgressAsync(userId, ct);
        return ToActionResult(result);
    }

    [HttpGet("weight-history/{userId:long}")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<WeightEntryDto>>>> GetWeightHistory(long userId, CancellationToken ct)
    {
        var result = await _service.GetWeightHistoryAsync(userId, ct);
        return ToActionResult(result);
    }

    [HttpGet("achievements")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<UserAchievementDto>>>> GetAchievements(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(ApiResponse<IReadOnlyList<UserAchievementDto>>.Unauthorized("Invalid user identifier."));

        var result = await _service.GetAchievementsAsync(userId, ct);
        return ToActionResult(result);
    }

    [HttpGet("stats/{userId:long}")]
    public async Task<ActionResult<ApiResponse<ProgressStatsDto>>> GetStats(long userId, CancellationToken ct)
    {
        var result = await _service.GetStatsAsync(userId, ct);
        return ToActionResult(result);
    }

    private bool TryGetUserId(out long userId)
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? User.FindFirstValue("sub")
                    ?? Request.Headers[ServiceHeaders.UserId].FirstOrDefault();

        return long.TryParse(claim, out userId);
    }

    private ActionResult<ApiResponse<T>> ToActionResult<T>(Result<T> result)
    {
        if (result.IsSuccess)
        {
            return result.Status == SuccessType.Created
                ? StatusCode(201, ApiResponse<T>.Created(result.Value, result.Message))
                : Ok(ApiResponse<T>.Ok(result.Value, result.Message));
        }

        return result.Error switch
        {
            ErrorType.NotFound => NotFound(ApiResponse<T>.NotFound(result.Message)),
            ErrorType.Validation => BadRequest(ApiResponse<T>.Validation(result.ValidationErrors, result.Message)),
            ErrorType.Conflict => Conflict(ApiResponse<T>.Conflict(result.Message)),
            ErrorType.Unauthorized => Unauthorized(ApiResponse<T>.Unauthorized(result.Message)),
            ErrorType.Forbidden => StatusCode(403, ApiResponse<T>.Forbidden(result.Message)),
            ErrorType.Infrastructure => StatusCode(503, ApiResponse<T>.Infrastructure(result.Message)),
            _ => StatusCode(500, ApiResponse<T>.Internal(result.Message))
        };
    }
}
