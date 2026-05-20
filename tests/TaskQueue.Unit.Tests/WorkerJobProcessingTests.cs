using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TaskQueue.Common.Models;
using TaskQueue.Common.Queue;
using TaskQueue.Common.Repository;
using TaskQueue.Worker;
using TaskQueue.Worker.Handlers;

namespace TaskQueue.Unit.Tests;

public class WorkerJobProcessingTests
{
    private readonly Mock<IJobQueue>       _queueMock = new();
    private readonly Mock<IJobRepository>  _repoMock  = new();
    private readonly Mock<IJobHandler>     _handlerMock = new();
    private readonly IServiceScopeFactory  _scopeFactory;

    public WorkerJobProcessingTests()
    {
        _handlerMock.Setup(h => h.JobType).Returns("email.send");

        var services = new ServiceCollection();
        services.AddSingleton(_repoMock.Object);
        var sp = services.BuildServiceProvider();

        var scopeMock = new Mock<IServiceScope>();
        scopeMock.Setup(s => s.ServiceProvider).Returns(sp);

        var factoryMock = new Mock<IServiceScopeFactory>();
        factoryMock.Setup(f => f.CreateScope()).Returns(scopeMock.Object);
        _scopeFactory = factoryMock.Object;
    }

    private Worker.Worker BuildWorker(IConfiguration? config = null)
    {
        config ??= new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Worker:Concurrency"] = "1" })
            .Build();

        return new Worker.Worker(
            "test-worker",
            _queueMock.Object,
            _scopeFactory,
            [_handlerMock.Object],
            NullLogger<Worker.Worker>.Instance,
            config);
    }

    [Fact]
    public async Task Worker_AcknowledgesAndCompletes_OnSuccess()
    {
        var message = new JobMessage("msg-1", Guid.NewGuid(), "email.send", "{}", 0, 3);
        var callCount = 0;

        _queueMock
            .Setup(q => q.DequeueAsync("test-worker", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => callCount++ == 0 ? message : null);

        _handlerMock
            .Setup(h => h.ExecuteAsync("{}", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        var worker = BuildWorker();
        try { await worker.StartAsync(cts.Token); await Task.Delay(500, cts.Token); }
        catch (OperationCanceledException) { }
        finally { cts.Cancel(); await worker.StopAsync(CancellationToken.None); }

        _queueMock.Verify(q => q.AcknowledgeAsync("msg-1", It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        _repoMock.Verify(r => r.UpdateStatusAsync(
            message.JobId, JobStatus.Completed, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
    }

    [Fact]
    public async Task Worker_ReEnqueues_OnFailureWithinRetryLimit()
    {
        var message = new JobMessage("msg-1", Guid.NewGuid(), "email.send", "{}", RetryCount: 1, MaxRetries: 3);
        var callCount = 0;

        _queueMock
            .Setup(q => q.DequeueAsync("test-worker", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => callCount++ == 0 ? message : null);

        _handlerMock
            .Setup(h => h.ExecuteAsync("{}", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Transient failure"));

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        var worker = BuildWorker();
        try { await worker.StartAsync(cts.Token); await Task.Delay(1500, cts.Token); }
        catch (OperationCanceledException) { }
        finally { cts.Cancel(); await worker.StopAsync(CancellationToken.None); }

        _queueMock.Verify(q => q.EnqueueAsync(
            It.Is<JobMessage>(m => m.RetryCount == 2),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    [Fact]
    public async Task Worker_MovesToDlq_WhenMaxRetriesExceeded()
    {
        var message = new JobMessage("msg-1", Guid.NewGuid(), "email.send", "{}", RetryCount: 3, MaxRetries: 3);
        var callCount = 0;

        _queueMock
            .Setup(q => q.DequeueAsync("test-worker", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => callCount++ == 0 ? message : null);

        _handlerMock
            .Setup(h => h.ExecuteAsync("{}", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Permanent failure"));

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        var worker = BuildWorker();
        try { await worker.StartAsync(cts.Token); await Task.Delay(1500, cts.Token); }
        catch (OperationCanceledException) { }
        finally { cts.Cancel(); await worker.StopAsync(CancellationToken.None); }

        _queueMock.Verify(q => q.MoveToDeadLetterAsync(
            It.Is<JobMessage>(m => m.JobId == message.JobId),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);

        _repoMock.Verify(r => r.UpdateStatusAsync(
            message.JobId, JobStatus.DeadLetter, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
    }
}
