using DailyTasks.Api.Dtos;
using DailyTasks.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DailyTasks.Api.Controllers;

[ApiController]
[Route("api/history")]
public class HistoryController : ControllerBase
{
    private readonly ITaskService _service;

    public HistoryController(ITaskService service) => _service = service;

    /// <summary>History grouped by day, filterable by date range, status and tag.</summary>
    [HttpGet]
    public async Task<IReadOnlyList<HistoryDayDto>> Get(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] string? status,
        [FromQuery] string? tag,
        CancellationToken ct) =>
        await _service.GetHistoryAsync(new HistoryQuery(from, to, status, tag), ct);
}
