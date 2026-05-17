namespace LocationGroupMap.Shared;

public class Group
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string JoinCode { get; set; } = string.Empty;
    public string OwnerId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class GroupMember
{
    public int Id { get; set; }
    public int GroupId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Color { get; set; } = "#FF0000"; // Default red
    public double? LastLatitude { get; set; }
    public double? LastLongitude { get; set; }
    public double? Heading { get; set; } // Direction in degrees
    public DateTime LastSeenUtc { get; set; }
    public DateTime JoinedAt { get; set; }
}

public class MeetingPoint
{
    public int Id { get; set; }
    public int GroupId { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public bool Active { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class LocationUpdate
{
    public int Id { get; set; }
    public int MemberId { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? Speed { get; set; }
    public double? Course { get; set; }
    public DateTime Timestamp { get; set; }
}

// DTOs for API communication
public class CreateGroupRequest
{
    public string Name { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
}

public class JoinGroupRequest
{
    public string JoinCode { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
}

public class LocationUpdateRequest
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? Speed { get; set; }
    public double? Course { get; set; }
}

public class CreateMeetingPointRequest
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class GroupInfoResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string JoinCode { get; set; } = string.Empty;
    public List<MemberInfoResponse> Members { get; set; } = new();
    public MeetingPointInfoResponse? MeetingPoint { get; set; }
}

public class MemberInfoResponse
{
    public int Id { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double? Heading { get; set; }
    public DateTime LastSeenUtc { get; set; }
    public bool IsStale { get; set; }
}

public class MeetingPointInfoResponse
{
    public int Id { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool Active { get; set; }
}
