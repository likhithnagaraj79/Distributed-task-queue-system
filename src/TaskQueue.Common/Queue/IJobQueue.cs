using TaskQueue.Common.Models;

namespace TaskQueue.Common.Queue;

public interface IJobQueue
{
    Task EnsureConsumerGroupAsync(CancellationToken ct = default);
    Task EnqueueAsync(JobMessage message, CancellationToken ct = default);
    Task<JobMessage?> DequeueAsync(string consumerId, CancellationToken ct = default);
    Task AcknowledgeAsync(string messageId, CancellationToken ct = default);
    Task MoveToDeadLetterAsync(JobMessage message, string error, CancellationToken ct = default);
    Task<long> GetQueueDepthAsync(CancellationToken ct = default);
    Task<long> GetDlqDepthAsync(CancellationToken ct = default);
}
