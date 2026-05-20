using System.Text.Json;

namespace TaskQueue.Worker.Handlers;

public class EmailJobHandler(ILogger<EmailJobHandler> logger) : IJobHandler
{
    public string JobType => "email.send";

    public async Task ExecuteAsync(string payload, CancellationToken ct)
    {
        var msg = JsonSerializer.Deserialize<EmailPayload>(payload)
            ?? throw new ArgumentException("Invalid email payload");

        logger.LogInformation("Sending email to {To}: {Subject}", msg.To, msg.Subject);
        await Task.Delay(Random.Shared.Next(50, 200), ct);
        logger.LogInformation("Email sent to {To}", msg.To);
    }

    private record EmailPayload(string To, string Subject, string Body = "");
}
