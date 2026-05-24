using CarSalon.Api.Stats.Contract;
using CarSalon.Messaging.Stats;
using Microsoft.AspNetCore.Mvc;

namespace CarSalon.Api.Stats;

[ApiController]
[Route("api/v1/stats")]
public class StatsController : ControllerBase
{
    private readonly IEntityStatsService _stats;

    public StatsController(IEntityStatsService stats)
    {
        _stats = stats;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyDictionary<string, EntityCountersResponse>), StatusCodes.Status200OK)]
    public IActionResult GetStats()
    {
        var snapshot = _stats.GetSnapshot();
        var response = snapshot.ToDictionary(
            kvp => kvp.Key,
            kvp => new EntityCountersResponse
            {
                Created = kvp.Value.Created,
                Updated = kvp.Value.Updated
            });
        return Ok(response);
    }
}
