using DailyTasks.Domain.Enums;

namespace DailyTasks.Api.Dtos;

public record TagDto(int Id, string Name);

/// <summary>A task as shown on the Home (today) screen, with computed counters.</summary>
public record TaskTodayDto(
    int Id,
    string Title,
    string? Description,
    DateTime StartAt,
    RecurrenceType Recurrence,
    bool IsCompleted,
    DateTime? CompletedAt,
    int DayCount,
    int Streak,
    IReadOnlyList<TagDto> Tags);

public record HistoryItemDto(
    int TaskId,
    string Title,
    string? Description,
    RecurrenceType Recurrence,
    string Status,
    DateTime? CompletedAt,
    DateTime StartAt,
    IReadOnlyList<TagDto> Tags);

public record HistoryDayDto(DateOnly Date, IReadOnlyList<HistoryItemDto> Items);

public record CalendarDayDto(DateOnly Date, int CompletedCount);
