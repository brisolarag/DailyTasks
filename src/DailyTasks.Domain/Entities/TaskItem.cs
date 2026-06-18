using DailyTasks.Domain.Enums;

namespace DailyTasks.Domain.Entities;

/// <summary>
/// A task the user wants to get done. Depending on <see cref="Recurrence"/> it either
/// rolls over day after day until completed (OneOff) or shows up every day (Daily).
/// </summary>
public class TaskItem
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>Date and time the task starts being relevant (first day it shows up).</summary>
    public DateTime StartAt { get; set; }

    public RecurrenceType Recurrence { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// When set, the task stops showing up from this moment on. Used to stop a daily
    /// habit without losing its history. Null means active.
    /// </summary>
    public DateTime? ArchivedAt { get; set; }

    public ICollection<Tag> Tags { get; set; } = new List<Tag>();

    public ICollection<TaskCompletion> Completions { get; set; } = new List<TaskCompletion>();
}
