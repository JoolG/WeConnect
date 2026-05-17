using LocationGroupMap.Api.Data;
using LocationGroupMap.Api.Services;
using LocationGroupMap.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LocationGroupMap.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GroupsController : ControllerBase
{
    private readonly GroupService _groupService;
    private readonly AppDbContext _db;
    private readonly ILogger<GroupsController> _logger;

    public GroupsController(GroupService groupService, AppDbContext db, ILogger<GroupsController> logger)
    {
        _groupService = groupService;
        _db = db;
        _logger = logger;
    }

    [HttpPost("create")]
    public async Task<ActionResult<Group>> CreateGroup([FromBody] CreateGroupRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest("Group name is required");

        var userId = User.FindFirst("sub")?.Value ?? Guid.NewGuid().ToString();
        var group = await _groupService.CreateGroupAsync(request.Name, userId, request.DisplayName);

        return Ok(group);
    }

    [HttpPost("join")]
    public async Task<ActionResult<GroupMember>> JoinGroup([FromBody] JoinGroupRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.JoinCode))
            return BadRequest("Join code is required");

        var userId = User.FindFirst("sub")?.Value ?? Guid.NewGuid().ToString();
        var (member, error) = await _groupService.JoinGroupAsync(request.JoinCode, userId, request.DisplayName);

        if (member == null)
            return BadRequest(error);

        return Ok(member);
    }

    [HttpDelete("{groupId}/members/{memberId}")]
    public async Task<ActionResult> RemoveMember(int groupId, int memberId)
    {
        var member = await _db.GroupMembers
            .FirstOrDefaultAsync(m => m.Id == memberId && m.GroupId == groupId);

        if (member == null)
            return NotFound();

        var locationUpdates = await _db.LocationUpdates
            .Where(l => l.MemberId == memberId)
            .ToListAsync();

        if (locationUpdates.Count > 0)
        {
            _db.LocationUpdates.RemoveRange(locationUpdates);
        }

        _db.GroupMembers.Remove(member);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("{groupId}")]
    public async Task<ActionResult<GroupInfoResponse>> GetGroup(int groupId)
    {
        var groupInfo = await _groupService.GetGroupInfoAsync(groupId);
        if (groupInfo == null)
            return NotFound();

        return Ok(groupInfo);
    }
}
