using TaskQueue.Common.Models;

namespace TaskQueue.Common.Repository;

public interface IJobRepository
{
    Task<JobEntity> CreateAsync(JobEntity job, CancellationToken ct = default);
    Task<JobEntity?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task UpdateStatusAsync(Guid id, JobStatus status, string? workerId = null, string? error = null, CancellationToken ct = default);
    Task<IReadOnlyList<JobEntity>> GetRecentAsync(int limit = 100, CancellationToken ct = default);
    Task<bool> CancelAsync(Guid id, CancellationToken ct = default);

    Task RegisterWorkerAsync(string workerId, CancellationToken ct = default);
    Task UpdateWorkerHeartbeatAsync(string workerId, bool isBusy, CancellationToken ct = default);
    Task IncrementWorkerJobCountAsync(string workerId, CancellationToken ct = default);
    Task<IReadOnlyList<WorkerEntity>> GetActiveWorkersAsync(CancellationToken ct = default);
}
