using Microsoft.EntityFrameworkCore;
using TaskQueue.Common.Data;
using TaskQueue.Common.Models;

namespace TaskQueue.Common.Repository;

public class JobRepository(AppDbContext db) : IJobRepository
{
    public async Task<JobEntity> CreateAsync(JobEntity job, CancellationToken ct = default)
    {
        db.Jobs.Add(job);
        await db.SaveChangesAsync(ct);
        return job;
    }

    public Task<JobEntity?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Jobs.AsNoTracking().FirstOrDefaultAsync(j => j.Id == id, ct);

    public async Task UpdateStatusAsync(Guid id, JobStatus status, string? workerId = null, string? error = null, CancellationToken ct = default)
    {
        await db.Jobs
            .Where(j => j.Id == id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.Status,    status)
                .SetProperty(e => e.UpdatedAt, DateTime.UtcNow)
                .SetProperty(e => e.WorkerId,  e => workerId ?? e.WorkerId)
                .SetProperty(e => e.Error,     e => error    ?? e.Error),
            ct);
    }

    public async Task<bool> CancelAsync(Guid id, CancellationToken ct = default)
    {
        var job = await db.Jobs.FindAsync([id], ct);
        if (job is null || (job.Status != JobStatus.Pending && job.Status != JobStatus.Failed))
            return false;

        job.Status    = JobStatus.Cancelled;
        job.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public Task<IReadOnlyList<JobEntity>> GetRecentAsync(int limit = 100, CancellationToken ct = default) =>
        db.Jobs.AsNoTracking()
            .OrderByDescending(j => j.CreatedAt)
            .Take(limit)
            .ToListAsync(ct)
            .ContinueWith<IReadOnlyList<JobEntity>>(t => t.Result, ct);

    public async Task RegisterWorkerAsync(string workerId, CancellationToken ct = default)
    {
        var existing = await db.Workers.FindAsync([workerId], ct);
        if (existing is null)
        {
            db.Workers.Add(new WorkerEntity { WorkerId = workerId });
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task UpdateWorkerHeartbeatAsync(string workerId, bool isBusy, CancellationToken ct = default)
    {
        await db.Workers
            .Where(w => w.WorkerId == workerId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(w => w.LastHeartbeat, DateTime.UtcNow)
                .SetProperty(w => w.Status, isBusy ? "busy" : "idle"),
            ct);
    }

    public async Task IncrementWorkerJobCountAsync(string workerId, CancellationToken ct = default)
    {
        await db.Workers
            .Where(w => w.WorkerId == workerId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(w => w.JobsProcessed, w => w.JobsProcessed + 1),
            ct);
    }

    public Task<IReadOnlyList<WorkerEntity>> GetActiveWorkersAsync(CancellationToken ct = default)
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-2);
        return db.Workers.AsNoTracking()
            .Where(w => w.LastHeartbeat > cutoff)
            .ToListAsync(ct)
            .ContinueWith<IReadOnlyList<WorkerEntity>>(t => t.Result, ct);
    }
}
