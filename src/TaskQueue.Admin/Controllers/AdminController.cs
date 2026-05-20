using Microsoft.AspNetCore.Mvc;
using TaskQueue.Common.Queue;
using TaskQueue.Common.Repository;
using TaskQueue.Scheduler.Grpc;

namespace TaskQueue.Admin.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdminController(
    IJobRepository repo,
    IJobQueue queue,
    SchedulerService.SchedulerServiceClient scheduler) : ControllerBase
{
    [HttpGet("queue")]
    public async Task<IActionResult> GetQueueStats(CancellationToken ct)
    {
        var depth    = await queue.GetQueueDepthAsync(ct);
        var dlqDepth = await queue.GetDlqDepthAsync(ct);
        return Ok(new { depth, dlqDepth });
    }

    [HttpGet("jobs")]
    public async Task<IActionResult> ListJobs([FromQuery] int limit = 100, CancellationToken ct = default)
    {
        var jobs = await repo.GetRecentAsync(limit, ct);
        return Ok(jobs.Select(j => new
        {
            id         = j.Id,
            jobType    = j.JobType,
            status     = j.Status.ToString(),
            retryCount = j.RetryCount,
            maxRetries = j.MaxRetries,
            workerId   = j.WorkerId,
            error      = j.Error,
            createdAt  = j.CreatedAt,
            updatedAt  = j.UpdatedAt,
        }));
    }

    [HttpGet("workers")]
    public async Task<IActionResult> ListWorkers(CancellationToken ct)
    {
        var workers = await repo.GetActiveWorkersAsync(ct);
        return Ok(workers.Select(w => new
        {
            workerId      = w.WorkerId,
            status        = w.Status,
            jobsProcessed = w.JobsProcessed,
            lastHeartbeat = w.LastHeartbeat,
        }));
    }

    [HttpPost("jobs/{id:guid}/cancel")]
    public async Task<IActionResult> CancelJob(Guid id, CancellationToken ct)
    {
        var reply = await scheduler.CancelJobAsync(
            new CancelJobRequest { JobId = id.ToString() },
            cancellationToken: ct);

        return reply.Success ? NoContent() : Conflict(new { reply.Message });
    }

    [HttpGet("jobs/{id:guid}")]
    public async Task<IActionResult> GetJob(Guid id, CancellationToken ct)
    {
        var job = await repo.GetByIdAsync(id, ct);
        return job is null ? NotFound() : Ok(job);
    }
}
