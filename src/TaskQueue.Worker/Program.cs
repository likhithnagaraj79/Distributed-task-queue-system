using TaskQueue.Common.Extensions;
using TaskQueue.Worker;
using TaskQueue.Worker.Handlers;
using TaskQueue.Worker.Services;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddTaskQueueInfrastructure(builder.Configuration);

var workerId = $"{Environment.MachineName}-{Guid.NewGuid():N}"[..24];

builder.Services.AddSingleton<IJobHandler, EmailJobHandler>();
builder.Services.AddSingleton<IJobHandler, DataProcessingJobHandler>();

builder.Services.AddHostedService(sp => new Worker(
    workerId,
    sp.GetRequiredService<TaskQueue.Common.Queue.IJobQueue>(),
    sp.GetRequiredService<IServiceScopeFactory>(),
    sp.GetServices<IJobHandler>(),
    sp.GetRequiredService<ILogger<Worker>>(),
    sp.GetRequiredService<IConfiguration>()));

builder.Services.AddHostedService(sp => new HeartbeatService(
    workerId,
    sp.GetRequiredService<IServiceScopeFactory>(),
    sp.GetRequiredService<ILogger<HeartbeatService>>()));

var host = builder.Build();
host.Run();
