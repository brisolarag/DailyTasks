namespace DailyTasks.Domain.Entities;

/// <summary>
/// Records that a task was completed on a specific day. This is the single source of
/// truth for "what was done on day X", powering both the history and the calendar.
/// A OneOff task has at most one completion; a Daily task has one per day it was done.
/// </summary>
public class TaskCompletion
{
    public int Id { get; set; }

    public int TaskItemId { get; set; }

    public TaskItem TaskItem { get; set; } = null!;

    /// <summary>The day this completion counts for.</summary>
    public DateOnly Date { get; set; }

    /// <summary>Exact moment the task was marked as done.</summary>
    public DateTime CompletedAt { get; set; }
}
