using DailyTasks.Domain.Enums;

namespace DailyTasks.Api.Dtos;

public record CreateTaskRequest(
    string Title,
    string? Description,
    DateTime StartAt,
    RecurrenceType Recurrence,
    List<string>? Tags);

public record UpdateTaskRequest(
    string Title,
    string? Description,
    DateTime StartAt,
    RecurrenceType Recurrence,
    List<string>? Tags);

public record SetCompletionRequest(bool Completed, DateOnly? Date);

public record HistoryQuery(DateOnly? From, DateOnly? To, string? Status, string? Tag);
