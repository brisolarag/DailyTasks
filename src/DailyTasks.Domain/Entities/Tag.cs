namespace DailyTasks.Domain.Entities;

/// <summary>
/// A label that can be attached to many tasks and used to filter the history.
/// </summary>
public class Tag
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
}
