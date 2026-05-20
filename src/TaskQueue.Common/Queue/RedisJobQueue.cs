using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using TaskQueue.Common.Models;

namespace TaskQueue.Common.Queue;

public class RedisJobQueue(IConnectionMultiplexer redis, ILogger<RedisJobQueue> logger) : IJobQueue
{
    private const string StreamKey    = "taskqueue:jobs";
    private const string DlqStreamKey = "taskqueue:dlq";
    private const string GroupName    = "workers";

    public async Task EnsureConsumerGroupAsync(CancellationToken ct = default)
    {
        var db = redis.GetDatabase();
        try
        {
            await db.StreamCreateConsumerGroupAsync(StreamKey, GroupName, StreamPosition.NewMessages, createStream: true);
        }
        catch (RedisException ex) when (ex.Message.Contains("BUSYGROUP"))
        {
            // Group already exists
        }
    }

    public async Task EnqueueAsync(JobMessage message, CancellationToken ct = default)
    {
        var db = redis.GetDatabase();
        await db.StreamAddAsync(StreamKey,
        [
            new NameValueEntry("job_id",      message.JobId.ToString()),
            new NameValueEntry("job_type",    message.JobType),
            new NameValueEntry("payload",     message.Payload),
            new NameValueEntry("retry_count", message.RetryCount.ToString()),
            new NameValueEntry("max_retries", message.MaxRetries.ToString()),
        ]);
        logger.LogDebug("Enqueued job {JobId} ({JobType}) retry={Retry}", message.JobId, message.JobType, message.RetryCount);
    }

    public async Task<JobMessage?> DequeueAsync(string consumerId, CancellationToken ct = default)
    {
        var db = redis.GetDatabase();
        var entries = await db.StreamReadGroupAsync(StreamKey, GroupName, consumerId, count: 1);
        if (entries.Length == 0) return null;

        var entry  = entries[0];
        var values = entry.Values.ToDictionary(v => v.Name.ToString(), v => v.Value.ToString());

        return new JobMessage(
            MessageId:  entry.Id!,
            JobId:      Guid.Parse(values["job_id"]),
            JobType:    values["job_type"],
            Payload:    values["payload"],
            RetryCount: int.Parse(values.GetValueOrDefault("retry_count", "0")),
            MaxRetries: int.Parse(values.GetValueOrDefault("max_retries", "3"))
        );
    }

    public async Task AcknowledgeAsync(string messageId, CancellationToken ct = default)
    {
        var db = redis.GetDatabase();
        await db.StreamAcknowledgeAsync(StreamKey, GroupName, messageId);
    }

    public async Task MoveToDeadLetterAsync(JobMessage message, string error, CancellationToken ct = default)
    {
        var db = redis.GetDatabase();
        await db.StreamAddAsync(DlqStreamKey,
        [
            new NameValueEntry("job_id",      message.JobId.ToString()),
            new NameValueEntry("job_type",    message.JobType),
            new NameValueEntry("payload",     message.Payload),
            new NameValueEntry("retry_count", message.RetryCount.ToString()),
            new NameValueEntry("error",       error),
            new NameValueEntry("failed_at",   DateTime.UtcNow.ToString("O")),
        ]);
        await db.StreamAcknowledgeAsync(StreamKey, GroupName, message.MessageId);
        logger.LogWarning("Moved job {JobId} to DLQ after {Retries} retries: {Error}", message.JobId, message.RetryCount, error);
    }

    public async Task<long> GetQueueDepthAsync(CancellationToken ct = default)
    {
        var db = redis.GetDatabase();
        if (!await db.KeyExistsAsync(StreamKey)) return 0;
        var info = await db.StreamInfoAsync(StreamKey);
        return info.Length;
    }

    public async Task<long> GetDlqDepthAsync(CancellationToken ct = default)
    {
        var db = redis.GetDatabase();
        if (!await db.KeyExistsAsync(DlqStreamKey)) return 0;
        var info = await db.StreamInfoAsync(DlqStreamKey);
        return info.Length;
    }
}
