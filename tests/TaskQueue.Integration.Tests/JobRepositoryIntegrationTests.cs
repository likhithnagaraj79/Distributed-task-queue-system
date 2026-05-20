using FluentAssertions;
using TaskQueue.Common.Models;
using TaskQueue.Integration.Tests.Infrastructure;

namespace TaskQueue.Integration.Tests;

[Collection("Integration")]
public class JobRepositoryIntegrationTests(IntegrationTestFixture fixture) : IClassFixture<IntegrationTestFixture>
{
    [Fact]
    public async Task CreateAndRetrieve_RoundTrip()
    {
        var job = new JobEntity
        {
            JobType    = "email.send",
            Payload    = """{"to":"user@example.com"}""",
            MaxRetries = 3,
        };

        var created = await fixture.Repository.CreateAsync(job);
        var fetched = await fixture.Repository.GetByIdAsync(created.Id);

        fetched.Should().NotBeNull();
        fetched!.JobType.Should().Be("email.send");
        fetched.Status.Should().Be(JobStatus.Pending);
    }

    [Fact]
    public async Task UpdateStatusAsync_ChangesStatus()
    {
        var job = new JobEntity { JobType = "data.process", Payload = "{}" };
        await fixture.Repository.CreateAsync(job);

        await fixture.Repository.UpdateStatusAsync(job.Id, JobStatus.Running, "worker-1");

        var updated = await fixture.Repository.GetByIdAsync(job.Id);
        updated!.Status.Should().Be(JobStatus.Running);
        updated.WorkerId.Should().Be("worker-1");
    }

    [Fact]
    public async Task FullJobLifecycle_PendingToCompleted()
    {
        var job = new JobEntity { JobType = "email.send", Payload = "{}" };
        await fixture.Repository.CreateAsync(job);

        await fixture.Repository.UpdateStatusAsync(job.Id, JobStatus.Running,   "worker-1");
        await fixture.Repository.UpdateStatusAsync(job.Id, JobStatus.Completed, "worker-1");

        var final = await fixture.Repository.GetByIdAsync(job.Id);
        final!.Status.Should().Be(JobStatus.Completed);
    }

    [Fact]
    public async Task WorkerRegistrationAndHeartbeat()
    {
        const string workerId = "integration-worker-1";
        await fixture.Repository.RegisterWorkerAsync(workerId);

        await fixture.Repository.UpdateWorkerHeartbeatAsync(workerId, isBusy: true);
        await fixture.Repository.IncrementWorkerJobCountAsync(workerId);

        var workers = await fixture.Repository.GetActiveWorkersAsync();
        var worker  = workers.FirstOrDefault(w => w.WorkerId == workerId);

        worker.Should().NotBeNull();
        worker!.Status.Should().Be("busy");
        worker.JobsProcessed.Should().Be(1);
    }
}
