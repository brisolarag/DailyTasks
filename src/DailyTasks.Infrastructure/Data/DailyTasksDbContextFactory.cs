using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DailyTasks.Infrastructure.Data;

/// <summary>
/// Lets the EF Core tools (dotnet ef migrations / database update) create the context
/// at design time without having to boot the whole API.
/// </summary>
public class DailyTasksDbContextFactory : IDesignTimeDbContextFactory<DailyTasksDbContext>
{
    public DailyTasksDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<DailyTasksDbContext>()
            .UseSqlite("Data Source=dailytasks.db")
            .Options;

        return new DailyTasksDbContext(options);
    }
}
