using LocationGroupMap.Api.Data;
using LocationGroupMap.Api.Services;
using LocationGroupMap.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LocationGroupMap.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LocationsController : ControllerBase
{
    private readonly LocationService _locationService;
    private readonly GroupService _groupService;
    private readonly AppDbContext _db;

    public LocationsController(LocationService locationService, GroupService groupService, AppDbContext db)
    {
        _locationService = locationService;
        _groupService = groupService;
        _db = db;
    }

    [HttpPost("{memberId}")]
    public async Task<ActionResult> UpdateLocation(int memberId, [FromBody] LocationUpdateRequest request)
    {
        var member = await _groupService.GetMemberAsync(memberId);
        if (member == null)
            return NotFound();

        await _locationService.UpdateLocationAsync(
            memberId,
            request.Latitude,
            request.Longitude,
            request.Speed,
            request.Course);

        return Ok();
    }
}
