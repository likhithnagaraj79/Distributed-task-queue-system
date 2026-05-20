namespace TaskQueue.Common.Models;

public record JobMessage(
    string MessageId,
    Guid   JobId,
    string JobType,
    string Payload,
    int    RetryCount,
    int    MaxRetries
);
