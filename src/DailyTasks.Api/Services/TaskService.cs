using DailyTasks.Api.Dtos;
using DailyTasks.Domain.Entities;
using DailyTasks.Domain.Enums;
using DailyTasks.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace DailyTasks.Api.Services;

public class TaskService : ITaskService
{
    private const string StatusCompleted = "Completed";
    private const string StatusPending = "Pending";

    private readonly DailyTasksDbContext _db;

    public TaskService(DailyTasksDbContext db) => _db = db;

    public async Task<TaskTodayDto> CreateAsync(CreateTaskRequest request, CancellationToken ct)
    {
        var task = new TaskItem
        {
            Title = request.Title.Trim(),
            Description = Clean(request.Description),
            StartAt = request.StartAt,
            Recurrence = request.Recurrence,
            CreatedAt = DateTime.Now,
            Tags = await ResolveTagsAsync(request.Tags, ct)
        };

        _db.Tasks.Add(task);
        await _db.SaveChangesAsync(ct);

        return MapToday(task, DateOnly.FromDateTime(DateTime.Now));
    }

    public async Task<TaskTodayDto?> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken ct)
    {
        var task = await _db.Tasks
            .Include(t => t.Tags)
            .Include(t => t.Completions)
            .FirstOrDefaultAsync(t => t.Id == id, ct);

        if (task is null) return null;

        task.Title = request.Title.Trim();
        task.Description = Clean(request.Description);
        task.StartAt = request.StartAt;
        task.Recurrence = request.Recurrence;

        task.Tags.Clear();
        foreach (var tag in await ResolveTagsAsync(request.Tags, ct))
            task.Tags.Add(tag);

        await _db.SaveChangesAsync(ct);
        return MapToday(task, DateOnly.FromDateTime(DateTime.Now));
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var task = await _db.Tasks.FindAsync(new object?[] { id }, ct);
        if (task is null) return false;

        _db.Tasks.Remove(task);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<TaskTodayDto>> GetTodayAsync(DateOnly date, CancellationToken ct)
    {
        var dayAfter = date.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var tasks = await _db.Tasks
            .Include(t => t.Tags)
            .Include(t => t.Completions)
            .Where(t => t.StartAt < dayAfter && t.ArchivedAt == null)
            .ToListAsync(ct);

        var result = new List<TaskTodayDto>();
        foreach (var task in tasks)
        {
            var completedToday = task.Completions.Any(c => c.Date == date);

            if (task.Recurrence == RecurrenceType.OneOff)
            {
                var hasCompletion = task.Completions.Count > 0;
                // A finished one-off only stays visible on the very day it was completed.
                if (hasCompletion && !completedToday) continue;
            }

            result.Add(MapToday(task, date));
        }

        return result
            .OrderBy(r => r.IsCompleted)
            .ThenBy(r => r.StartAt.TimeOfDay)
            .ThenBy(r => r.Title)
            .ToList();
    }

    public async Task<bool> SetCompletionAsync(int id, DateOnly date, bool completed, CancellationToken ct)
    {
        var task = await _db.Tasks
            .Include(t => t.Completions)
            .FirstOrDefaultAsync(t => t.Id == id, ct);

        if (task is null) return false;

        var existing = task.Completions.FirstOrDefault(c => c.Date == date);

        if (completed && existing is null)
        {
            task.Completions.Add(new TaskCompletion { Date = date, CompletedAt = DateTime.Now });
        }
        else if (!completed && existing is not null)
        {
            _db.Completions.Remove(existing);
        }

        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<HistoryDayDto>> GetHistoryAsync(HistoryQuery query, CancellationToken ct)
    {
        var to = query.To ?? DateOnly.FromDateTime(DateTime.Now);
        var from = query.From ?? to.AddDays(-30);

        var wantCompleted = query.Status is null or "all" or "completed";
        var wantPending = query.Status is null or "all" or "pending";

        var tasks = await _db.Tasks
            .Include(t => t.Tags)
            .Include(t => t.Completions)
            .ToListAsync(ct);

        var entries = new List<(DateOnly Date, HistoryItemDto Item)>();

        foreach (var task in tasks)
        {
            var tagMatch = string.IsNullOrWhiteSpace(query.Tag)
                || task.Tags.Any(t => string.Equals(t.Name, query.Tag, StringComparison.OrdinalIgnoreCase));
            if (!tagMatch) continue;

            if (wantCompleted)
            {
                foreach (var c in task.Completions.Where(c => c.Date >= from && c.Date <= to))
                {
                    entries.Add((c.Date, new HistoryItemDto(task.Id, task.Title, task.Description,
                        task.Recurrence, StatusCompleted, c.CompletedAt, task.StartAt, MapTags(task.Tags))));
                }
            }

            // Pending one-offs are surfaced once, under their start day.
            if (wantPending && task.Recurrence == RecurrenceType.OneOff && task.Completions.Count == 0)
            {
                var start = DateOnly.FromDateTime(task.StartAt);
                if (start >= from && start <= to)
                {
                    entries.Add((start, new HistoryItemDto(task.Id, task.Title, task.Description,
                        task.Recurrence, StatusPending, null, task.StartAt, MapTags(task.Tags))));
                }
            }
        }

        return entries
            .GroupBy(e => e.Date)
            .OrderByDescending(g => g.Key)
            .Select(g => new HistoryDayDto(
                g.Key,
                g.Select(e => e.Item)
                 .OrderByDescending(i => i.CompletedAt ?? DateTime.MinValue)
                 .ThenBy(i => i.Title)
                 .ToList()))
            .ToList();
    }

    public async Task<IReadOnlyList<CalendarDayDto>> GetCalendarAsync(int year, int month, CancellationToken ct)
    {
        var first = new DateOnly(year, month, 1);
        var last = first.AddMonths(1).AddDays(-1);

        var completions = await _db.Completions
            .Where(c => c.Date >= first && c.Date <= last)
            .ToListAsync(ct);

        return completions
            .GroupBy(c => c.Date)
            .Select(g => new CalendarDayDto(g.Key, g.Count()))
            .OrderBy(d => d.Date)
            .ToList();
    }

    public async Task<IReadOnlyList<TagDto>> GetTagsAsync(CancellationToken ct) =>
        await _db.Tags
            .OrderBy(t => t.Name)
            .Select(t => new TagDto(t.Id, t.Name))
            .ToListAsync(ct);

    // ----- helpers -----

    private async Task<List<Tag>> ResolveTagsAsync(IEnumerable<string>? names, CancellationToken ct)
    {
        var result = new List<Tag>();
        if (names is null) return result;

        var cleaned = names
            .Select(n => n?.Trim() ?? string.Empty)
            .Where(n => n.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (cleaned.Count == 0) return result;

        var existing = await _db.Tags.ToListAsync(ct);
        foreach (var name in cleaned)
        {
            var tag = existing.FirstOrDefault(t => string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase));
            if (tag is null)
            {
                tag = new Tag { Name = name };
                existing.Add(tag); // reuse if the same name appears twice in one request
            }
            result.Add(tag);
        }

        return result;
    }

    private static TaskTodayDto MapToday(TaskItem task, DateOnly date)
    {
        var completion = task.Completions.FirstOrDefault(c => c.Date == date);
        var dayCount = 0;
        var streak = 0;

        if (task.Recurrence == RecurrenceType.OneOff)
        {
            var start = DateOnly.FromDateTime(task.StartAt);
            dayCount = Math.Max(1, date.DayNumber - start.DayNumber + 1);
        }
        else
        {
            streak = ComputeStreak(task.Completions.Select(c => c.Date).ToHashSet(), date);
        }

        return new TaskTodayDto(
            task.Id,
            task.Title,
            task.Description,
            task.StartAt,
            task.Recurrence,
            completion is not null,
            completion?.CompletedAt,
            dayCount,
            streak,
            MapTags(task.Tags));
    }

    /// <summary>Consecutive completed days ending at the reference day (or the day before, if today isn't done yet).</summary>
    private static int ComputeStreak(HashSet<DateOnly> completedDates, DateOnly reference)
    {
        var day = reference;
        if (!completedDates.Contains(day)) day = day.AddDays(-1);

        var streak = 0;
        while (completedDates.Contains(day))
        {
            streak++;
            day = day.AddDays(-1);
        }
        return streak;
    }

    private static IReadOnlyList<TagDto> MapTags(IEnumerable<Tag> tags) =>
        tags.OrderBy(t => t.Name).Select(t => new TagDto(t.Id, t.Name)).ToList();

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
