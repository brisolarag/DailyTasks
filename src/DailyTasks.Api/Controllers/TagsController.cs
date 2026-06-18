using DailyTasks.Api.Dtos;
using DailyTasks.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace DailyTasks.Api.Controllers;

[ApiController]
[Route("api/tags")]
public class TagsController : ControllerBase
{
    private readonly ITaskService _service;

    public TagsController(ITaskService service) => _service = service;

    [HttpGet]
    public async Task<IReadOnlyList<TagDto>> Get(CancellationToken ct) => await _service.GetTagsAsync(ct);
}
