using DailyTasks.Api.Dtos;
using DailyTasks.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DailyTasks.Api.Controllers;

[ApiController]
[Route("api/tasks")]
public class TasksController : ControllerBase
{
    private readonly ITaskService _service;

    public TasksController(ITaskService service) => _service = service;

    /// <summary>Tasks for the Home screen on a given day (defaults to today).</summary>
    [HttpGet("today")]
    public async Task<IReadOnlyList<TaskTodayDto>> Today([FromQuery] DateOnly? date, CancellationToken ct) =>
        await _service.GetTodayAsync(date ?? DateOnly.FromDateTime(DateTime.Now), ct);

    [HttpPost]
    public async Task<ActionResult<TaskTodayDto>> Create([FromBody] CreateTaskRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            return BadRequest("Title is required.");

        var created = await _service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Today), new { date = (DateOnly?)null }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TaskTodayDto>> Update(int id, [FromBody] UpdateTaskRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
            return BadRequest("Title is required.");

        var updated = await _service.UpdateAsync(id, request, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await _service.DeleteAsync(id, ct) ? NoContent() : NotFound();

    /// <summary>Mark a task complete/incomplete for a specific day (defaults to today).</summary>
    [HttpPut("{id:int}/completion")]
    public async Task<IActionResult> SetCompletion(int id, [FromBody] SetCompletionRequest request, CancellationToken ct)
    {
        var date = request.Date ?? DateOnly.FromDateTime(DateTime.Now);
        return await _service.SetCompletionAsync(id, date, request.Completed, ct) ? NoContent() : NotFound();
    }
}
