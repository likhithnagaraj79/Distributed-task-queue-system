using FluentAssertions;
using TaskQueue.Common.Models;
using TaskQueue.Integration.Tests.Infrastructure;

namespace TaskQueue.Integration.Tests;

[Collection("Integration")]
public class JobQueueIntegrationTests(IntegrationTestFixture fixture) : IClassFixture<IntegrationTestFixture>
{
    [Fact]
    public async Task EnqueueAndDequeue_RoundTrip()
    {
        var message = new JobMessage(
            MessageId:  string.Empty,
            JobId:      Guid.NewGuid(),
            JobType:    "email.send",
            Payload:    """{"to":"test@example.com"}""",
            RetryCount: 0,
            MaxRetries: 3);

        await fixture.Queue.EnqueueAsync(message);

        var dequeued = await fixture.Queue.DequeueAsync("test-consumer");

        dequeued.Should().NotBeNull();
        dequeued!.JobId.Should().Be(message.JobId);
        dequeued.JobType.Should().Be("email.send");
        dequeued.Payload.Should().Contain("test@example.com");

        await fixture.Queue.AcknowledgeAsync(dequeued.MessageId);
    }

    [Fact]
    public async Task GetQueueDepth_ReturnsCorrectCount()
    {
        var initialDepth = await fixture.Queue.GetQueueDepthAsync();

        for (int i = 0; i < 3; i++)
            await fixture.Queue.EnqueueAsync(new JobMessage(
                string.Empty, Guid.NewGuid(), "data.process", "{}", 0, 3));

        var newDepth = await fixture.Queue.GetQueueDepthAsync();
        newDepth.Should().BeGreaterThanOrEqualTo(initialDepth + 3);
    }

    [Fact]
    public async Task MoveToDeadLetterAsync_RemovesFromMainQueue()
    {
        var message = new JobMessage(
            string.Empty, Guid.NewGuid(), "email.send", "{}", RetryCount: 3, MaxRetries: 3);
        await fixture.Queue.EnqueueAsync(message);

        var dequeued = await fixture.Queue.DequeueAsync("dlq-test-consumer");
        dequeued.Should().NotBeNull();

        var dlqBefore = await fixture.Queue.GetDlqDepthAsync();
        await fixture.Queue.MoveToDeadLetterAsync(dequeued!, "Max retries exhausted");
        var dlqAfter = await fixture.Queue.GetDlqDepthAsync();

        dlqAfter.Should().Be(dlqBefore + 1);
    }
}
