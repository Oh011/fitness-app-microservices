using Shared.Results;

namespace NotificationService.Application.Dtos;

public sealed record NotificationDto(
    Guid Id,
    long UserId,
    string Type,
    string Title,
    string Message,
    string? ReferenceCode,
    bool IsRead,
    DateTime CreatedAtUtc,
    DateTime? ReadAtUtc);

public sealed record NotificationPageDto(
    IReadOnlyList<NotificationDto> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int UnreadCount);

public interface INotificationService
{
    Task<Result<NotificationPageDto>> GetNotificationsAsync(
        long userId,
        bool unreadOnly = false,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default);

    Task<Result<NotificationDto>> MarkAsReadAsync(long userId, Guid notificationId, CancellationToken ct = default);
}
