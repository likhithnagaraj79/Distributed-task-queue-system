using FluentAssertions;
using Grpc.Core;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TaskQueue.Common.Models;
using TaskQueue.Common.Queue;
using TaskQueue.Common.Repository;
using TaskQueue.Scheduler.Grpc;
using TaskQueue.Scheduler.Services;

namespace TaskQueue.Unit.Tests;

public class SchedulerGrpcServiceTests
{
    private readonly Mock<IJobRepository> _repoMock = new();
    private readonly Mock<IJobQueue>      _queueMock = new();
    private readonly SchedulerGrpcService _sut;
    private static readonly ServerCallContext Context = TestServerCallContext.Create();

    public SchedulerGrpcServiceTests()
    {
        _sut = new SchedulerGrpcService(
            _repoMock.Object,
            _queueMock.Object,
            NullLogger<SchedulerGrpcService>.Instance);
    }

    [Fact]
    public async Task EnqueueJob_PersistsAndPublishes()
    {
        _repoMock
            .Setup(r => r.CreateAsync(It.IsAny<JobEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((JobEntity j, CancellationToken _) => j);

        var request = new EnqueueJobRequest { JobType = "email.send", Payload = "{}", MaxRetries = 3 };
        var response = await _sut.EnqueueJob(request, Context);

        response.Status.Should().Be("queued");
        Guid.TryParse(response.JobId, out _).Should().BeTrue();

        _repoMock.Verify(r => r.CreateAsync(
            It.Is<JobEntity>(j => j.JobType == "email.send"),
            It.IsAny<CancellationToken>()), Times.Once);

        _queueMock.Verify(q => q.EnqueueAsync(
            It.Is<JobMessage>(m => m.JobType == "email.send"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CancelJob_ReturnsSuccess_WhenRepoReturnsTrue()
    {
        var jobId = Guid.NewGuid();
        _repoMock
            .Setup(r => r.CancelAsync(jobId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var response = await _sut.CancelJob(
            new CancelJobRequest { JobId = jobId.ToString() }, Context);

        response.Success.Should().BeTrue();
    }

    [Fact]
    public async Task CancelJob_ReturnsFalse_WhenJobNotFound()
    {
        var jobId = Guid.NewGuid();
        _repoMock
            .Setup(r => r.CancelAsync(jobId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var response = await _sut.CancelJob(
            new CancelJobRequest { JobId = jobId.ToString() }, Context);

        response.Success.Should().BeFalse();
    }

    [Fact]
    public async Task CancelJob_ReturnsFalse_WhenJobIdIsInvalid()
    {
        var response = await _sut.CancelJob(
            new CancelJobRequest { JobId = "not-a-guid" }, Context);

        response.Success.Should().BeFalse();
        _repoMock.Verify(r => r.CancelAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetJobStatus_ThrowsNotFound_WhenJobMissing()
    {
        _repoMock
            .Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((JobEntity?)null);

        var act = () => _sut.GetJobStatus(
            new GetJobStatusRequest { JobId = Guid.NewGuid().ToString() }, Context);

        await act.Should().ThrowAsync<RpcException>()
            .Where(e => e.StatusCode == StatusCode.NotFound);
    }

    [Fact]
    public async Task GetJobStatus_ReturnsStatus_WhenJobExists()
    {
        var job = new JobEntity { JobType = "email.send", Status = JobStatus.Completed };
        _repoMock
            .Setup(r => r.GetByIdAsync(job.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(job);

        var response = await _sut.GetJobStatus(
            new GetJobStatusRequest { JobId = job.Id.ToString() }, Context);

        response.Status.Should().Be("Completed");
    }
}

// Minimal test double for gRPC ServerCallContext
file static class TestServerCallContext
{
    public static ServerCallContext Create() =>
        new TestCallContext();

    private sealed class TestCallContext : ServerCallContext
    {
        protected override string MethodCore => "test";
        protected override string HostCore   => "localhost";
        protected override string PeerCore   => "localhost";
        protected override DateTime DeadlineCore => DateTime.MaxValue;
        protected override Metadata RequestHeadersCore => [];
        protected override CancellationToken CancellationTokenCore => CancellationToken.None;
        protected override Metadata ResponseTrailersCore => [];
        protected override Status StatusCore { get; set; }
        protected override WriteOptions? WriteOptionsCore { get; set; }
        protected override AuthContext AuthContextCore => new("", []);
        protected override ContextPropagationToken CreatePropagationTokenCore(ContextPropagationOptions? options) => throw new NotImplementedException();
        protected override Task WriteResponseHeadersAsyncCore(Metadata responseHeaders) => Task.CompletedTask;
    }
}
