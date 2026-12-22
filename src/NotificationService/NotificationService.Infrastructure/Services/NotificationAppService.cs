using Microsoft.EntityFrameworkCore;
using NotificationService.Application.Dtos;
using NotificationService.Domain.Entities;
using NotificationService.Infrastructure.Persistence;
using Shared.Results;

namespace NotificationService.Infrastructure.Services;

public sealed class NotificationAppService : INotificationService
{
    private readonly NotificationDbContext _dbContext;

    public NotificationAppService(NotificationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Result<NotificationPageDto>> GetNotificationsAsync(
        long userId,
        bool unreadOnly = false,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var baseQuery = _dbContext.Notifications
            .AsNoTracking()
            .Where(x => x.UserId == userId);

        var unreadCount = await baseQuery.CountAsync(x => !x.IsRead, ct);

        if (unreadOnly)
            baseQuery = baseQuery.Where(x => !x.IsRead);

        var totalCount = await baseQuery.CountAsync(ct);

        var items = await baseQuery
            .OrderByDescending(x => x.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => Map(x))
            .ToListAsync(ct);

        return Result<NotificationPageDto>.Success(
            new NotificationPageDto(items, page, pageSize, totalCount, unreadCount));
    }

    public async Task<Result<NotificationDto>> MarkAsReadAsync(
        long userId,
        Guid notificationId,
        CancellationToken ct = default)
    {
        var notification = await _dbContext.Notifications
            .FirstOrDefaultAsync(x => x.Id == notificationId, ct);

        if (notification is null)
            return Result<NotificationDto>.NotFound("Notification not found.");

        if (notification.UserId != userId)
            return Result<NotificationDto>.Forbidden("You do not have access to this notification.");

        notification.MarkAsRead();
        await _dbContext.SaveChangesAsync(ct);

        return Result<NotificationDto>.Success(Map(notification), "Notification marked as read.");
    }

    private static NotificationDto Map(Notification n) => new(
        n.Id, n.UserId, n.Type.ToString(), n.Title, n.Message, n.ReferenceCode, n.IsRead, n.CreatedAtUtc, n.ReadAtUtc);
}
