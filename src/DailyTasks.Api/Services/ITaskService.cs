using DailyTasks.Api.Dtos;

namespace DailyTasks.Api.Services;

public interface ITaskService
{
    Task<TaskTodayDto> CreateAsync(CreateTaskRequest request, CancellationToken ct);

    Task<TaskTodayDto?> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken ct);

    Task<bool> DeleteAsync(int id, CancellationToken ct);

    Task<IReadOnlyList<TaskTodayDto>> GetTodayAsync(DateOnly date, CancellationToken ct);

    Task<bool> SetCompletionAsync(int id, DateOnly date, bool completed, CancellationToken ct);

    Task<IReadOnlyList<HistoryDayDto>> GetHistoryAsync(HistoryQuery query, CancellationToken ct);

    Task<IReadOnlyList<CalendarDayDto>> GetCalendarAsync(int year, int month, CancellationToken ct);

    Task<IReadOnlyList<TagDto>> GetTagsAsync(CancellationToken ct);
}
