using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TaskQueue.Common.Data;
using TaskQueue.Common.Models;
using TaskQueue.Common.Repository;

namespace TaskQueue.Unit.Tests;

public class JobRepositoryTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly JobRepository _repo;

    public JobRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db   = new AppDbContext(options);
        _repo = new JobRepository(_db);
    }

    [Fact]
    public async Task CreateAsync_PersistsJob()
    {
        var job = new JobEntity { JobType = "email.send", Payload = "{}" };

        var result = await _repo.CreateAsync(job);

        result.Id.Should().NotBeEmpty();
        (await _db.Jobs.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenNotFound()
    {
        var result = await _repo.GetByIdAsync(Guid.NewGuid());
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsJob_WhenExists()
    {
        var job = new JobEntity { JobType = "data.process", Payload = "{}" };
        await _repo.CreateAsync(job);

        var result = await _repo.GetByIdAsync(job.Id);

        result.Should().NotBeNull();
        result!.JobType.Should().Be("data.process");
    }

    [Fact]
    public async Task CancelAsync_ReturnsFalse_WhenJobIsRunning()
    {
        var job = new JobEntity { JobType = "email.send", Payload = "{}", Status = JobStatus.Running };
        await _repo.CreateAsync(job);

        var cancelled = await _repo.CancelAsync(job.Id);

        cancelled.Should().BeFalse();
    }

    [Fact]
    public async Task CancelAsync_ReturnsTrue_WhenJobIsPending()
    {
        var job = new JobEntity { JobType = "email.send", Payload = "{}", Status = JobStatus.Pending };
        await _repo.CreateAsync(job);

        var cancelled = await _repo.CancelAsync(job.Id);

        cancelled.Should().BeTrue();
        var updated = await _db.Jobs.FindAsync(job.Id);
        updated!.Status.Should().Be(JobStatus.Cancelled);
    }

    [Fact]
    public async Task GetRecentAsync_ReturnsInDescendingOrder()
    {
        for (int i = 0; i < 5; i++)
        {
            await _repo.CreateAsync(new JobEntity
            {
                JobType   = "email.send",
                Payload   = "{}",
                CreatedAt = DateTime.UtcNow.AddMinutes(-i),
            });
        }

        var results = await _repo.GetRecentAsync(5);

        results.Should().HaveCount(5);
        results.Should().BeInDescendingOrder(j => j.CreatedAt);
    }

    [Fact]
    public async Task RegisterWorkerAsync_CreatesWorker_WhenNotExists()
    {
        await _repo.RegisterWorkerAsync("worker-1");

        var worker = await _db.Workers.FindAsync("worker-1");
        worker.Should().NotBeNull();
        worker!.Status.Should().Be("idle");
    }

    [Fact]
    public async Task RegisterWorkerAsync_IsIdempotent()
    {
        await _repo.RegisterWorkerAsync("worker-1");
        await _repo.RegisterWorkerAsync("worker-1");

        (await _db.Workers.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task GetActiveWorkersAsync_FiltersOutStaleWorkers()
    {
        await _db.Workers.AddRangeAsync(
            new WorkerEntity { WorkerId = "fresh",  LastHeartbeat = DateTime.UtcNow },
            new WorkerEntity { WorkerId = "stale",  LastHeartbeat = DateTime.UtcNow.AddMinutes(-5) }
        );
        await _db.SaveChangesAsync();

        var active = await _repo.GetActiveWorkersAsync();

        active.Should().HaveCount(1);
        active[0].WorkerId.Should().Be("fresh");
    }

    public void Dispose() => _db.Dispose();
}
