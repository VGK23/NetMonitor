using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using NetMonitor.Application.Common;
using NetMonitor.Application.Stats;

namespace NetMonitor.Api.Controllers;

[ApiController]
[Route("api")]
public class StatsController : ControllerBase
{
    private readonly IStatsService _service;

    public StatsController(IStatsService service)
    {
        _service = service;
    }

    // GET /api/devices/5/checks?page=1&pageSize=20&from=...&to=...&isUp=false
    [HttpGet("devices/{id:int}/checks")]
    public async Task<ActionResult<PagedResult<CheckLogDto>>> GetHistory(
        int id, [FromQuery] CheckHistoryQuery query
    )
    {
        if (query.From is not null && query.To is not null && query.From > query.To)
        {
            ModelState.AddModelError(nameof(query.From), "From phải nhỏ hơn hoặc bằng To.");
            return ValidationProblem(ModelState);
        }

        var result = await _service.GetHistoryAsync(id, query);
        return result is null ? NotFound() : Ok(result);
    }

    // GET /api/devices/5/stats?hours=24
    [HttpGet("devices/{id:int}/stats")]
    public async Task<ActionResult<DeviceStatsDto>> GetDeviceStats(
        int id, [FromQuery] StatsQuery query
    )
    {
        var result = await _service.GetDeviceStatsAsync(id, query);
        return result is null ? NotFound() : Ok(result);
    }

    // GET /api/stats/overview?hours==24&top=5
    [HttpGet("stats/overview")]
    public async Task<ActionResult<StatsOverviewDto>> GetOverview([FromQuery] StatsQuery query)
    {
        return Ok(await _service.GetOverviewAsync(query));
    }
}