using TaskQueue.Common.Data;
using TaskQueue.Common.Extensions;
using TaskQueue.Scheduler.Grpc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddTaskQueueInfrastructure(builder.Configuration);

builder.Services.AddGrpcClient<SchedulerService.SchedulerServiceClient>(o =>
    o.Address = new Uri(builder.Configuration["Grpc:SchedulerUrl"]!));

builder.Services.AddHealthChecks()
    .AddNpgSql(builder.Configuration.GetConnectionString("Postgres")!)
    .AddRedis(builder.Configuration.GetConnectionString("Redis")!);

var app = builder.Build();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapControllers();
app.MapHealthChecks("/healthz");
app.MapHealthChecks("/healthz/ready");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
}

app.Run();
