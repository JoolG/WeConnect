using LocationGroupMap.Api.Data;
using LocationGroupMap.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LocationGroupMap.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MeetingPointsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILogger<MeetingPointsController> _logger;

    public MeetingPointsController(AppDbContext db, ILogger<MeetingPointsController> logger)
    {
        _db = db;
        _logger = logger;
    }

    [HttpPost("{groupId}")]
    public async Task<ActionResult<MeetingPoint>> CreateMeetingPoint(
        int groupId,
        [FromBody] CreateMeetingPointRequest request)
    {
        var group = await _db.Groups.FirstOrDefaultAsync(g => g.Id == groupId);
        if (group == null)
            return NotFound("Group not found");

        // Deactivate existing meeting point
        var existing = await _db.MeetingPoints
            .Where(m => m.GroupId == groupId && m.Active)
            .FirstOrDefaultAsync();

        if (existing != null)
        {
            existing.Active = false;
        }

        var userId = User.FindFirst("sub")?.Value ?? "unknown";
        var meetingPoint = new MeetingPoint
        {
            GroupId = groupId,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            Name = request.Name,
            CreatedBy = userId,
            Active = true,
            CreatedAt = DateTime.UtcNow
        };

        _db.MeetingPoints.Add(meetingPoint);
        await _db.SaveChangesAsync();

        return Ok(meetingPoint);
    }

    [HttpDelete("{groupId}")]
    public async Task<ActionResult> ClearMeetingPoint(int groupId)
    {
        var existing = await _db.MeetingPoints
            .Where(m => m.GroupId == groupId && m.Active)
            .FirstOrDefaultAsync();

        if (existing != null)
        {
            existing.Active = false;
            await _db.SaveChangesAsync();
        }

        return Ok();
    }
}
