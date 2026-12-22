namespace NotificationService.Domain.Entities;

public enum NotificationType
{
    Achievement = 1,
    Subscription = 2,
    System = 3
}

public sealed class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public long UserId { get; set; }
    public NotificationType Type { get; set; } = NotificationType.System;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? ReferenceCode { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAtUtc { get; set; }

    public void MarkAsRead()
    {
        if (IsRead)
            return;

        IsRead = true;
        ReadAtUtc = DateTime.UtcNow;
    }
}
