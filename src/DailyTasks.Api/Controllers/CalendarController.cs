using DailyTasks.Api.Dtos;
using DailyTasks.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DailyTasks.Api.Controllers;

[ApiController]
[Route("api/calendar")]
public class CalendarController : ControllerBase
{
    private readonly ITaskService _service;

    public CalendarController(ITaskService service) => _service = service;

    /// <summary>Per-day count of completed tasks for a month (defaults to the current month).</summary>
    [HttpGet]
    public async Task<IReadOnlyList<CalendarDayDto>> Get(
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken ct)
    {
        var now = DateTime.Now;
        return await _service.GetCalendarAsync(year ?? now.Year, month ?? now.Month, ct);
    }
}
