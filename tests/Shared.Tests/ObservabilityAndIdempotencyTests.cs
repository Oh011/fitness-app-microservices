using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Shared.Constants;
using Shared.Infrastructure.Messaging;
using Shared.Infrastructure.Observability;
using Xunit;

namespace Shared.Tests;

public class ObservabilityAndIdempotencyTests
{
    private sealed class TestDbContext : DbContext
    {
        public TestDbContext(DbContextOptions<TestDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfiguration(new ProcessedMessageConfiguration());
        }
    }

    [Fact]
    public async Task CorrelationIdMiddleware_ShouldPreserveIncomingHeader_AndEchoOnResponse()
    {
        var context = new DefaultHttpContext();
        context.Request.Headers[CorrelationConstants.HeaderName] = "incoming-cid-001";
        string? observedDuringRequest = null;

        var middleware = new CorrelationIdMiddleware(_ =>
        {
            observedDuringRequest = CorrelationContext.Current;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);

        observedDuringRequest.Should().Be("incoming-cid-001");
        context.Response.Headers[CorrelationConstants.HeaderName].ToString().Should().Be("incoming-cid-001");
        CorrelationContext.Current.Should().BeNull();
    }

    [Fact]
    public async Task CorrelationIdMiddleware_ShouldGenerateHeader_WhenMissing()
    {
        var context = new DefaultHttpContext();
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);

        context.Response.Headers[CorrelationConstants.HeaderName].ToString().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task CorrelationIdDelegatingHandler_ShouldForwardActiveCorrelationId()
    {
        HttpRequestMessage? captured = null;
        var handler = new CorrelationIdDelegatingHandler
        {
            InnerHandler = new StubHttpMessageHandler(req =>
            {
                captured = req;
                return new HttpResponseMessage(HttpStatusCode.OK);
            })
        };

        CorrelationContext.Current = "outbound-cid-777";
        try
        {
            using var client = new HttpClient(handler);
            await client.GetAsync("http://localhost/test");
        }
        finally
        {
            CorrelationContext.Current = null;
        }

        captured.Should().NotBeNull();
        captured!.Headers.GetValues(CorrelationConstants.HeaderName).Should().ContainSingle("outbound-cid-777");
    }

    [Fact]
    public async Task EfEventIdempotencyStore_ShouldDetectAlreadyProcessedEventsPerConsumer()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new TestDbContext(options);
        var store = new EfEventIdempotencyStore<TestDbContext>(db);
        var eventId = Guid.NewGuid();

        (await store.HasProcessedAsync(eventId, "ConsumerA")).Should().BeFalse();

        await store.MarkProcessedAsync(eventId, "ConsumerA");
        await db.SaveChangesAsync();

        (await store.HasProcessedAsync(eventId, "ConsumerA")).Should().BeTrue();
        (await store.HasProcessedAsync(eventId, "ConsumerB")).Should().BeFalse();
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        {
            _responder = responder;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(_responder(request));
    }
}
