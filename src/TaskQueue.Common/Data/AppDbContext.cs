using Microsoft.EntityFrameworkCore;
using TaskQueue.Common.Models;

namespace TaskQueue.Common.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<JobEntity>    Jobs    => Set<JobEntity>();
    public DbSet<WorkerEntity> Workers => Set<WorkerEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<JobEntity>(e =>
        {
            e.HasKey(j => j.Id);
            e.Property(j => j.Status).HasConversion<string>();
            e.Property(j => j.CreatedAt).HasDefaultValueSql("NOW()");
            e.Property(j => j.UpdatedAt).HasDefaultValueSql("NOW()");
            e.HasIndex(j => j.Status);
            e.HasIndex(j => j.CreatedAt);
            e.HasIndex(j => j.JobType);
        });

        modelBuilder.Entity<WorkerEntity>(e =>
        {
            e.HasKey(w => w.WorkerId);
        });
    }
}
