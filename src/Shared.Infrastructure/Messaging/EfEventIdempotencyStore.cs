using Microsoft.EntityFrameworkCore;
using Shared.Abstractions;

namespace Shared.Infrastructure.Messaging;

/// <summary>
/// EF Core-backed idempotency store that works with any service DbContext containing
/// a <see cref="DbSet{ProcessedMessage}"/> (configured via <see cref="ProcessedMessageConfiguration"/>).
/// </summary>
public sealed class EfEventIdempotencyStore<TDbContext> : IEventIdempotencyStore
    where TDbContext : DbContext
{
    private readonly TDbContext _dbContext;

    public EfEventIdempotencyStore(TDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> HasProcessedAsync(
        Guid eventId,
        string consumerName,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Set<ProcessedMessage>()
            .AsNoTracking()
            .AnyAsync(
                x => x.EventId == eventId && x.ConsumerName == consumerName,
                cancellationToken);
    }

    public Task MarkProcessedAsync(
        Guid eventId,
        string consumerName,
        CancellationToken cancellationToken = default)
    {
        _dbContext.Set<ProcessedMessage>().Add(new ProcessedMessage
        {
            EventId = eventId,
            ConsumerName = consumerName,
            ProcessedAtUtc = DateTime.UtcNow
        });

        return Task.CompletedTask;
    }
}
