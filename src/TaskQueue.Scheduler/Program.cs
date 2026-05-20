using TaskQueue.Common.Data;
using TaskQueue.Common.Extensions;
using TaskQueue.Scheduler.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddGrpc();
builder.Services.AddTaskQueueInfrastructure(builder.Configuration);

var app = builder.Build();

app.MapGrpcService<SchedulerGrpcService>();
app.MapGet("/", () => "TaskQueue Scheduler gRPC service");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
    var queue = scope.ServiceProvider.GetRequiredService<TaskQueue.Common.Queue.IJobQueue>();
    await queue.EnsureConsumerGroupAsync();
}

app.Run();
