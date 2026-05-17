using LocationGroupMap.Api.Services;
using Microsoft.AspNetCore.SignalR;

namespace LocationGroupMap.Api.Hubs;

public class LocationHub : Hub
{
    private readonly GroupService _groupService;
    private readonly LocationService _locationService;
    private readonly ILogger<LocationHub> _logger;

    public LocationHub(GroupService groupService, LocationService locationService, ILogger<LocationHub> logger)
    {
        _groupService = groupService;
        _locationService = locationService;
        _logger = logger;
    }

    public async Task JoinGroupAsync(int groupId, int memberId)
    {
        var groupName = $"group-{groupId}";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        _logger.LogInformation($"Member {memberId} joined group {groupId}");

        // Notify group members
        var groupInfo = await _groupService.GetGroupInfoAsync(groupId);
        if (groupInfo != null)
        {
            await Clients.Group(groupName).SendAsync("GroupUpdated", groupInfo);
        }
    }

    public async Task UpdateLocationAsync(int memberId, double latitude, double longitude, double? speed, double? course)
    {
        try
        {
            var groupId = await _groupService.GetGroupIdByMemberAsync(memberId);
            if (groupId == null)
                return;

            await _locationService.UpdateLocationAsync(memberId, latitude, longitude, speed, course);

            var groupInfo = await _groupService.GetGroupInfoAsync(groupId.Value);
            if (groupInfo != null)
            {
                var groupName = $"group-{groupId}";
                await Clients.Group(groupName).SendAsync("GroupUpdated", groupInfo);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating location");
        }
    }

    public async Task CreateMeetingPointAsync(int groupId, double latitude, double longitude, string name, string userId)
    {
        try
        {
            var groupInfo = await _groupService.GetGroupInfoAsync(groupId);
            if (groupInfo != null)
            {
                var groupName = $"group-{groupId}";
                await Clients.Group(groupName).SendAsync("GroupUpdated", groupInfo);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating meeting point");
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation($"Client disconnected: {Context.ConnectionId}");
        await base.OnDisconnectedAsync(exception);
    }
}
