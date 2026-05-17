using LocationGroupMap.Api.Data;
using LocationGroupMap.Shared;
using Microsoft.EntityFrameworkCore;

namespace LocationGroupMap.Api.Services;

public class GroupService
{
    private readonly AppDbContext _db;
    private readonly JoinCodeGenerator _codeGenerator;

    public GroupService(AppDbContext db, JoinCodeGenerator codeGenerator)
    {
        _db = db;
        _codeGenerator = codeGenerator;
    }

    public async Task<Group> CreateGroupAsync(string name, string ownerId, string ownerDisplayName)
    {
        var group = new Group
        {
            Name = name,
            OwnerId = ownerId,
            JoinCode = _codeGenerator.GenerateCode(),
            CreatedAt = DateTime.UtcNow
        };

        _db.Groups.Add(group);
        await _db.SaveChangesAsync();

        // Add owner as member
        var owner = new GroupMember
        {
            GroupId = group.Id,
            UserId = ownerId,
            DisplayName = string.IsNullOrWhiteSpace(ownerDisplayName) ? "Owner" : ownerDisplayName,
            JoinedAt = DateTime.UtcNow,
            LastSeenUtc = DateTime.UtcNow,
            Color = "#FF0000"
        };

        _db.GroupMembers.Add(owner);
        await _db.SaveChangesAsync();

        return group;
    }

    public async Task<(GroupMember? member, string? error)> JoinGroupAsync(string joinCode, string userId, string displayName)
    {
        var group = await _db.Groups.FirstOrDefaultAsync(g => g.JoinCode == joinCode);
        if (group == null)
            return (null, "Invalid join code");

        var existingMember = await _db.GroupMembers
            .FirstOrDefaultAsync(m => m.GroupId == group.Id && m.UserId == userId);

        if (existingMember != null)
            return (existingMember, null);

        var colors = new[] { "#FF0000", "#00FF00", "#0000FF", "#FFFF00", "#FF00FF", "#00FFFF" };
        var memberCount = await _db.GroupMembers.CountAsync(m => m.GroupId == group.Id);
        var color = colors[memberCount % colors.Length];

        var member = new GroupMember
        {
            GroupId = group.Id,
            UserId = userId,
            DisplayName = displayName,
            Color = color,
            JoinedAt = DateTime.UtcNow,
            LastSeenUtc = DateTime.UtcNow
        };

        _db.GroupMembers.Add(member);
        await _db.SaveChangesAsync();

        return (member, null);
    }

    public async Task<GroupInfoResponse?> GetGroupInfoAsync(int groupId)
    {
        var group = await _db.Groups.FirstOrDefaultAsync(g => g.Id == groupId);
        if (group == null)
            return null;

        var members = await _db.GroupMembers
            .Where(m => m.GroupId == groupId)
            .Select(m => new MemberInfoResponse
            {
                Id = m.Id,
                DisplayName = m.DisplayName,
                Color = m.Color,
                Latitude = m.LastLatitude,
                Longitude = m.LastLongitude,
                Heading = m.Heading,
                LastSeenUtc = m.LastSeenUtc,
                IsStale = (DateTime.UtcNow - m.LastSeenUtc).TotalSeconds > 30
            })
            .ToListAsync();

        var meetingPoint = await _db.MeetingPoints
            .Where(mp => mp.GroupId == groupId && mp.Active)
            .FirstOrDefaultAsync();

        var response = new GroupInfoResponse
        {
            Id = group.Id,
            Name = group.Name,
            JoinCode = group.JoinCode,
            Members = members,
            MeetingPoint = meetingPoint != null ? new MeetingPointInfoResponse
            {
                Id = meetingPoint.Id,
                Latitude = meetingPoint.Latitude,
                Longitude = meetingPoint.Longitude,
                Name = meetingPoint.Name,
                Active = meetingPoint.Active
            } : null
        };

        return response;
    }

    public async Task<GroupMember?> GetMemberAsync(int memberId)
    {
        return await _db.GroupMembers.FirstOrDefaultAsync(m => m.Id == memberId);
    }

    public async Task<int?> GetGroupIdByMemberAsync(int memberId)
    {
        var member = await _db.GroupMembers.FirstOrDefaultAsync(m => m.Id == memberId);
        return member?.GroupId;
    }
}
