using System.Text.Json;

namespace TaskQueue.Worker.Handlers;

public class DataProcessingJobHandler(ILogger<DataProcessingJobHandler> logger) : IJobHandler
{
    public string JobType => "data.process";

    public async Task ExecuteAsync(string payload, CancellationToken ct)
    {
        var job = JsonSerializer.Deserialize<DataPayload>(payload)
            ?? throw new ArgumentException("Invalid data processing payload");

        logger.LogInformation("Processing dataset {DatasetId} ({RecordCount} records)", job.DatasetId, job.RecordCount);
        await Task.Delay(job.RecordCount * 2, ct);
        logger.LogInformation("Processed dataset {DatasetId}", job.DatasetId);
    }

    private record DataPayload(string DatasetId, int RecordCount);
}
