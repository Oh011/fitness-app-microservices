using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Constants;
using Shared.Errors;
using Shared.Responses;
using Shared.Results;
using UserProfileService.Application.Abstractions;
using UserProfileService.Application.Dtos;

namespace UserProfileService.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/profile")]
public sealed class ProfileController : ControllerBase
{
    private readonly IUserProfileService _profileService;

    public ProfileController(IUserProfileService profileService)
    {
        _profileService = profileService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<UserProfileDto>>> GetProfile(CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(ApiResponse<UserProfileDto>.Unauthorized("Invalid user identifier."));

        var result = await _profileService.GetProfileAsync(userId, ct);
        return ToActionResult(result);
    }

    [HttpPut]
    public async Task<ActionResult<ApiResponse<UserProfileDto>>> UpdateProfile(
        [FromBody] UpdateProfileRequest request,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(ApiResponse<UserProfileDto>.Unauthorized("Invalid user identifier."));

        var result = await _profileService.UpdateProfileAsync(userId, request, ct);
        return ToActionResult(result);
    }

    [HttpPost("picture")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<ActionResult<ApiResponse<ProfilePictureUploadResult>>> UploadPicture(
        IFormFile file,
        CancellationToken ct)
    {
        if (!TryGetUserId(out var userId))
            return Unauthorized(ApiResponse<ProfilePictureUploadResult>.Unauthorized("Invalid user identifier."));

        if (file is null)
            return BadRequest(ApiResponse<ProfilePictureUploadResult>.Validation(null, "Image file is required."));

        await using var stream = file.OpenReadStream();
        var result = await _profileService.UploadProfilePictureAsync(
            userId, stream, file.FileName, file.ContentType, file.Length, ct);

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
