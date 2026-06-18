using DailyTasks.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DailyTasks.Infrastructure.Data;

public class DailyTasksDbContext : DbContext
{
    public DailyTasksDbContext(DbContextOptions<DailyTasksDbContext> options) : base(options)
    {
    }

    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<TaskCompletion> Completions => Set<TaskCompletion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TaskItem>(entity =>
        {
            entity.Property(t => t.Title).IsRequired().HasMaxLength(200);
            entity.Property(t => t.Description).HasMaxLength(2000);
            entity.HasIndex(t => t.StartAt);
        });

        modelBuilder.Entity<Tag>(entity =>
        {
            entity.Property(t => t.Name).IsRequired().HasMaxLength(50);
            entity.HasIndex(t => t.Name).IsUnique();
        });

        modelBuilder.Entity<TaskCompletion>(entity =>
        {
            // A task can only be completed once per day.
            entity.HasIndex(c => new { c.TaskItemId, c.Date }).IsUnique();

            entity.HasOne(c => c.TaskItem)
                  .WithMany(t => t.Completions)
                  .HasForeignKey(c => c.TaskItemId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
