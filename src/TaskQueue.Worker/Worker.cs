using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Polly;
using Polly.Retry;
using TaskQueue.Common.Models;
using TaskQueue.Common.Queue;
using TaskQueue.Common.Repository;
using TaskQueue.Worker.Handlers;

namespace TaskQueue.Worker;

// Concurrent job processor using System.Threading.Channels as an internal buffer.
// One producer task reads from Redis Streams → N consumer tasks execute handlers.
public class Worker(
    string workerId,
    IJobQueue queue,
    IServiceScopeFactory scopeFactory,
    IEnumerable<IJobHandler> handlers,
    ILogger<Worker> logger,
    IConfiguration config) : BackgroundService
{
    private readonly int _concurrency = config.GetValue("Worker:Concurrency", 4);
    private readonly ResiliencePipeline _retryPipeline = new ResiliencePipelineBuilder()
        .AddRetry(new RetryStrategyOptions
        {
            MaxRetryAttempts = 2,
            Delay            = TimeSpan.FromMilliseconds(200),
            BackoffType      = DelayBackoffType.Exponential,
            UseJitter        = true,
        })
        .Build();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await queue.EnsureConsumerGroupAsync(stoppingToken);

        using var scope = scopeFactory.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IJobRepository>()
            .RegisterWorkerAsync(workerId, stoppingToken);

        logger.LogInformation("Worker {WorkerId} started with concurrency={Concurrency}", workerId, _concurrency);

        var channel = Channel.CreateBounded<JobMessage>(new BoundedChannelOptions(_concurrency * 2)
        {
            FullMode       = BoundedChannelFullMode.Wait,
            SingleWriter   = true,
            SingleReader   = false,
        });

        var consumers = Enumerable.Range(0, _concurrency)
            .Select(_ => ConsumeAsync(channel.Reader, stoppingToken))
            .ToArray();

        await ProduceAsync(channel.Writer, stoppingToken);

        channel.Writer.Complete();
        await Task.WhenAll(consumers);
    }

    private async Task ProduceAsync(ChannelWriter<JobMessage> writer, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var message = await queue.DequeueAsync(workerId, ct);
                if (message is not null)
                    await writer.WriteAsync(message, ct);
                else
                    await Task.Delay(200, ct);
            }
            catch (OperationCanceledException) { break; }
            catch (Exception ex)
            {
                logger.LogError(ex, "Dequeue error on worker {WorkerId}", workerId);
                await Task.Delay(1000, ct);
            }
        }
    }

    private async Task ConsumeAsync(ChannelReader<JobMessage> reader, CancellationToken ct)
    {
        await foreach (var message in reader.ReadAllAsync(ct))
        {
            await ProcessJobAsync(message, ct);
        }
    }

    private async Task ProcessJobAsync(JobMessage message, CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IJobRepository>();

        await repo.UpdateStatusAsync(message.JobId, JobStatus.Running, workerId, ct: ct);

        var handler = handlers.FirstOrDefault(h => h.JobType == message.JobType);
        if (handler is null)
        {
            logger.LogWarning("No handler registered for job type '{JobType}'", message.JobType);
            await MoveToFailureAsync(message, $"No handler for '{message.JobType}'", repo, ct);
            return;
        }

        try
        {
            await _retryPipeline.ExecuteAsync(
                async token => await handler.ExecuteAsync(message.Payload, token), ct);

            await queue.AcknowledgeAsync(message.MessageId, ct);
            await repo.UpdateStatusAsync(message.JobId, JobStatus.Completed, workerId, ct: ct);
            await repo.IncrementWorkerJobCountAsync(workerId, ct);

            logger.LogInformation("Job {JobId} completed", message.JobId);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Job {JobId} failed (retry {Retry}/{Max})",
                message.JobId, message.RetryCount, message.MaxRetries);
            await MoveToFailureAsync(message, ex.Message, repo, ct);
        }
    }

    private async Task MoveToFailureAsync(JobMessage message, string error, IJobRepository repo, CancellationToken ct)
    {
        if (message.RetryCount >= message.MaxRetries)
        {
            await queue.MoveToDeadLetterAsync(message, error, ct);
            await repo.UpdateStatusAsync(message.JobId, JobStatus.DeadLetter, workerId, error, ct);
            logger.LogError("Job {JobId} exhausted retries → DLQ", message.JobId);
        }
        else
        {
            await queue.AcknowledgeAsync(message.MessageId, ct);
            await queue.EnqueueAsync(message with { RetryCount = message.RetryCount + 1, MessageId = string.Empty }, ct);
            await repo.UpdateStatusAsync(message.JobId, JobStatus.Pending, workerId, error, ct);
        }
    }
}
