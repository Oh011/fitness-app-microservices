using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Constants;
using Shared.Errors;
using Shared.Responses;
using Shared.Results;
using SubscriptionService.Application.Dtos;

namespace SubscriptionService.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/subscription")]
public sealed class SubscriptionController : ControllerBase
{
    private readonly ISubscriptionService _service;

    public SubscriptionController(ISubscriptionService service)
    {
        _service = service;
    }

    [HttpGet("status/{userId:long}")]
    public async Task<ActionResult<ApiResponse<SubscriptionStatusDto>>> GetStatus(long userId, CancellationToken ct)
    {
        var result = await _service.GetStatusAsync(userId, ct);
        return ToActionResult(result);
    }

    [HttpPost("upgrade")]
    public async Task<ActionResult<ApiResponse<SubscriptionStatusDto>>> Upgrade(
        [FromBody] UpgradeSubscriptionRequest request,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(ApiResponse<SubscriptionStatusDto>.Unauthorized("Invalid user identifier."));

        var result = await _service.UpgradeAsync(userId, request, ct);
        return ToActionResult(result);
    }

    [HttpPost("cancel")]
    public async Task<ActionResult<ApiResponse<SubscriptionStatusDto>>> Cancel(
        [FromBody] CancelSubscriptionRequest request,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(ApiResponse<SubscriptionStatusDto>.Unauthorized("Invalid user identifier."));

        var result = await _service.CancelAsync(userId, request, ct);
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
            return Ok(ApiResponse<T>.Ok(result.Value, result.Message));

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
