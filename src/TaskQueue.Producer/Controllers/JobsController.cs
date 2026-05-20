using Microsoft.AspNetCore.Mvc;
using TaskQueue.Common.Repository;
using TaskQueue.Producer.DTOs;
using TaskQueue.Scheduler.Grpc;

namespace TaskQueue.Producer.Controllers;

[ApiController]
[Route("api/[controller]")]
public class JobsController(
    SchedulerService.SchedulerServiceClient scheduler,
    IJobRepository repo) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CreateJobResponse>> Enqueue(
        [FromBody] CreateJobRequest request,
        CancellationToken ct)
    {
        var reply = await scheduler.EnqueueJobAsync(new EnqueueJobRequest
        {
            JobType    = request.JobType,
            Payload    = request.Payload,
            MaxRetries = request.MaxRetries,
            Priority   = request.Priority,
        }, cancellationToken: ct);

        return Accepted(new CreateJobResponse(reply.JobId, reply.Status));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<JobStatusResponse>> GetStatus(Guid id, CancellationToken ct)
    {
        var job = await repo.GetByIdAsync(id, ct);
        if (job is null) return NotFound();

        return Ok(new JobStatusResponse(
            job.Id.ToString(),
            job.JobType,
            job.Status.ToString(),
            job.RetryCount,
            job.Error,
            job.WorkerId,
            job.CreatedAt,
            job.UpdatedAt
        ));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var reply = await scheduler.CancelJobAsync(
            new CancelJobRequest { JobId = id.ToString() },
            cancellationToken: ct);

        return reply.Success ? NoContent() : Conflict(new { reply.Message });
    }
}
