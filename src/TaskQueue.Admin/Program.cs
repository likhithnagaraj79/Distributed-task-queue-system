using TaskQueue.Common.Extensions;
using TaskQueue.Scheduler.Grpc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddTaskQueueInfrastructure(builder.Configuration);

builder.Services.AddGrpcClient<SchedulerService.SchedulerServiceClient>(o =>
    o.Address = new Uri(builder.Configuration["Grpc:SchedulerUrl"]!));

var app = builder.Build();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapControllers();

app.Run();
