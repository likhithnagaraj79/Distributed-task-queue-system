namespace TaskQueue.Common.Models;

public class WorkerEntity
{
    public string   WorkerId      { get; set; } = string.Empty;
    public string   Status        { get; set; } = "idle";
    public int      JobsProcessed { get; set; }
    public DateTime LastHeartbeat { get; set; } = DateTime.UtcNow;
    public DateTime RegisteredAt  { get; set; } = DateTime.UtcNow;
}
