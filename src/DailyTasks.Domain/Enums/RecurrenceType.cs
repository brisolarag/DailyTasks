namespace DailyTasks.Domain.Enums;

/// <summary>
/// Defines how a task behaves over time.
/// </summary>
public enum RecurrenceType
{
    /// <summary>
    /// A single task that keeps rolling over to the next day until it is completed.
    /// </summary>
    OneOff = 0,

    /// <summary>
    /// A recurring habit that shows up every day and can be completed once per day.
    /// </summary>
    Daily = 1
}
