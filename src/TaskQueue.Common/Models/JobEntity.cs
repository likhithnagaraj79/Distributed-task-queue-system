namespace TaskQueue.Common.Models;

public class JobEntity
{
    public Guid   Id         { get; set; } = Guid.NewGuid();
    public string JobType    { get; set; } = string.Empty;
    public string Payload    { get; set; } = string.Empty;
    public JobStatus Status  { get; set; } = JobStatus.Pending;
    public int    RetryCount { get; set; }
    public int    MaxRetries { get; set; } = 3;
    public int    Priority   { get; set; }
    public string? Error     { get; set; }
    public string? WorkerId  { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
