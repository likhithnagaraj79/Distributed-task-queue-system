using System.ComponentModel.DataAnnotations;

namespace TaskQueue.Producer.DTOs;

public record CreateJobRequest(
    [Required, MinLength(1)] string JobType,
    [Required] string Payload,
    [Range(0, 10)] int MaxRetries = 3,
    [Range(0, 9)]  int Priority   = 0
);

public record CreateJobResponse(string JobId, string Status);

public record JobStatusResponse(
    string   JobId,
    string   JobType,
    string   Status,
    int      RetryCount,
    string?  Error,
    string?  WorkerId,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
