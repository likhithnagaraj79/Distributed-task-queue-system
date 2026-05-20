namespace TaskQueue.Common.Models;

public enum JobStatus
{
    Pending,
    Running,
    Completed,
    Failed,
    Cancelled,
    DeadLetter
}
