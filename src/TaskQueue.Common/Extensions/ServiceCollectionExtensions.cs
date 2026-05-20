using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using TaskQueue.Common.Data;
using TaskQueue.Common.Queue;
using TaskQueue.Common.Repository;

namespace TaskQueue.Common.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddTaskQueueInfrastructure(
        this IServiceCollection services,
        IConfiguration config)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(config.GetConnectionString("Postgres")));

        services.AddDbContextFactory<AppDbContext>(options =>
            options.UseNpgsql(config.GetConnectionString("Postgres")));

        services.AddSingleton<IConnectionMultiplexer>(_ =>
            ConnectionMultiplexer.Connect(config.GetConnectionString("Redis")!));

        services.AddScoped<IJobRepository, JobRepository>();
        services.AddSingleton<IJobQueue, RedisJobQueue>();

        return services;
    }
}
