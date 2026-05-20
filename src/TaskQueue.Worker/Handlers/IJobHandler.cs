namespace TaskQueue.Worker.Handlers;

public interface IJobHandler
{
    string JobType { get; }
    Task ExecuteAsync(string payload, CancellationToken ct);
}
