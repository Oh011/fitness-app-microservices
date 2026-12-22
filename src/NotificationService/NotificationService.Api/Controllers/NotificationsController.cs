using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NotificationService.Application.Dtos;
using Shared.Constants;
using Shared.Errors;
using Shared.Responses;
using Shared.Results;

namespace NotificationService.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/notifications")]
public sealed class NotificationsController : ControllerBase
{
    private readonly INotificationService _service;

    public NotificationsController(INotificationService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<NotificationPageDto>>> GetNotifications(
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(ApiResponse<NotificationPageDto>.Unauthorized("Invalid user identifier."));

        var result = await _service.GetNotificationsAsync(userId, unreadOnly, page, pageSize, ct);
        return ToActionResult(result);
    }

    [HttpPut("{id:guid}/read")]
    public async Task<ActionResult<ApiResponse<NotificationDto>>> MarkAsRead(Guid id, CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(ApiResponse<NotificationDto>.Unauthorized("Invalid user identifier."));

        var result = await _service.MarkAsReadAsync(userId, id, ct);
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
