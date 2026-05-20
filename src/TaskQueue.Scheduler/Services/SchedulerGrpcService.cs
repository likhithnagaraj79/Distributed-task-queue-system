using Grpc.Core;
using TaskQueue.Common.Models;
using TaskQueue.Common.Queue;
using TaskQueue.Common.Repository;
using TaskQueue.Scheduler.Grpc;

namespace TaskQueue.Scheduler.Services;

public class SchedulerGrpcService(
    IJobRepository repo,
    IJobQueue queue,
    ILogger<SchedulerGrpcService> logger) : SchedulerService.SchedulerServiceBase
{
    public override async Task<EnqueueJobResponse> EnqueueJob(
        EnqueueJobRequest request, ServerCallContext context)
    {
        var job = new JobEntity
        {
            JobType    = request.JobType,
            Payload    = request.Payload,
            MaxRetries = request.MaxRetries > 0 ? request.MaxRetries : 3,
            Priority   = request.Priority,
        };

        await repo.CreateAsync(job, context.CancellationToken);

        await queue.EnqueueAsync(new JobMessage(
            MessageId:  string.Empty,
            JobId:      job.Id,
            JobType:    job.JobType,
            Payload:    job.Payload,
            RetryCount: 0,
            MaxRetries: job.MaxRetries
        ), context.CancellationToken);

        logger.LogInformation("Scheduled job {JobId} ({JobType})", job.Id, job.JobType);
        return new EnqueueJobResponse { JobId = job.Id.ToString(), Status = "queued" };
    }

    public override async Task<CancelJobResponse> CancelJob(
        CancelJobRequest request, ServerCallContext context)
    {
        if (!Guid.TryParse(request.JobId, out var id))
            return new CancelJobResponse { Success = false, Message = "Invalid job ID format" };

        var cancelled = await repo.CancelAsync(id, context.CancellationToken);
        return new CancelJobResponse
        {
            Success = cancelled,
            Message = cancelled ? "Cancelled" : "Job not found or already terminal",
        };
    }

    public override async Task<GetJobStatusResponse> GetJobStatus(
        GetJobStatusRequest request, ServerCallContext context)
    {
        if (!Guid.TryParse(request.JobId, out var id))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid job ID"));

        var job = await repo.GetByIdAsync(id, context.CancellationToken)
            ?? throw new RpcException(new Status(StatusCode.NotFound, $"Job {request.JobId} not found"));

        return new GetJobStatusResponse
        {
            JobId      = job.Id.ToString(),
            Status     = job.Status.ToString(),
            RetryCount = job.RetryCount,
            Error      = job.Error ?? string.Empty,
            CreatedAt  = job.CreatedAt.ToString("O"),
            UpdatedAt  = job.UpdatedAt.ToString("O"),
        };
    }

    public override async Task<ListWorkersResponse> ListWorkers(
        ListWorkersRequest request, ServerCallContext context)
    {
        var workers = await repo.GetActiveWorkersAsync(context.CancellationToken);
        var response = new ListWorkersResponse();
        response.Workers.AddRange(workers.Select(w => new WorkerInfo
        {
            WorkerId      = w.WorkerId,
            Status        = w.Status,
            JobsProcessed = w.JobsProcessed,
            LastHeartbeat = w.LastHeartbeat.ToString("O"),
        }));
        return response;
    }

    public override async Task<GetQueueDepthResponse> GetQueueDepth(
        GetQueueDepthRequest request, ServerCallContext context)
    {
        var depth = await queue.GetQueueDepthAsync(context.CancellationToken);
        return new GetQueueDepthResponse { Depth = depth };
    }
}
