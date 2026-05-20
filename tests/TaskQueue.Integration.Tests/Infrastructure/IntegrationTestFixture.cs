using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using StackExchange.Redis;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;
using TaskQueue.Common.Data;
using TaskQueue.Common.Queue;
using TaskQueue.Common.Repository;

namespace TaskQueue.Integration.Tests.Infrastructure;

public class IntegrationTestFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .Build();

    private readonly RedisContainer _redis = new RedisBuilder()
        .WithImage("redis:7-alpine")
        .Build();

    public AppDbContext      DbContext   { get; private set; } = null!;
    public IJobRepository    Repository  { get; private set; } = null!;
    public IJobQueue         Queue       { get; private set; } = null!;
    public IConnectionMultiplexer Redis  { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _redis.StartAsync());

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        DbContext  = new AppDbContext(options);
        Repository = new JobRepository(DbContext);

        await DbContext.Database.EnsureCreatedAsync();

        Redis = await ConnectionMultiplexer.ConnectAsync(_redis.GetConnectionString());
        Queue = new RedisJobQueue(Redis, NullLogger<RedisJobQueue>.Instance);
        await Queue.EnsureConsumerGroupAsync();
    }

    public async Task DisposeAsync()
    {
        await DbContext.DisposeAsync();
        Redis.Dispose();
        await Task.WhenAll(_postgres.DisposeAsync().AsTask(), _redis.DisposeAsync().AsTask());
    }
}
