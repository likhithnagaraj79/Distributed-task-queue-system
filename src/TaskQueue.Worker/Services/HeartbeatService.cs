using Microsoft.Extensions.DependencyInjection;
using TaskQueue.Common.Repository;

namespace TaskQueue.Worker.Services;

public class HeartbeatService(
    string workerId,
    IServiceScopeFactory scopeFactory,
    ILogger<HeartbeatService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var repo = scope.ServiceProvider.GetRequiredService<IJobRepository>();
                await repo.UpdateWorkerHeartbeatAsync(workerId, isBusy: false, stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Heartbeat failed for worker {WorkerId}", workerId);
            }

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }
}
